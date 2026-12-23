"""Build playable character variants in isolated Blender sessions."""
from math import radians
from pathlib import Path
import sys

import bpy
import bmesh
from mathutils import Quaternion, Vector


ROOT = Path(__file__).resolve().parents[2]
HEIGHT = 1.80
FPS = 24
X = (1, 0, 0)
Y = (0, 1, 0)
Z = (0, 0, 1)


def import_hero(source):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    bpy.ops.import_scene.gltf(filepath=str(source.resolve()))
    mesh, = (obj for obj in bpy.context.scene.objects if obj.type == "MESH")
    world = mesh.matrix_world.copy()
    mesh.parent = None
    mesh.matrix_world = world
    bpy.ops.object.select_all(action="DESELECT")
    mesh.select_set(True)
    bpy.context.view_layer.objects.active = mesh
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    lo = Vector(tuple(min(c[i] for c in mesh.bound_box) for i in range(3)))
    hi = Vector(tuple(max(c[i] for c in mesh.bound_box) for i in range(3)))
    offset = Vector(((lo.x + hi.x) / 2, 0, lo.z))
    for vertex in mesh.data.vertices:
        vertex.co = (vertex.co - offset) * (HEIGHT / (hi.z - lo.z))
    bpy.context.view_layer.update()
    if len(mesh.data.polygons) > 36000:
        simplify = mesh.modifiers.new("Reduce test mesh", "DECIMATE")
        simplify.ratio = 36000 / len(mesh.data.polygons)
        bpy.ops.object.modifier_apply(modifier=simplify.name)
    mesh.name = "HeroMesh"
    for material in mesh.data.materials:
        if material is None or material.node_tree is None:
            continue
        shader = next(node for node in material.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
        for key, value in (("Metallic", 0.0), ("Roughness", 0.78)):
            for link in list(shader.inputs[key].links):
                material.node_tree.links.remove(link)
            shader.inputs[key].default_value = value
    return mesh


# Palm-down rest landmarks sampled on the source mesh, in metres.
DIGITS = {
    "Thumb": ((.733, -.028, 1.401), (.756, -.045, 1.393), (.774, -.055, 1.38), (.788, -.057, 1.369)),
    "Index": ((.789, -.015, 1.407), (.824, -.019, 1.402), (.849, -.021, 1.395), (.868, -.02, 1.389)),
    "Middle": ((.791, .009, 1.407), (.831, .008, 1.402), (.856, .006, 1.395), (.88, .006, 1.39)),
    "Ring": ((.788, .032, 1.405), (.825, .031, 1.40), (.849, .03, 1.393), (.865, .03, 1.388)),
    "Little": ((.782, .054, 1.403), (.81, .055, 1.402), (.83, .054, 1.396), (.846, .053, 1.391)),
}


def fingers():
    for side, sign in (("L", 1), ("R", -1)):
        for digit, points in DIGITS.items():
            parent = f"Hand.{side}"
            chain = [(x * sign, y, z) for x, y, z in points]
            for i, (start, end) in enumerate(zip(chain, chain[1:]), 1):
                name = f"{digit}{i}.{side}"
                yield name, start, end, parent
                parent = name


def skeleton():
    return [
        ("Hips", (0, .026, .83), (0, .025, 1.00), None),
        ("Spine", (0, .025, 1.00), (0, .031, 1.19), "Hips"),
        ("Chest", (0, .031, 1.19), (0, .015, 1.43), "Spine"),
        ("Neck", (0, .015, 1.43), (0, -.006, 1.55), "Chest"),
        ("Head", (0, -.006, 1.55), (0, -.032, 1.77), "Neck"),
        ("Jaw", (0, -.024, 1.60), (0, -.102, 1.54), "Head"),
    ] + [
        (f"{part}.{side}", (sign * start[0], *start[1:]), (sign * end[0], *end[1:]), parent)
        for side, sign in (("L", 1), ("R", -1))
        for part, start, end, parent in (
            ("Shoulder", (.035, .028, 1.414), (.241, .019, 1.409), "Chest"),
            ("UpperArm", (.241, .019, 1.409), (.503, .002, 1.400), f"Shoulder.{side}"),
            ("Forearm", (.503, .002, 1.400), (.726, -.008, 1.401), f"UpperArm.{side}"),
            ("Hand", (.726, -.008, 1.401), (.789, .014, 1.402), f"Forearm.{side}"),
            ("Thigh", (.105, .028, .831), (.119, .004, .429), "Hips"),
            ("Shin", (.119, .004, .429), (.128, .039, .107), f"Thigh.{side}"),
            ("Foot", (.128, .039, .107), (.139, -.119, .048), f"Shin.{side}"),
            ("Toe", (.139, -.119, .048), (.139, -.20, .04), f"Foot.{side}"),
        )
    ] + list(fingers())


def point_segment_distance(pos, head, tail):
    direction = tail - head
    t = min(1.0, max(0.0, (pos - head).dot(direction) / direction.length_squared))
    return (pos - head - t * direction).length


def skin(mesh):
    definitions = skeleton()
    armature = bpy.data.armatures.new("HeroSkeleton")
    rig = bpy.data.objects.new("HeroRig", armature)
    bpy.context.collection.objects.link(rig)
    rig.show_in_front = True
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    for name, head, tail, parent in definitions:
        bone = armature.edit_bones.new(name)
        bone.head, bone.tail = head, tail
        if parent:
            bone.parent = armature.edit_bones[parent]
            bone.use_connect = (bone.head - bone.parent.tail).length < .001
    bpy.ops.object.mode_set(mode="OBJECT")

    groups = {name: mesh.vertex_groups.new(name=name) for name, *_ in definitions}
    joints = {name: (Vector(head), Vector(tail)) for name, head, tail, _ in definitions}
    for v in mesh.data.vertices:
        px, _, pz = v.co
        side = "L" if px >= 0 else "R"
        if abs(px) > .73 and pz > 1.30:
            # Keep adjacent fingertips independent even where the scan bridges them.
            digit = "Thumb" if v.co.y < -.034 else min(
                ("Index", "Middle", "Ring", "Little"),
                key=lambda d: abs(DIGITS[d][1][1] - v.co.y))
            names = [f"Hand.{side}"] + [f"{digit}{i}.{side}" for i in (1, 2, 3)]
        elif pz < .12 and v.co.y < -.075:
            names = [f"Foot.{side}", f"Toe.{side}"]
        elif abs(px) > .295 and pz > 1.23:
            names = [f"{part}.{side}" for part in ("Shoulder", "UpperArm", "Forearm", "Hand")]
        elif pz < .94:
            names = [f"{part}.{side}" for part in ("Thigh", "Shin", "Foot")]
            if pz > .72:
                names.append("Hips")
        elif pz > 1.515 and v.co.y < -.065 and abs(px) < .1:
            jaw = min(1, max(0, (1.577 - pz) / .026))
            for name, weight in (("Head", 1 - jaw), ("Jaw", jaw)):
                if weight:
                    groups[name].add([v.index], weight, "REPLACE")
            continue
        elif pz > 1.49 and abs(px) < .20:
            names = ["Head", "Neck"]
        else:
            names = ["Hips", "Spine", "Chest", "Neck", f"Shoulder.{side}"]
            if abs(px) > .17 and pz > 1.27:
                names.append(f"UpperArm.{side}")
        distances = sorted((point_segment_distance(v.co, *joints[name]), name) for name in names)[:4]
        radius = .008 if abs(px) > .73 else .028
        values = [(name, 1 / (distance + radius) ** 4) for distance, name in distances]
        total = sum(weight for _, weight in values)
        weights = [(name, weight / total) for name, weight in values if weight / total >= .02]
        total = sum(weight for _, weight in weights)
        for name, weight in weights:
            groups[name].add([v.index], weight / total, "REPLACE")

    mesh.parent = rig
    deform = mesh.modifiers.new("Hero skin", "ARMATURE")
    deform.object = rig
    deform.use_deform_preserve_volume = True
    return rig


def turn(rig, name, *axes):
    bone = rig.pose.bones[name]
    rest = bone.bone.matrix_local.to_quaternion()
    q = Quaternion()
    for axis, angle in axes:
        q = q @ Quaternion(axis, radians(angle))
    bone.rotation_mode = "QUATERNION"
    bone.rotation_quaternion = rest.inverted() @ q @ rest


def pose(rig, stride=0, step=0, arms=0, rise=0, squat=0, wave=0, drift=0,
         bend=0, nod=0, speak=0, gesture=0, breath=0, tension=0):
    hips = rig.pose.bones["Hips"]
    hips.location = hips.bone.matrix_local.to_3x3().inverted() @ Vector((0, 0, rise - squat * .23))
    turn(rig, "Chest", (X, 9 * squat - breath), (Z, stride * 5 + gesture * 5))
    turn(rig, "Spine", (X, 10 * squat + step * .11), (Z, stride * -2))
    turn(rig, "Neck", (X, nod * .35), (Z, drift * .45))
    turn(rig, "Head", (X, nod * .65 - squat * 13), (Y, drift * .5), (Z, drift * .65))
    turn(rig, "Jaw", (X, speak * 5))
    for side, sign in (("L", 1), ("R", -1)):
        phase = stride * sign
        swing = max(0, bend * sign)
        knee = max(0, phase) * step * .58 + squat * 48 + swing * step * 1.32
        turn(rig, f"Thigh.{side}", (X, phase * step - squat * 28 - swing * step * .56))
        turn(rig, f"Shin.{side}", (X, knee))
        turn(rig, f"Foot.{side}", (X, -knee * .47 - phase * step * .40))
        turn(rig, f"Toe.{side}", (X, -max(0, phase) * step * .54))
        turn(rig, f"Shoulder.{side}", (Y, -sign * (breath + gesture * 2)))
        reaching = wave if side == "R" else 0
        offer = gesture if side == "L" else 0
        turn(rig, f"UpperArm.{side}", (X, -phase * arms - reaching * 17 - offer * 16), (Y, sign * (79 - reaching * 68 - offer * 14)))
        turn(rig, f"Forearm.{side}", (Z, -sign * (12 + reaching * 40 + offer * 48 + arms * .7)), (Y, -sign * reaching * 35))
        turn(rig, f"Hand.{side}", (Y, sign * (drift * reaching * 4 - offer * 7)), (X, offer * 12))
        for digit, factor in zip(DIGITS, (.37, .75, .9, 1, 1.12)):
            curl = (1 - reaching) * (1 - .78 * offer) * (8 + breath + tension * 17 + arms * .18)
            for index, scale in enumerate((1, 1.25, .55), 1):
                turn(rig, f"{digit}{index}.{side}", (Y, sign * curl * scale * factor))


def animate(rig, mesh):
    scene = bpy.context.scene
    scene.render.fps = FPS
    scene.frame_start = 1
    scene.frame_end = 73
    state = rig.animation_data_create()
    actions = {
        "Idle": [(1, {}), (29, {"breath": 1.6, "drift": 1.8}), (56, {"drift": -1.5}), (73, {})],
        "Uneasy": [(1, {"nod": 7}), (18, {"nod": 14, "drift": -13, "tension": .7}),
                    (42, {"nod": 17, "drift": -10, "tension": 1, "breath": 2}),
                    (58, {"nod": 9, "tension": .6}), (73, {"nod": 7})],
        "Nod": [(1, {"nod": 7}), (10, {"nod": 17, "drift": 2}), (20, {"nod": 6}),
                (38, {"nod": 10, "breath": 1}), (55, {"nod": 7})],
        "Listen": [(1, {"nod": 7}), (24, {"breath": 1.4, "nod": 12, "drift": 3}),
                   (34, {"nod": 6}), (52, {"nod": 8, "drift": -2}), (73, {"nod": 7})],
        "Talk": [(1 + i * 4, {"nod": 6 + n, "speak": v, "gesture": g, "drift": n * .8})
                 for i, (v, n, g) in enumerate([(0,0,0),(.9,2,.15),(.2,3,.5),(.8,1,.9),(0,0,1),
                     (.55,-2,.93),(.1,-2,.78),(.8,0,.66),(.3,2,.55),(1,3,.45),(.2,1,.35),
                     (.65,0,.18),(0,0,0),(0,0,0)])],
        "CrouchIdle": [(1, {"squat": 1}), (33, {"squat": 1, "breath": 1.7, "drift": 2}), (65, {"squat": 1})],
        **{clip: [(1, {"stride": 1}), (1+t, {"bend": 1, "rise": .03}),
                  (1+2*t, {"stride": -1}), (1+3*t, {"bend": -1, "rise": .03}),
                  (1+4*t, {"stride": 1})] for clip,t in [("Walk",6),("Run",4),("CrouchWalk",8)]},
        "Wave": [(1, {}), (10, {"wave": 1, "drift": 4}), (15, {"wave": 1, "drift": -4}),
                 (20, {"wave": 1, "drift": 4}), (25, {"wave": 1, "drift": -4}), (40, {})],
        "Jump": [(1, {}), (7, {"squat": .63}), (13, {"squat": .1, "wave": .22}),
                 (18, {"squat": .4}), (24, {})],
    }
    settings = {"Walk": (25, 16, 0), "Run": (39, 27, 0), "CrouchWalk": (16, 9, 1)}
    sole_indices = [vertex.index for vertex in mesh.data.vertices if vertex.co.z < .13]
    hips = rig.pose.bones["Hips"]
    local_up = hips.bone.matrix_local.to_3x3().inverted() @ Vector(Z)
    for name, keys in actions.items():
        state.action = bpy.data.actions.new(name)
        step, arms, squat = settings.get(name, (0, 0, 0))
        for frame, values in keys:
            args = {"step": step, "arms": arms, "squat": squat} | values
            pose(rig, **args)
            for bone in rig.pose.bones:
                bone.keyframe_insert(data_path="rotation_quaternion", frame=frame, group=bone.name)
            rig.pose.bones["Hips"].keyframe_insert(data_path="location", frame=frame, group="Hips")
        # Align the lowest shoe with the ground at the contact poses. The
        # controller provides vertical motion for the actual jump.
        for frame, values in keys:
            scene.frame_set(frame)
            evaluated = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
            sole = min(evaluated.data.vertices[index].co.z for index in sole_indices)
            clearance = .04 if name == "Run" and values.get("rise", 0) > 0 else .002
            hips.location += local_up * (clearance - sole)
            hips.keyframe_insert(data_path="location", frame=frame, group="Hips")
        action = state.action
        track = state.nla_tracks.new()
        track.name = name
        track.strips.new(name, 1, action)
        track.mute = True
    state.action = bpy.data.actions["Idle"]
    scene.frame_set(1)


def school_age(mesh, rig):
    # Apply the same deformation to rest joints and skin to keep the binds aligned.
    def reshape(p):
        head = min(1.0, max(0.0, (p.z - 1.47) / .1))
        return Vector((p.x * (.945 + head * .17), p.y * (.98 + head * .14),
                       p.z * .972 + max(0, p.z - 1.5) * .168))

    for vertex in mesh.data.vertices:
        vertex.co = reshape(vertex.co)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    rest = [(bone, reshape(bone.head), reshape(bone.tail)) for bone in rig.data.edit_bones]
    for bone, head, tail in rest:
        bone.head, bone.tail = head, tail
    bpy.ops.object.mode_set(mode="OBJECT")


def first_person_skin(mesh):
    # A second skin shares the skeleton. Cut away the camera-facing hood and head.
    body = mesh.copy()
    body.data = mesh.data.copy()
    body.name = body.data.name = "FirstPersonBody"
    bpy.context.collection.objects.link(body)
    bm = bmesh.new()
    bm.from_mesh(body.data)
    cut = [v for v in bm.verts if v.co.z > 1.36 and abs(v.co.x) < .26]
    bmesh.ops.delete(bm, geom=cut, context="VERTS")
    for vertex in bm.verts:
        # Keep the neckline behind the eye, even looking almost straight down.
        chest = min(1, max(0, (vertex.co.z - .69) / .62))
        spine = min(1, max(0, (.49 - abs(vertex.co.x)) / .23))
        vertex.co.y += (.10 + .29 * chest * spine) * min(1, max(0, (vertex.co.z - .21) / .62))
    bm.to_mesh(body.data)
    bm.free()


def build(source, character):
    mesh = import_hero(source)
    rig = skin(mesh)
    if character == "ChildHero":
        school_age(mesh, rig)
    elif character != "Hero":
        sys.path.insert(0, str(Path(__file__).parent))
        from wardrobe import dress
        dress(mesh, rig, character)
    for vertex in mesh.data.vertices:
        if not 1 <= len(vertex.groups) <= 4 or abs(sum(g.weight for g in vertex.groups) - 1) > .0001:
            raise ValueError(f"Bad skin at {vertex.index}")
    animate(rig, mesh)
    if character in ("Hero", "ChildHero"):
        first_person_skin(mesh)
    bpy.ops.object.select_all(action="DESELECT")
    rig.select_set(True)
    mesh.select_set(True)
    for obj in rig.children:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = rig
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.file.pack_all()
    bpy.ops.wm.save_as_mainfile(filepath=str(ROOT / f"art/characters/{character}.blend"), compress=True)
    rig.animation_data.action = None
    for track in rig.animation_data.nla_tracks:
        track.mute = False
    pose(rig)
    for bone in rig.pose.bones:
        bone.rotation_quaternion = Quaternion()
    rig.pose.bones["Hips"].location = (0, 0, 0)
    bpy.ops.export_scene.gltf(
        filepath=str(ROOT / f"src/game/characters/{character}.glb"), export_format="GLB",
        use_selection=True, export_animations=True, export_animation_mode="NLA_TRACKS",
        export_optimize_animation_size=True, export_image_format="AUTO",
    )
    print(f"HERO RIG PASS · {len(rig.data.bones)} bones · {len(mesh.data.polygons)} faces")


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:]
    build(Path(args[0]), args[1] if len(args) > 1 else "Hero")
