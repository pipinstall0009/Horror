"""Living room dressing. Positions are authored in Godot coordinates."""
from pathlib import Path
from math import pi, sin
from random import Random
import bpy

root = Path(__file__).resolve().parents[2]
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete()
rng = Random(37)
palette = {}


def mat(code):
    if code not in palette:
        m = bpy.data.materials.new(code)
        m.use_nodes = True
        shader = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        rgb = tuple((i/255)**2.2 for i in bytes.fromhex(code))
        shader.inputs["Base Color"].default_value = (*rgb, 1)
        shader.inputs["Roughness"].default_value = .76
        if code == "ffda95":
            shader.inputs["Emission Color"].default_value = (*rgb, 1)
            shader.inputs["Emission Strength"].default_value = 2.4
        palette[code] = m
    return palette[code]


def box(x,y,z,w,h,d,c,r=.006,tilt=0):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(x,-z,y))
    obj=bpy.context.object
    obj.scale=(w,d,h)
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    obj.rotation_euler.y=tilt
    obj.data.materials.append(mat(c))
    if r:
        b=obj.modifiers.new("Round","BEVEL")
        b.width=min(r,w*.48,h*.48,d*.48)
        b.segments=3
        bpy.ops.object.modifier_apply(modifier=b.name)


def pot(x,y,z,h,base,top,c):
    bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=base, radius2=top, depth=h, location=(x,-z,y))
    bpy.context.object.data.materials.append(mat(c))


wood="70452e"
dark="392c29"
brass="c9905c"
teal="456067"
for side in [-1,1]:
    for y in [.068,2.54]:
        box(0,y,side*3.105,6.95,.11,.045,wood)
        box(side*3.446,y,0,.042,.11,6.18,wood)
    box(side*.65,1.58,-3.12,.077,1.26,.07,wood)
    for i in range(13):
        x=side*(.565+.037*i)
        box(x,1.29,-2.965+.038*sin(i*1.7),.06,2.15,.093,["607b85","47606a","394956"][i%3],.029)
    box(side*.84,1.01,-2.901,.493,.064,.034,brass)
    box(side*.865,1.01,-2.88,.05,.078,.023,dark)
    box(side*.63,1.06,3.08,.09,2.12,.072,wood)
    box(side*1.52,1.44,3.095,.55,.73,.053,wood)
    box(side*1.52,1.44,3.061,.48,.66,.02,"c8bdaa")
    box(side*1.52,1.44,3.045,.41,.53,.02,teal)
box(0,2.39,-2.963,2.32,.042,.045,brass)
box(0,1.005,-3.066,1.41,.07,.226,wood)
box(0,2.165,-3.11,1.34,.068,.072,wood)
for i in range(7):
    box(0,2.11-i*.051,-3.105,1.22,.037,.05,"c4ac83")
for i in range(14):
    box(-.56+i*.085,1.01+rng.uniform(.04,.15),-3.235,.082,rng.uniform(.11,.28),.034,"202e40")
box(0,2.14,3.08,1.35,.083,.072,wood)
for i in range(2):
    box(0,.57+i*.98,3.086,.93,.75,.044,wood)
    box(0,.57+i*.98,3.056,.84,.66,.032,dark)
for i in range(3):
    z=-1.49+i*.75
    box(-2.117,.5,z,1.26,.19,.74,teal,.087)
    box(-2.623,.81,z,.29,.695,.736,"344c56",.124,-.12)
for z in [-1.91,.39]:
    box(-2.19,.55,z,1.41,.44,.195,teal,.083)
box(-2.31,.815,-1.47,.21,.54,.5,"b27541",.104,-.27)
box(-2.32,.79,.04,.21,.47,.44,"ded0a3",.099,-.38)
for i in range(3):
    y=1.23+i*.404
    box(-2.37,y,-2.988,1.45,.04,.26,wood)
    for j in range(12-i*3):
        h=rng.uniform(.175,.307)
        x=-3+j*.078
        box(x,y+.02+h/2,-2.96,.072,h,.17,rng.choice([teal,dark,"b78853","964834","b6a894"]))
        box(x,y+.065,-2.871,.056,.01,.008,brass,0)
for x in [-3.024,-1.716]:
    box(x,1.49,-3.103,.052,1.46,.04,dark)
pot(-1.36,.047,-2.69,.07,.205,.192,dark)
pot(-1.36,.753,-2.69,1.416,.017,.017,brass)
pot(-1.36,1.555,-2.69,.353,.264,.157,"ffda95")
for y,r in [(1.388,.266),(1.73,.163)]:
    pot(-1.36,y,-2.69,.016,r,r,dark)
for z in [-.65,-.28]:
    for x in [-.89,-.71]:
        box(x,.64,z,.079,.055,.169,"22232a",.022)
        pot(x,.678,z,.028,.023,.022,"c85836" if x<-.8 else "718b7c")
pot(-.65,.663,-.91,.161,.046,.047,"efd4ae")
pot(-.65,.744,-.91,.003,.042,.042,dark)
for i in range(2):
    box(-.83,.604+.028*i,-.023,.28,.025,.17,["b48c68",teal][i])
for i in range(2):
    box(-.03,.025,-1.76+i*2.98,3.02,.004,.037,"bca985",0)
    box(-1.51+i*2.96,.025,-.27,.034,.004,2.96,"bca985",0)
for i in range(3):
    box(3.402,1.84,-1.97+i*.86,.038,.65,.57,wood)
    box(3.371,1.84,-1.97+i*.86,.035,.57,.49,[teal,"bb8367","969e7b"][i])
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.join()
bpy.context.object.name="LivingRoom"
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
bpy.ops.export_scene.gltf(filepath=str(root/"src/game/level/friend/Interior.glb"),export_format="GLB")
