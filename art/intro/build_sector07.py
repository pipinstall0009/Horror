"""Rebuild the original Sector 07 startup artwork with Blender in background mode."""
from pathlib import Path
import math
import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.world = bpy.data.worlds.new("Sector 07 | Ambient")
scene.world.color = (0.008, 0.012, 0.018)

def material(name, color, metallic, roughness, detail=0, emission=0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1)
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    shader = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
    for key, value in {
        "Base Color": (*color, 1), "Metallic": metallic, "Roughness": roughness,
        "Emission Color": (*color, 1), "Emission Strength": emission
    }.items():
        shader.inputs[key].default_value = value
    if detail:
        noise = nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = detail
        noise.inputs["Detail"].default_value = 4
        bump = nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = 0.29
        bump.inputs["Distance"].default_value = 0.023
        mat.node_tree.links.new(noise.outputs["Fac"], bump.inputs["Height"])
        mat.node_tree.links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return mat

concrete = material("03 | Damp concrete", (.13, .16, .168), 0, .73, 24)
floor = material("03 | Wet aggregate", (.12, .14, .147), .18, .24, 48)
iron = material("03 | Gunmetal", (.072, .102, .112), .72, .29, 18)
teal = material("03 | Oxidized paint", (.061, .148, .155), .57, .41, 28)
black = material("03 | Rubber", (.016, .022, .025), .15, .55)
amber = material("03 | Beacon amber", (1, .32, .049), .08, .27, emission=6)
cold = material("03 | Cool tube", (.24, .71, 1), .08, .29, emission=4)
ivory = material("03 | Stencil", (.78, .82, .72), 0, .51)
yellow = material("03 | Hazard paint", (.63, .28, .039), .23, .55, 24)

def box(name, position, size, mat, radius=.02):
    bpy.ops.mesh.primitive_cube_add(size=1, location=position)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = size
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(mat)
    if radius:
        bevel = obj.modifiers.new("Edge radius", "BEVEL")
        bevel.width = radius
        bevel.segments = 2
        obj.modifiers.new("Corner normals", "WEIGHTED_NORMAL")
    return obj

def pipe(name, start, end, radius, mat):
    start, end = Vector(start), Vector(end)
    delta = end - start
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=radius, depth=delta.length, location=(start + end)*.5)
    obj = bpy.context.object
    obj.name = name
    obj.rotation_euler = delta.to_track_quat("Z", "Y").to_euler()
    obj.data.materials.append(mat)
    for face in obj.data.polygons:
        face.use_smooth = len(face.vertices) == 4
    return obj

def light(name, position, target, color, energy, size):
    data = bpy.data.lights.new(name, "AREA")
    data.color, data.energy, data.size = color, energy, size
    obj = bpy.data.objects.new(name, data)
    scene.collection.objects.link(obj)
    obj.location = position
    obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z","Y").to_euler()

box("Floor", (0, 5, -.14), (7.5, 23, .28), floor)
box("Ceiling", (0, 5, 3.62), (7.5, 23, .36), concrete)
for side in [-1, 1]:
    box("Foundation", (side*3.1, 5, 1.65), (.44, 23, 3.55), concrete)
    box("Service curb", (side*2.7, 5, .14), (.38, 23, .28), iron)
    for axis in [0, 1, 2]:
        pipe("Steam and cable run", (side*(2.48+axis*.17), -6, 3.16-axis*.15),
             (side*(2.48+axis*.17), 15, 3.16-axis*.15), .104-axis*.016, iron)
    for y in [-3, -.3, 2.4, 5.1, 7.8, 10.5, 13.2]:
        box("Wall service panel", (side*2.86, y, 1.31), (.15, 1.92, 1.78), teal, .041)
        box("Structural rib", (side*2.75, y+1.12, 1.72), (.36, .34, 3.42), iron, .045)
        box("Header strut", (0, y+1.12, 3.22), (5.6, .38, .25), iron)
        for z in [.53, 2.09]:
            box("Panel bolt", (side*2.77, y+.78, z), (.045,.105,.105), iron, .012)

box("Drain channel", (1.55, 4, .005), (.43, 20, .024), black)
for i in range(75):
    box("Drain grille", (1.55, -4+i*.225, .023), (.41, .037, .025), iron, .004)

for x in [-1.25, 1.25]:
    box("Bulkhead jamb", (x, 7.5, 1.46), (.31, .68, 2.92), teal, .057)
    box("Bulkhead side infill", (math.copysign(2.16,x), 7.5, 1.75), (1.62, .68, 3.5), concrete)
    for h in range(11):
        box("Jamb hazard mark", (x, 7.15, .28+h*.167), (.225,.01,.067), yellow, .002)
box("Bulkhead lintel", (0, 7.5, 2.95), (2.79, .71, .31), iron, .062)
box("Bulkhead lintel infill", (0, 7.5, 3.3), (2.95, .68, .39), concrete)
box("Partially open gate", (.82, 7.9, 1.45), (.70, .29, 2.7), teal, .065)
for y in [4.1, 8.15, 10.4]:
    box("Amber inset housing", (0, y, 2.99), (.59,.28,.18), black)
    box("Amber diffuser", (0, y, 2.89), (.41,.15,.046), amber)
    light("Amber bounce", (0, y, 2.82), (0,y+.6,.3), (1,.29,.069), 240, 1.6)
for y in [-1.4, 2.0, 5.7]:
    box("Emergency tube", (-1.88,y,3.04), (.13,1.05,.11), cold, .04)
    light("Cyan wall wash",(-1.85,y,2.95),(-2.7,y,.4),(.28,.65,1),250,2.0)
light("Threshold backlight",(0,8.3,1.9),(0,4,.65),(1,.20,.045),160,1.3)
light("Camera fill",(1,-4,2.3),(0,3,1.5),(.34,.61,1),85,3.2)
box("End wall", (0, 14.15, 1.67), (5.98,.3,3.4), concrete)

camera_data = bpy.data.cameras.new("Intro camera")
camera_data.lens = 24
camera = bpy.data.objects.new("Intro camera", camera_data)
scene.collection.objects.link(camera)
scene.camera = camera
camera.location = (1.65,-4.75,1.47)
camera.rotation_euler = (Vector((-.20,8.65,1.58))-camera.location).to_track_quat("-Z","Y").to_euler()
scene.render.engine = "CYCLES"
scene.cycles.samples = 20
scene.cycles.use_denoising = True
scene.render.resolution_x = 1600
scene.render.resolution_y = 900
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.filepath = str(ROOT / "assets/ui/intro/sector07_still.png")
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / "art/intro/sector07.blend"))
bpy.ops.render.render(write_still=True)
