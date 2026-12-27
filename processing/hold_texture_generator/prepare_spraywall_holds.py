"""Assign selected hold faces to one RGB-map texel and a named vertex group.

Run this script in Blender's Text Editor, then use the Spraywall Holds panel
in the 3D View sidebar. Face boundaries on a connected scan must be selected
manually; a nonzero B group links overlapping holds.
"""

import os

import bmesh
import bpy


UV_LAYER_NAME = "UVMap_Holds"
VERTEX_GROUP_PREFIX = "Hold_"
MAP_SIZE = 128
MAP_MARKER = "spraywall_hold_id_map"


def _image_nodes():
    for material in bpy.data.materials:
        if material.node_tree is None:
            continue
        for node in material.node_tree.nodes:
            if node.type == "TEX_IMAGE" and node.image is not None:
                yield node


def _get_hold_map(obj):
    obj_materials = {slot.material for slot in obj.material_slots if slot.material}
    nodes = [
        node
        for material in obj_materials
        if material.node_tree is not None
        for node in material.node_tree.nodes
        if node.type == "TEX_IMAGE"
        and node.image is not None
        and tuple(node.image.size) == (MAP_SIZE, MAP_SIZE)
    ]
    images = list(dict.fromkeys(node.image for node in nodes))
    if len(images) != 1:
        raise RuntimeError(
            "Expected exactly one 128x128 image texture on the active mesh's materials; "
            f"found {len(images)}."
        )

    image = images[0]
    if image.get(MAP_MARKER, False):
        return image

    source_path = bpy.path.abspath(image.filepath)
    if not source_path:
        raise RuntimeError("The 128x128 RGB map must have a saved file path.")
    output_path = os.path.splitext(source_path)[0] + "_holds.png"
    if os.path.exists(output_path):
        output_image = bpy.data.images.load(output_path, check_existing=True)
        if tuple(output_image.size) != (MAP_SIZE, MAP_SIZE):
            raise RuntimeError(f"Existing hold map must be {MAP_SIZE}x{MAP_SIZE}: {output_path}")
        output_image[MAP_MARKER] = True
        for node in _image_nodes():
            if node.image == image:
                node.image = output_image
        return output_image

    output_image = bpy.data.images.new(
        name=os.path.basename(output_path),
        width=MAP_SIZE,
        height=MAP_SIZE,
        alpha=False,
        float_buffer=False,
    )
    output_image.colorspace_settings.name = image.colorspace_settings.name
    output_image.pixels.foreach_set(image.pixels[:])
    output_image[MAP_MARKER] = True
    output_image.filepath_raw = output_path
    output_image.file_format = "PNG"
    output_image.save()

    for node in _image_nodes():
        if node.image == image:
            node.image = output_image

    return output_image


def _ensure_uv_data(obj):
    mesh = obj.data
    if mesh.uv_layers and any(len(layer.data) != len(mesh.loops) for layer in mesh.uv_layers):
        obj.data = mesh.copy()
        mesh = obj.data

    if mesh.uv_layers and any(len(layer.data) != len(mesh.loops) for layer in mesh.uv_layers):
        raise RuntimeError("Blender could not restore the mesh's UV data.")


def _get_hold_uv_layer(mesh):
    uv_layer = mesh.uv_layers.get(UV_LAYER_NAME)
    if uv_layer is None:
        if len(mesh.uv_layers) == 0:
            raise RuntimeError("The mesh needs its original UV map before adding UVMap_Holds.")
        uv_layer = mesh.uv_layers.new(name=UV_LAYER_NAME, do_init=False)

    if list(mesh.uv_layers).index(uv_layer) != 1:
        raise RuntimeError(
            f"{UV_LAYER_NAME} must be the second UV map for the renderer's uv1 attribute."
        )
    return uv_layer


def _used_texels(uv_layer, width, height):
    used = set()
    for item in uv_layer.data:
        u, v = item.uv
        x = min(max(int(u * width), 0), width - 1)
        y = min(max(int(v * height), 0), height - 1)
        center_u = (x + 0.5) / width
        center_v = (y + 0.5) / height
        if abs(u - center_u) < 1e-6 and abs(v - center_v) < 1e-6:
            used.add((x, y))
    return used


