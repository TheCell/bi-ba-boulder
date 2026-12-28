# Reality Scan steps
- Alignment > Import and Align Images
- Put some Control Points in
- Mesh Model
  - Pre-steps > Set Reconstruction Area
  - Create Model > High Detail
- Tools (Scene 3D) > Mesh Model > Cut by Box
  - Set Ground Plane
  - Cut with "Fill cut holes"
- Mesh Model
  - Check Integrity
  - Check Topology
  - if needed Clean Model and repeat
- Tools (Scene 1D)
  - Simplify Tool
    - Target 100'000 triangle count
    - Part merging: Create a singleton
    - Smoothing Tool (Noise Removal (Only do this on the original model))
    - If needed reduce in multiple steps
- Mesh Model
  - Mesh Color & Texture: Unwrap
    - (Or just Load the settings file)
    - Settings > Texture resolution 4096 x 4096 or 8192 x 8192
    - Settings > Unwrap Method: Geometric
  - Analyze
    - Check Topology
    - Check Integrity
  - Export Levels of Detail
    - (Or just Load the settings file)
    - Model Count: 3
    - Relative simplification percentage: 50.0
    - Simplification type: Absolute
    - Minimal triangles: 500
    - Export textures: Yes
      - Texel size: 4 x optimal (25% texture quality)
      - Texture format: WebP
    - Export vertex normals: No
    - Export vertex colors: No
- Copyright processing see copyright folder

# Prepare Model for export
- Open the LOD Models in Blender
  - Import with **Forward Axis X, Up Axis Z**
- Reposition the Model and rotate
  - Front should face in -y direction
- Export as glb (binary gltf file)
- TODO: Scale Model to match real world size
- for Spraywalls: Add a second UV Map 128x128. See UV Grouping
- Before final export select all (a) in edit mode and recalculate normals (shift + n)

# UV Grouping
- Create a second UV Map
  - Add Second Material
  - Copy the rgb_blocks texture from the processing folder
  - Use the 128x128 RGB Texture to sort the UV Vertices
  - Data > UV Maps > Add and name it UVMap_Holds

UVs of Holds are grouped on the Texture as follows: R and G are just unique identifiers. Holds on top of other Holds are grouped by B values.   

After sorting all UVs. Paint B values over all the holds that are on top of other holds   

With Paint.NET you can paint Colors additively. Add a unique B value to each grouping.

### Blender hold assignment helper

`hold_texture_generator/prepare_spraywall_holds.py` automates the vertex-group and UV assignment after you select one hold's faces in Edit Mode. Run the script in Blender's Text Editor, then use the **Spraywall** tab in the 3D View sidebar. It creates a `Hold_####` vertex group, assigns the selected faces to one texel in the second UV map (`UVMap_Holds`), starting at the top-left and filling each row left-to-right, and saves a separate `*_holds.png` texture alongside the original map.

Set **B Group** to the same nonzero value for holds that overlap; leave it at 0 for independent holds. Because the 2026 model is one connected scan mesh, inspect the assisted selection and manually correct any missed or extra faces. Save the prepared scene under a new `.blend` filename to keep the source file unchanged.

To reduce the manual selection, run `hold_texture_generator/select_hold_faces.py` as well. In Edit Mode, select one face near the center of a hold, set **Color Tolerance**, and click **Select Hold Faces by Color** in the same sidebar tab. It selects connected faces with a similar color in the matching OBJ's diffuse texture, then uses vertex positions relative to a locally estimated flat wall base to reject faces behind that plane. Inspect the selection and adjust the tolerance or **Base Clearance** before assigning it. Turn off **Use Flat-Base Filter** to rely on texture color alone. The default source OBJ path is relative to the `.blend` file (`../LOD`).

# Highlighting images
The highlighting images are 128x128 pixels in 24 bit depth. If a file is opened and saved in paint it will be converted to 32 bit.
Use Paint.NET.

# WIP Reducing the final mesh
Outdated:
For the script to work you need Blender installed and added Blender.exe as a System variable

Use the following format in the command line:
``blender --background --python meshreducer.py -- "input_model_path" reduction_factor texture_scale``

Example:
``blender --background --python meshreducer.py -- "/path/to/your/model.obj" 0.01 0.5``
