"""Package the town library file as a regular Blender project."""
from pathlib import Path

import bpy


ROOT = Path(__file__).resolve().parents[2]
source = ROOT / "_scratch/town-source.blend"
if not bpy.app.background or Path(bpy.data.filepath).resolve() != source.resolve():
    raise RuntimeError("Open _scratch/town-source.blend in a separate background process")

scene = next(item for item in bpy.data.scenes if item.name.startswith("Horror · Town Blockout"))
bpy.context.window.scene = scene
for other_scene in list(bpy.data.scenes):
    if other_scene != scene:
        bpy.data.scenes.remove(other_scene)
scene.name = "Horror · Town Blockout"

for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            space = area.spaces.active
            space.camera = scene.camera
            space.region_3d.view_perspective = "CAMERA"
            space.region_3d.view_camera_zoom = 8
            space.shading.color_type = "MATERIAL"
            space.overlay.show_overlays = False

bpy.context.preferences.filepaths.save_version = 0
bpy.ops.file.pack_all()
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "art/town/HorrorTown.blend"), compress=True)
