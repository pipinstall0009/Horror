"""Editable costume pieces for the two stand-ins. Coordinates are rig rest space."""
from math import sin, cos, pi
import bpy


def material(name, color):
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    shader = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    mat.diffuse_color = (*color, 1)
    shader.inputs["Base Color"].default_value = mat.diffuse_color
    shader.inputs["Roughness"].default_value = .75
    return mat


def dress(mesh, rig, name):
    mother = name == "Mother"
    coat = material("Merino", (.32, .096, .063) if mother else (.045, .12, .245))
    mesh.data.materials.append(coat)
    for face in mesh.data.polygons:
        x, y, z = face.center
        if .91 < z < 1.49 and abs(x) < .68 and (z < 1.44 or abs(x) > .1):
            face.material_index = len(mesh.data.materials)-1
    for v in mesh.data.vertices:
        x, y, z = v.co
        if mother and .90 < z < 1.5:
            # Taper the oversized hoodie towards the waist.
            fit = min(1, (z-.90)*9, (1.50-z)*9, max(0,(.39-abs(x))*9))
            v.co.x *= 1 - fit * .21
            v.co.y *= 1 - fit * .12
        if mother and 1.51 < z < 1.61 and y < 0:
            v.co.x *= 1 - .10 * (1.61-z)*10
        if not mother and z > 1.55:
            v.co.x *= 1 + .085 * min(1,(z-1.55)*12)

    def bind(obj, mat, bone):
        obj.data.materials.append(mat)
        obj.parent = rig
        group = obj.vertex_groups.new(name=bone)
        group.add(list(range(len(obj.data.vertices))), 1, "REPLACE")
        obj.modifiers.new("Skin", "ARMATURE").object = rig
        for f in obj.data.polygons:
            f.use_smooth = True

    def oval(label, p, scale, mat, angle=0, bone="Head"):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, location=p)
        obj = bpy.context.object
        obj.name, obj.scale, obj.rotation_euler.y = label, scale, angle
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        bind(obj, mat, bone)

    def rings(label, rows, mat, bone):
        verts, faces = [], []
        for r,(z,w,d) in enumerate(rows):
            for i in range(48):
                a = 2*pi*i/48
                fold = 1 + .017*cos(13*a)
                verts.append((w*cos(a)*fold, d*sin(a)*fold+.015, z))
                if r:
                    k = 48*r
                    j = (i+1)%48
                    faces.append((k-48+i,k-48+j,k+j,k+i))
        data = bpy.data.meshes.new(label)
        data.from_pydata(verts, [], faces)
        obj = bpy.data.objects.new(label, data)
        bpy.context.collection.objects.link(obj)
        bind(obj, mat, bone)

    if not mother:
        cap = material("Ochre", (.49,.205,.036))
        oval("Beanie", (0, .012, 1.759), (.141,.159,.115), cap, -.12)
        rings("Folded brim", [(1.685,.14,.156),(1.69,.144,.16),(1.739,.141,.157),(1.744,.138,.154)], cap,"Head")
        return
    hair = material("Chestnut", (.045,.019,.013))
    metal = material("Bronze", (.185,.072,.026))
    cream = material("Porcelain", (.86,.68,.45))
    linen = material("Indigo", (.045,.099,.105))
    oval("Chignon", (0, .132, 1.686), (.099,.094,.103), hair)
    oval("Crown", (0,.041,1.724), (.109,.098,.082), hair)
    for sign in (-1,1):
        oval("Side lock", (.094*sign,.032,1.662), (.025,.066,.106), hair, .1*sign)
        oval("Pearl", (.104*sign,-.027,1.595), (.008,.008,.012), cream)
        bpy.ops.mesh.primitive_torus_add(major_radius=.035, minor_radius=.0023,
            major_segments=36, minor_segments=8, location=(sign*.042,-.126,1.635),
            rotation=(pi/2,0,sign*.13))
        obj = bpy.context.object
        obj.scale.y = .80
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        bind(obj, metal, "Head")
        oval("Temple", (.083*sign,-.064,1.64), (.0025,.066,.0025), metal)
    oval("Bridge", (0,-.131,1.639), (.012,.003,.003), metal)
    rings("Apron", [(.61,.252,.19),(.67,.25,.19),(.89,.23,.18),(1.04,.216,.174)], linen, "Hips")
    rings("Apron piping", [(.628,.254,.192),(.635,.254,.192)], cream, "Hips")
    rings("Sash", [(1.024,.219,.178),(1.065,.216,.175)], linen, "Hips")
    oval("Scarf", (0,.029,1.465), (.128,.12,.039), linen, bone="Chest")
    oval("Pin", (.058,-.076,1.455), (.015,.009,.015), cream, bone="Chest")