def _next_texel(image, used):
    pixels = image.pixels
    width, height = image.size
    for row in range(height):
        y = height - row - 1
        for x in range(width):
            if (x, y) in used:
                continue

            offset = (y * width + x) * 4
            red = round(pixels[offset] * 255.0)
            green = round(pixels[offset + 1] * 255.0)
            blue = round(pixels[offset + 2] * 255.0)
            if (red == 255 and green == 63) or blue != 0:
                continue
            return x, y, offset

    raise RuntimeError(f"No free texels remain in the {width}x{height} map.")


class SPRAYWALL_OT_assign_selected_hold(bpy.types.Operator):
    bl_idname = "spraywall.assign_selected_hold"
    bl_label = "Assign Selected Faces as Hold"
    bl_description = "Create a vertex group and assign the selected faces to one RGB-map texel"
    bl_options = {"REGISTER", "UNDO"}

    @classmethod
    def poll(cls, context):
        return context.mode == "EDIT_MESH" and context.active_object is not None

    def execute(self, context):
        obj = context.active_object
        if obj.type != "MESH":
            self.report({"ERROR"}, "The active object must be a mesh.")
            return {"CANCELLED"}

        edit_mesh = bmesh.from_edit_mesh(obj.data)
        edit_mesh.faces.index_update()
        selected_faces = [face for face in edit_mesh.faces if face.select]
        if not selected_faces:
            self.report({"ERROR"}, "Select the faces belonging to one hold first.")
            return {"CANCELLED"}

        face_indices = [face.index for face in selected_faces]
        vertex_indices = sorted({vertex.index for face in selected_faces for vertex in face.verts})

        bpy.ops.object.mode_set(mode="OBJECT")
        try:
            _ensure_uv_data(obj)
            hold_uv = _get_hold_uv_layer(obj.data)
            image = _get_hold_map(obj)
            used = _used_texels(hold_uv, *image.size)
            x, y, pixel_offset = _next_texel(image, used)
            u = (x + 0.5) / image.size[0]
            v = (y + 0.5) / image.size[1]

            group_number = max(
                (
                    int(group.name[len(VERTEX_GROUP_PREFIX) :])
                    for group in obj.vertex_groups
                    if group.name.startswith(VERTEX_GROUP_PREFIX)
                    and group.name[len(VERTEX_GROUP_PREFIX) :].isdigit()
                ),
                default=0,
            ) + 1
            vertex_group = obj.vertex_groups.new(
                name=f"{VERTEX_GROUP_PREFIX}{group_number:04d}"
            )
            vertex_group.add(vertex_indices, 1.0, "REPLACE")

            for face_index in face_indices:
                for loop_index in obj.data.polygons[face_index].loop_indices:
                    hold_uv.data[loop_index].uv = (u, v)

            b_group = context.scene.spraywall_hold_b_group
            if b_group:
                image.pixels[pixel_offset + 2] = b_group / 255.0
            image.update()
            image.save()
            obj.data.update()
        except RuntimeError as error:
            self.report({"ERROR"}, str(error))
            return {"CANCELLED"}
        finally:
            if obj.mode != "EDIT":
                bpy.ops.object.mode_set(mode="EDIT")
        self.report(
            {"INFO"},
            f"{vertex_group.name} assigned to texel ({x}, {y}) with B={b_group}.",
        )
        return {"FINISHED"}


class SPRAYWALL_PT_hold_assignment(bpy.types.Panel):
    bl_label = "Spraywall Holds"
    bl_idname = "SPRAYWALL_PT_hold_assignment"
    bl_space_type = "VIEW_3D"
    bl_region_type = "UI"
    bl_category = "Spraywall"

    def draw(self, context):
        layout = self.layout
        layout.label(text="Select one hold's faces in Edit Mode.")
        layout.prop(context.scene, "spraywall_hold_b_group")
        layout.operator(SPRAYWALL_OT_assign_selected_hold.bl_idname, icon="GROUP_VERTEX")
        layout.label(text="Use the same nonzero B for overlapping holds.")


CLASSES = (
    SPRAYWALL_OT_assign_selected_hold,
    SPRAYWALL_PT_hold_assignment,
)


def register():
    if hasattr(bpy.types.Scene, "spraywall_hold_b_group"):
        del bpy.types.Scene.spraywall_hold_b_group

    for cls in CLASSES:
        if hasattr(bpy.types, cls.__name__):
            bpy.utils.unregister_class(getattr(bpy.types, cls.__name__))
        bpy.utils.register_class(cls)

    bpy.types.Scene.spraywall_hold_b_group = bpy.props.IntProperty(
        name="B Group",
        description="Set the same nonzero value on overlapping holds",
        min=0,
        max=255,
        default=0,
    )


register()
