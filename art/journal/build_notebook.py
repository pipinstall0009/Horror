"""Build and render the journal prop with a straight-on game UI camera."""
from pathlib import Path
import math
import random

import bpy
from mathutils import Vector

root = Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
rng = random.Random(29)


def material(name, rgb, variation=None, grain=150):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    tree = mat.node_tree
    shader = next(node for node in tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (*rgb, 1)
    shader.inputs["Roughness"].default_value = .85
    if variation:
        noise = tree.nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = grain
        tex = tree.nodes.new("ShaderNodeTexCoord")
        tree.links.new(tex.outputs["Generated"], noise.inputs["Vector"])
        blend = tree.nodes.new("ShaderNodeValToRGB")
        blend.color_ramp.elements[0].color = (*rgb, 1)
        blend.color_ramp.elements[1].color = (*variation, 1)
        tree.links.new(noise.outputs["Fac"], blend.inputs["Fac"])
        tree.links.new(blend.outputs["Color"], shader.inputs["Base Color"])
        bump = tree.nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = .16
        bump.inputs["Distance"].default_value = .013
        tree.links.new(noise.outputs["Fac"], bump.inputs["Height"])
        tree.links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return mat


def plank(name, x, y, z, width, height, depth, mat, radius):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x,y,z))
    obj = bpy.context.object
    obj.name = name
    obj.scale = (width,height,depth)
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    bevel = obj.modifiers.new("Rounded edges","BEVEL")
    bevel.width, bevel.segments = radius, 5
    bevel.use_clamp_overlap = False
    obj.modifiers.new("Weighted normals","WEIGHTED_NORMAL")
    obj.data.materials.append(mat)
    return obj


paper = material("Ivory paper", (.68,.55,.36), (.93,.83,.62), 185)
edge = material("Deckled edges", (.41,.30,.19), (.67,.53,.32), 215)
cover = material("Dyed olive book cloth", (.036,.045,.035), (.095,.111,.077))
ruling = material("Pale graphite ruling", (.49,.43,.32))
margin = material("Faded rose ink", (.56,.31,.25))
metal = material("Oiled dark wire", (.075,.060,.043))
shader = next(node for node in metal.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
shader.inputs["Metallic"].default_value = .83
shader.inputs["Roughness"].default_value = .32
hole = material("Binding holes", (.045,.034,.019))
fabric = material("Woven ochre bookmark", (.42,.20,.064), (.65,.40,.18), 95)

plank("Cloth cover", .035, 0, -.116, 3.36, 4.64, .11, cover, .075)
plank("Right cover inset", 1.572, -.02, -.053, .13, 4.40, .026, cover, .012)
plank("Bookmark", 1.06, 2.175, -.067, .42, .57, .029, fabric, .02)
for i in range(12):
    plank(f"Paper edge {i+1}", .104+rng.uniform(-.012,.012), -.025+rng.uniform(-.009,.009),
          -.077+i*.0066, 3.09, 4.42, .012, edge if i%3 == 1 else paper, .017)
plank("Writing page", .078, -.028, .009, 3.15, 4.43, .04, paper, .041)
for i in range(25):
    plank("Horizontal rule", .145, 1.47-i*.141, .030, 2.91, .0029, .0011, ruling, .0003)
plank("Left margin", -1.14, -.04, .031, .0065, 4.3, .0011, margin, .0002)
for i in range(15):
    y = 1.97-i*.281
    plank("Punched hole", -1.392,y,.031,.109,.089,.004,hole,.018)
    bpy.ops.mesh.primitive_torus_add(major_segments=48, minor_segments=12, location=(-1.514,y,.018),
                                    major_radius=.168, minor_radius=.021, rotation=(math.pi/2,0,0))
    wire = bpy.context.object
    wire.name = "Wire binding"
    wire.scale = (1.08, .62, 1)
    wire.data.materials.append(metal)
    for face in wire.data.polygons:
        face.use_smooth = True


def area(name, pos, color, power, size):
    lamp = bpy.data.lights.new(name, "AREA")
    lamp.energy, lamp.color, lamp.shape, lamp.size = power, color, "DISK", size
    obj = bpy.data.objects.new(name, lamp)
    bpy.context.collection.objects.link(obj)
    obj.location = pos
    obj.rotation_euler = (-Vector(pos)).to_track_quat("-Z","Y").to_euler()


area("Window light", (-2.4,3.1,5.5), (1,.92,.8), 490, 5)
area("Soft fill", (3,-2,4.4), (.76,.85,1), 215, 4.2)
area("Binding glint", (-2,-4,2.4), (1,.84,.65), 110, 2.8)
scene = bpy.context.scene
scene.world = bpy.data.worlds.new("Studio")
scene.world.use_nodes = True
scene.world.node_tree.nodes.get("Background").inputs["Strength"].default_value = .36
bpy.ops.object.camera_add(location=(0,0,9))
scene.camera = bpy.context.object
scene.camera.data.type = "ORTHO"
scene.camera.data.ortho_scale = 5.03
scene.render.engine = "BLENDER_EEVEE"
scene.render.film_transparent = True
scene.render.resolution_x, scene.render.resolution_y = 940, 1280
scene.render.resolution_percentage = 100
scene.render.image_settings.color_mode = "RGBA"
scene.render.filepath = "//../../assets/ui/narrative/journal-notebook.png"
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.wm.save_as_mainfile(filepath=str(root / "art/journal/Notebook.blend"), compress=True)
bpy.ops.render.render(write_still=True)
