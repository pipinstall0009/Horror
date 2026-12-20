"""Open the isolated scene in background Blender and save a self-contained project."""

from pathlib import Path

import bpy

root = Path(__file__).resolve().parents[2]
scene = bpy.context.scene
assert scene.name.startswith("Family Home") and scene.camera
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == "VIEW_3D":
            view = area.spaces.active
            view.camera = scene.camera
            view.overlay.show_overlays = False
            view.region_3d.view_perspective = "CAMERA"
            view.region_3d.view_camera_zoom = 10
            view.shading.color_type = "MATERIAL"

bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(root / "art/home/FamilyHouse.blend"), compress=True)
