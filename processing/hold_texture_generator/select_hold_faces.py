"""Select a connected hold region by matching the source texture to a seed face."""

import os
from array import array

import bmesh
import bpy


SOURCE_OBJ_PATH = "//../LOD/Bimano-Spraywall-2026_Model_14.obj"
SOURCE_UV_NAME = "UVMap"


def _validate_matching_mesh(target_mesh, source_mesh):
    if (
        len(target_mesh.vertices) != len(source_mesh.vertices)
        or len(target_mesh.polygons) != len(source_mesh.polygons)
        or len(target_mesh.loops) != len(source_mesh.loops)
    ):
        raise RuntimeError("The source OBJ topology does not match the active mesh.")

    for target_vertex, source_vertex in zip(target_mesh.vertices, source_mesh.vertices):
        if (target_vertex.co - source_vertex.co).length_squared > 1e-12:
            raise RuntimeError("The source OBJ vertex positions do not match the active mesh.")

    for target_face, source_face in zip(target_mesh.polygons, source_mesh.polygons):
        if tuple(target_face.vertices) != tuple(source_face.vertices):
            raise RuntimeError("The source OBJ face order does not match the active mesh.")


def _find_source_image(mesh):
    images = {
        node.image
        for material in mesh.materials
        if material is not None and material.node_tree is not None
        for node in material.node_tree.nodes
        if node.type == "TEX_IMAGE"
        and node.image is not None
        and node.image.size[0] > 128
        and node.image.size[1] > 128
    }
    if len(images) != 1:
        raise RuntimeError(f"Expected one source diffuse texture in the OBJ materials; found {len(images)}.")
    return images.pop()


def _sample_face_colors(mesh, uv_layer, image):
    width, height = image.size
    pixels = array("f", [0.0]) * (width * height * 4)
    image.pixels.foreach_get(pixels)
    colors = []

    for polygon in mesh.polygons:
        u = 0.0
        v = 0.0
        for loop_index in polygon.loop_indices:
            uv = uv_layer.data[loop_index].uv
            u += uv.x
            v += uv.y

        u /= len(polygon.loop_indices)
        v /= len(polygon.loop_indices)
        x = min(max(int(u * width), 0), width - 1)
        y = min(max(int(v * height), 0), height - 1)
        offset = (y * width + x) * 4
        colors.append((pixels[offset], pixels[offset + 1], pixels[offset + 2]))

    return colors


def _face_adjacency(mesh):
    edge_faces = {}
    for polygon in mesh.polygons:
        vertices = polygon.vertices
        for index, vertex in enumerate(vertices):
            edge = tuple(sorted((vertex, vertices[(index + 1) % len(vertices)])))
            edge_faces.setdefault(edge, []).append(polygon.index)

    adjacency = [[] for _ in mesh.polygons]
    for faces in edge_faces.values():
        if len(faces) == 2:
            first, second = faces
            adjacency[first].append(second)
            adjacency[second].append(first)
    return adjacency


def _grow_color_region(seed_index, tolerance, colors, adjacency):
    seed_color = colors[seed_index]
    tolerance_squared = tolerance * tolerance
    selected = {seed_index}
    pending = [seed_index]

    while pending:
        face_index = pending.pop()
        for adjacent_index in adjacency[face_index]:
            if adjacent_index in selected:
                continue

            color = colors[adjacent_index]
            distance_squared = sum(
                (color[channel] - seed_color[channel]) ** 2 for channel in range(3)
            )
            if distance_squared <= tolerance_squared:
                selected.add(adjacent_index)
                pending.append(adjacent_index)

    return selected


