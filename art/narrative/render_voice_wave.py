"""Render the small brass waveform used beside the dialog speaker."""
from pathlib import Path
import math
import bpy

bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
material = bpy.data.materials.new("Brass")
material.use_nodes = True
shader = next(node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
shader.inputs["Base Color"].default_value = (0.57, 0.28, 0.105, 1)
shader.inputs["Metallic"].default_value = 0.66
shader.inputs["Roughness"].default_value = 0.33

heights = (0.22, 0.38, 0.58, 0.91, 0.49, 0.72, 0.37, 0.24, 0.13)
for i, height in enumerate(heights):
    bpy.ops.mesh.primitive_cube_add(size=1, location=((i - 4) * 0.20, 0, 0))
    bar = bpy.context.object
    bar.name = f"Waveform {i + 1}"
    bar.scale = (0.105, height, 0.08)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bevel = bar.modifiers.new("Rounded edges", "BEVEL")
    bevel.width = 0.035
    bevel.segments = 4
    bar.data.materials.append(material)

bpy.ops.object.camera_add(location=(0, 0, 5))
camera = bpy.context.object
camera.data.type = "ORTHO"
camera.data.ortho_scale = 2.14
scene.camera = camera
for pos, power, size in (((0, 2, 3), 155, 3), ((-2, -1, 2), 120, 2)):
    bpy.ops.object.light_add(type="AREA", location=pos)
    light = bpy.context.object
    light.rotation_euler = (math.radians(18), math.radians(-21), 0)
    light.data.energy = power
    light.data.shape = "DISK"
    light.data.size = size

scene.render.engine = "CYCLES"
scene.cycles.device = "CPU"
scene.cycles.samples = 24
scene.render.resolution_x = 256
scene.render.resolution_y = 144
scene.render.resolution_percentage = 100
scene.render.film_transparent = True
scene.render.image_settings.color_mode = "RGBA"
scene.render.filepath = str(Path(__file__).resolve().parents[2] / "assets/ui/narrative/voice-wave.png")
bpy.ops.render.render(write_still=True)