class SPRAYWALL_OT_select_hold_faces_by_color(bpy.types.Operator):
    bl_idname = "spraywall.select_hold_faces_by_color"
    bl_label = "Select Hold Faces by Color"
    bl_description = "Grow a connected face selection matching the seed face's source texture color"
    bl_options = {"REGISTER", "UNDO"}

    @classmethod
    def poll(cls, context):
        return (
            context.mode == "EDIT_MESH"
            and context.active_object is not None
            and context.active_object.type == "MESH"
        )

    def execute(self, context):
        target = context.active_object
        edit_mesh = bmesh.from_edit_mesh(target.data)
        edit_mesh.faces.ensure_lookup_table()
        edit_mesh.faces.index_update()
        selected_faces = [face for face in edit_mesh.faces if face.select]
        seed_face = edit_mesh.faces.active

        if seed_face is None or not seed_face.select:
            if len(selected_faces) == 1:
                seed_face = selected_faces[0]
            else:
                self.report({"ERROR"}, "Select one seed face on the hold first.")
                return {"CANCELLED"}

        seed_index = seed_face.index
        old_selection = {face.index for face in selected_faces}
        selected_objects = list(context.selected_objects)
        objects_before = set(bpy.data.objects)
        meshes_before = set(bpy.data.meshes)
        materials_before = set(bpy.data.materials)
        images_before = set(bpy.data.images)
        selected_result = None
        failure = None

        try:
            bpy.ops.object.mode_set(mode="OBJECT")
            source_path = bpy.path.abspath(context.scene.spraywall_hold_source_obj)
            if not os.path.isfile(source_path):
                raise RuntimeError(f"Source OBJ not found: {source_path}")

            bpy.ops.wm.obj_import(filepath=source_path)
            imported_objects = [obj for obj in bpy.data.objects if obj not in objects_before]
            imported_meshes = [obj for obj in imported_objects if obj.type == "MESH"]
            if len(imported_meshes) != 1:
                raise RuntimeError(f"Expected one mesh in the source OBJ; found {len(imported_meshes)}.")

            source_mesh = imported_meshes[0].data
            _validate_matching_mesh(target.data, source_mesh)
            uv_layer = source_mesh.uv_layers.get(SOURCE_UV_NAME)
            if uv_layer is None or len(uv_layer.data) != len(source_mesh.loops):
                raise RuntimeError(f"The source OBJ must contain a populated {SOURCE_UV_NAME} map.")

            image = _find_source_image(source_mesh)
            colors = _sample_face_colors(source_mesh, uv_layer, image)
            adjacency = _face_adjacency(target.data)
            selected_result = _grow_color_region(
                seed_index,
                context.scene.spraywall_hold_color_tolerance,
                colors,
                adjacency,
            )
        except RuntimeError as error:
            failure = str(error)
        finally:
            new_objects = [obj for obj in bpy.data.objects if obj not in objects_before]
            new_meshes = [obj.data for obj in new_objects if obj.type == "MESH"]
            for obj in new_objects:
                bpy.data.objects.remove(obj, do_unlink=True)
            for mesh in new_meshes:
                if mesh.users == 0:
                    bpy.data.meshes.remove(mesh)

            for material in set(bpy.data.materials) - materials_before:
                if material.users == 0:
                    bpy.data.materials.remove(material)
            for image in set(bpy.data.images) - images_before:
                if image.users == 0:
                    bpy.data.images.remove(image)

            for obj in bpy.data.objects:
                obj.select_set(False)
            for obj in selected_objects:
                if obj.name in context.view_layer.objects:
                    obj.select_set(True)
            target.select_set(True)
            context.view_layer.objects.active = target
            context.tool_settings.mesh_select_mode = (False, False, True)
            if target.mode != "EDIT":
                bpy.ops.object.mode_set(mode="EDIT")

            edit_mesh = bmesh.from_edit_mesh(target.data)
            edit_mesh.faces.ensure_lookup_table()
            if selected_result is not None:
                for face in edit_mesh.faces:
                    face.select_set(face.index in selected_result)
                edit_mesh.select_flush_mode()
                edit_mesh.faces.active = edit_mesh.faces[seed_index]
            else:
                for face in edit_mesh.faces:
                    face.select_set(face.index in old_selection)
            bmesh.update_edit_mesh(target.data)

        if failure is not None:
            self.report({"ERROR"}, failure)
            return {"CANCELLED"}

        seed_color = colors[seed_index]
        low_saturation = max(seed_color) - min(seed_color) < 0.08
        message = f"Selected {len(selected_result)} connected faces."
        if low_saturation:
            message += " Seed color is muted; inspect for spill onto the wall."
        elif len(selected_result) > 500:
            message += " Large region; inspect for spill onto the wall."
        self.report({"WARNING"} if low_saturation or len(selected_result) > 500 else {"INFO"}, message)
        return {"FINISHED"}


class SPRAYWALL_PT_select_hold_faces(bpy.types.Panel):
    bl_label = "Select Hold Faces"
    bl_idname = "SPRAYWALL_PT_select_hold_faces"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "Spraywall"

    def draw(self, context):
        layout = self.layout
        layout.label(text="Select one face on the hold as the seed.")
        layout.prop(context.scene, "spraywall_hold_color_tolerance")
        layout.prop(context.scene, "spraywall_hold_source_obj")
        layout.operator(SPRAYWALL_OT_select_hold_faces_by_color.bl_idname)
        layout.label(text="Inspect the result before assigning the hold.")


CLASSES = (
    SPRAYWALL_OT_select_hold_faces_by_color,
    SPRAYWALL_PT_select_hold_faces,
)


def register():
    for property_name in ("spraywall_hold_color_tolerance", "spraywall_hold_source_obj"):
        if hasattr(bpy.types.Scene, property_name):
            delattr(bpy.types.Scene, property_name)

    for cls in CLASSES:
        if hasattr(bpy.types, cls.__name__):
            bpy.utils.unregister_class(getattr(bpy.types, cls.__name__))
        bpy.utils.register_class(cls)

    bpy.types.Scene.spraywall_hold_color_tolerance = bpy.props.FloatProperty(
        name="Color Tolerance",
        description="Maximum RGB distance from the seed face's texture color",
        min=0.02,
        max=0.5,
        default=0.2,
        precision=2,
    )
    bpy.types.Scene.spraywall_hold_source_obj = bpy.props.StringProperty(
        name="Source OBJ",
        description="Matching OBJ used for its source UV map and diffuse texture",
        subtype="FILE_PATH",
        default=SOURCE_OBJ_PATH,
    )


register()
