"""Run inside Blender via exec(compile(...)), with __file__ set to this path.
Coordinates follow the plan: x right, y toward back garden, h up, in metres.
"""

from math import cos, pi, sin
from pathlib import Path
from random import Random

import bpy
import numpy as np
from mathutils import Vector

root = Path(__file__).resolve().parents[2]
out = root / "src/game/level/home"
out.mkdir(exist_ok=True)
rng = Random(401)
rand = rng.uniform
scene = bpy.data.scenes.new("Family Home")
bpy.context.window.scene = scene
scene.world = bpy.data.worlds.new("Blue hour")
scene.world.color = (0.09, 0.13, 0.21)
groups = {}
smooth = {}
mats = {}
colliders = []
lights = []
R = pi / 2


def grain(kind):
    n = 512
    v, u = np.mgrid[:n, :n] / n
    g = np.random.default_rng(17)

    def noise(w, h):
        a = g.normal(size=(h, w))
        i, j = (u * w).astype(int), (v * h).astype(int)
        x, y = u * w - i, v * h - j
        return sum(
            a[(j + b) % h, (i + c) % w] * (y if b else 1 - y) * (x if c else 1 - x)
            for b in (0, 1)
            for c in (0, 1)
        )

    t = noise(n, n) * 0.035 + noise(32, 32) * 0.03 + noise(6, 6) * 0.045
    if kind in ("oak", "cedar", "floor"):
        t += noise(6, 160) * 0.12 + noise(10, 400) * 0.07 + np.sin(v * 600 + noise(4, 14) * 2) * 0.04
        if kind == "floor":
            t += noise(1, 8) * 0.09 - 0.48 * (
                (v * 8 % 1 < 0.016) | ((u + np.floor(v * 8) * 0.39) % 1 < 0.004)
            )
    if kind in ("rug", "check", "linen"):
        t += 0.055 * ((-1.0) ** (u * n) + (-1.0) ** (v * n)) + noise(n, n) * 0.06
        if kind == "check":
            t -= 0.26 * ((u * 12 % 1 < 0.5) * 1.0 + (v * 12 % 1 < 0.5))
    if kind == "rug":
        t += 0.25 * np.cos(36 * pi * u) * np.cos(36 * pi * v)
        t += 0.32 * np.sign(np.cos(18 * pi * u) + np.cos(18 * pi * v)) * np.cos(v * 33)
        t += 0.24 * np.cos(6 * pi * u) * np.cos(6 * pi * v)
    if kind == "grass":
        t += noise(192, 192) * 0.2 + noise(50, 50) * 0.13
    if kind == "tile":
        t -= 0.43 * ((v * 4 % 1 < 0.014) | (u * 4 % 1 < 0.014))
    if kind == "roof":
        t += 0.25 * np.cos(u * 32 * pi) - 0.46 * (v * 6 % 1 < 0.065)
    return np.clip(1 + t, 0.15, 1.7)


def material(key, hexcode, texture="", rough=0.66, metal=0, glow=0):
    m = bpy.data.materials.new("Home_" + key)
    color = (np.array(list(bytes.fromhex(hexcode))) / 255) ** 2.2
    m.diffuse_color = (*color, 1)
    if not m.node_tree:
        m.use_nodes = True
    tree = m.node_tree
    bs = next(n for n in tree.nodes if n.type == "BSDF_PRINCIPLED")
    bs.inputs["Base Color"].default_value = (*color, 1)
    bs.inputs["Metallic"].default_value = metal
    bs.inputs["Roughness"].default_value = rough
    if glow:
        bs.inputs["Emission Color"].default_value = (*color, 1)
        bs.inputs["Emission Strength"].default_value = glow
    if texture:
        img = bpy.data.images.new("Home_" + key, 512, 512, alpha=False)
        rgba = np.ones((512, 512, 4), dtype=np.float32)
        rgba[:, :, :3] = np.clip(grain(texture)[:, :, None] * color, 0, 1) ** (1 / 2.2)
        img.pixels.foreach_set(rgba.ravel())
        img.pack()
        node = tree.nodes.new("ShaderNodeTexImage")
        node.image = img
        node.location = (-580, 280)
        tree.links.new(node.outputs[0], bs.inputs["Base Color"])
    mats[key] = (m, texture)


for args in [
    ("paint", "ddd2bc", "plaster"),
    ("cream", "f5eada"),
    ("stone", "89837b", "stone", 0.32),
    ("oak", "af7952", "oak", 0.42),
    ("walnut", "664334", "oak"),
    ("floor", "a87954", "floor", 0.42),
    ("cedar", "ae9882", "cedar"),
    ("roof", "364252", "roof", 0.35, 0.3),
    ("tiles", "b5bdb2", "tile", 0.29),
    ("sage", "799387", "plaster"),
    ("linen", "d9c6ad", "linen"),
    ("check", "e6b88b", "check"),
    ("sofa", "787064", "linen"),
    ("rug", "a44f38", "rug"),
    ("blue", "38617b", "linen"),
    ("rose", "b37670", "linen"),
    ("grass", "435530", "grass"),
    ("bark", "584034", "cedar"),
    ("pine", "203b29"),
    ("leaf", "476539"),
    ("lime", "829549"),
    ("red", "bd4029"),
    ("amber", "eda544"),
    ("ink", "232427", "", 0.35),
    ("iron", "434547", "", 0.31, 0.55),
    ("steel", "b7b6ac", "", 0.25, 0.8),
    ("gold", "bd8f4d", "", 0.31, 0.53),
    ("china", "fff5dc", "", 0.23),
    ("lamp", "ffcf80", "", 0.35, 0, 3),
    ("screen", "233342", "", 0.19, 0.28),
    ("paper", "f6eacc"),
    ("sky", "7caac0"),
    ("sea", "455c70"),
    ("peach", "e8a176"),
    ("clay", "aa5f40"),
]:
    material(*args)


def mesh(points, faces, mat, b=0.0):
    vertices, polys, slots, indices = groups.setdefault((part, b), ([], [], [], []))
    if mat not in slots:
        slots.append(mat)
    k = len(vertices)
    vertices.extend((-x, -y, z) for x, y, z in points)
    polys.extend(tuple(k + i for i in f) for f in faces)
    indices.extend([slots.index(mat)] * len(faces))


def solid(poly, z, h, m, b=0):
    n = len(poly)
    faces = [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
    faces.extend((i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n))
    mesh([(x, y, t) for t in (z, z + h) for x, y in poly], faces, m, b)


def box(x, y, z, w, d, h, m, b=0, a=0, block=False):
    if block:
        colliders.append((x, y, z, w, d, h, a))
    solid(
        [
            (x + i * w * cos(a) / 2 - j * d * sin(a) / 2, y + i * w * sin(a) / 2 + j * d * cos(a) / 2)
            for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))
        ],
        z - h / 2,
        h,
        m,
        b,
    )


def stem(p, q, r, m, s=None, n=12):
    p, q = Vector(p), Vector(q)
    axis = (q - p).normalized()
    v = axis.orthogonal().normalized()
    u = axis.cross(v)
    if s is None:
        s = r
    pts = [
        c + rad * (cos(2 * pi * i / n) * v + sin(2 * pi * i / n) * u)
        for c, rad in ((p, r), (q, s))
        for i in range(n)
    ]
    mesh(
        pts,
        [tuple(reversed(range(n))), tuple(range(n, 2 * n))]
        + [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)],
        m,
    )


def pot(x, y, z, r, h, m, s=None):
    stem((x, y, z), (x, y, z + h), r, m, s, 24)


def oval(x, y, z, w, d, h, m, n=12):
    k = n // 2
    pts = [
        (x + w * cos(t) * cos(a), y + d * cos(t) * sin(a), z + h * sin(t))
        for t in [pi * (j / k - 0.5) for j in range(1, k)]
        for a in [2 * pi * i / n for i in range(n)]
    ]
    pts.extend([(x, y, z - h), (x, y, z + h)])
    l = len(pts) - 2
    faces = []
    for i in range(n):
        j = (i + 1) % n
        faces.extend([(l, j, i), (l + 1, l - n + i, l - n + j)])
        faces.extend((a + i, a + j, a + j + n, a + i + n) for a in range(0, l - n, n))
    start = len(groups.get((part, 0), [[], []])[1])
    mesh(pts, faces, m)
    smooth.setdefault(part, []).append((start, len(faces)))


def plant(x, y, z, r):
    pot(x, y, z, r * 0.76, r * 1.5, "clay", r)
    pot(x, y, z + r * 1.42, r * 1.06, 0.02, "walnut")
    for i in range(17):
        a = i * 2.4
        t = rand(0.5, 1.6) * r
        p = (x, y, z + 1.5 * r)
        q = (x + t * cos(a), y + t * sin(a), z + r * rand(2, 4))
        stem(p, q, 0.012, "pine", 0.003, 5)
        oval(*q, r * 0.52, r * 0.5, r * 0.69, rng.choice(["leaf", "pine", "lime"]), 8)


def light(name, x, y, z, power, radius, col, shadow=True):
    lights.append((name, x, y, z, power, radius, col, shadow))


# Shell and trim
part = "Foundation"
outline = [(0.634 * 2, 0), (7.5, 0), (7.5, 7.125), (0, 7.125), (0, 1.268)]
solid(outline, -0.32, 0.32, "floor")
solid(outline, 2.60, 0.13, "paint")
for z in (-0.16, 2.76):
    colliders.extend(
        [
            (4.385, 3.56, z, 6.25, 7.12, 0.32, 0),
            (0.63, 4.19, z, 1.26, 5.86, 0.32, 0),
            (0.95, 0.95, z, 1.81, 0.93, 0.32, -pi / 4),
        ]
    )
box(5.335, 1.125, 0.003, 4.33, 2.25, 0.006, "tiles")
box(5.975, 3.17, 0.003, 3.05, 1.6, 0.006, "tiles")


def wall(x, y, length, a, t, openings=(), outside=False):
    def piece(u, z, w, h, m="paint", off=0, depth=t, b=0, block=False):
        box(x + u * cos(a) - off * sin(a), y + u * sin(a) + off * cos(a), z, w, depth, h, m, b, a, block)

    def section(u, w, bottom, top):
        if w < 0.001:
            return
        h = top - bottom
        piece(u, (bottom + top) / 2, w, h, block=True)
        if outside:
            piece(u, (bottom + top) / 2, w, h, "cedar", -t / 2 - 0.009, 0.018)
            count = max(1, round(w / 0.135))
            for i in range(count):
                piece(
                    u - w / 2 + (i + 0.5) * w / count,
                    (bottom + top) / 2,
                    0.015,
                    h,
                    "cedar",
                    -t / 2 - 0.025,
                    0.023,
                    0.003,
                )
            if bottom == 0:
                piece(u, -0.16, w, 0.32, "stone")
        if bottom == 0:
            for sign in [1] if outside else [-1, 1]:
                piece(u, 0.047, w, 0.094, "cream", sign * (t / 2 + 0.01), 0.02, 0.003)

    last = 0
    for mid, w, low, top in openings:
        section((last + mid - w / 2) / 2, mid - w / 2 - last, 0, 2.73)
        last = mid + w / 2
        section(mid, w, top, 2.73)
        if low:
            section(mid, w, 0, low)
            colliders.append((x + mid * cos(a), y + mid * sin(a), (low + top) / 2, w, 0.05, top - low, a))
            piece(mid, low, w + 0.16, 0.045, "oak", 0.07, 0.26, 0.006)
            piece(mid + w * (0.29 if w > 2 else 0), (top + low) / 2, 0.052, top - low, "ink", 0, 0.10)
            piece(mid, top + 0.11, w + 0.28, 0.028, "iron", 0.23, 0.035)
            for sign in (-1, 1):
                for i in range(10):
                    pos = mid + sign * (w / 2 + 0.05 - i * w * 0.018)
                    piece(
                        pos,
                        (top + 0.1 + low - 0.09) / 2,
                        w * 0.023,
                        top - low + 0.19,
                        "check" if w > 2 else "linen",
                        0.223 + 0.027 * cos(i * 1.4),
                        0.035,
                        0.009,
                    )
        for sign in (-1, 1):
            piece(
                mid + sign * (w / 2 + 0.028),
                (low + top) / 2,
                0.075,
                top - low + 0.07,
                "ink" if outside else "oak",
                0,
                t + 0.07,
                0.006,
            )
        piece(mid, top, w + 0.13, 0.07, "ink" if outside else "oak", 0, t + 0.07, 0.006)
        if low:
            piece(mid, low, w + 0.12, 0.06, "ink", -0.05, t + 0.08, 0.004)
    section((last + length) / 2, length - last, 0, 2.73)


part = "Cladding"
wall(1.09, -0.125, 6.66, 0, 0.25, [(4.11, 2.75, 0.75, 2.30)], True)
wall(7.625, 0, 7.125, R, 0.25, [], True)
wall(7.75, 7.25, 8, pi, 0.25, [(1.65, 1.4, 0.9, 2.25)], True)
wall(-0.125, 7.125, 6.035, -R, 0.25, [(1.645, 1.2, 0.9, 2.25), (4.695, 1.2, 0.9, 2.25)], True)
wall(-0.162, 1.252, 2, -pi / 4, 0.25, [(1, 0.98, 0, 2.12)], True)
part = "Partitions"
wall(3.11, 0, 7.125, R, 0.12, [(2.98, 1, 0, 2.09), (4.5, 0.88, 0, 2.09)])
wall(0, 3.66, 3.05, 0, 0.12)
wall(3.17, 2.31, 4.33, 0, 0.12, [(0.58, 0.94, 0, 2.09)])
wall(4.39, 2.37, 4.755, R, 0.12, [(0.8, 0.84, 0, 2.09), (2.73, 0.88, 0, 2.09)])
wall(4.45, 4.03, 3.05, 0, 0.12)

part = "Roof"


# Intersecting gables with valleys along the corner diagonals.
def roof(x, y):
    return 2.76 + 1.88 * max(1 - abs(x - 4.45) / 3.66, 1 - abs(y - 4.18) / 3.94)


def ridge(strip):
    top = [(x, y, roof(x, y)) for x, y in strip]
    low = [(x, y, z - 0.14) for x, y, z in top]
    n = len(top)
    mesh(
        low + top,
        [tuple(range(n, 2 * n)), tuple(reversed(range(n)))]
        + [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)],
        "roof",
    )
    for p, q in zip(top, top[1:] + top[:1]):
        stem(p, q, 0.045, "iron")


for sx in (-1, 1):
    for sy in (-1, 1):
        c = (4.45, 4.18)
        a = (4.45 + 3.66 * sx, 4.18)
        b = (4.45, 4.18 + 3.94 * sy)
        corner = (a[0], b[1])
        far = -0.55 if sx < 0 else a[0]
        near = -0.56 if sy < 0 else b[1]
        for tri in [[c, a, corner], [c, corner, b]]:
            if sx * sy < 0:
                tri.reverse()
            ridge(tri)
        if sx < 0:
            ridge(
                [
                    (far, min(a[1], b[1])),
                    (0.79, min(a[1], b[1])),
                    (0.79, max(a[1], b[1])),
                    (far, max(a[1], b[1])),
                ]
            )
        if sy < 0:
            ridge(
                [
                    (min(a[0], b[0]), near),
                    (max(a[0], b[0]), near),
                    (max(a[0], b[0]), 0.24),
                    (min(a[0], b[0]), 0.24),
                ]
            )
solid([(0.91, -0.32), (7.89, -0.32), (7.89, 7.46), (-0.35, 7.46), (-0.35, 0.91)], 2.64, 0.12, "iron")
for i in range(58):
    u = 1.09 + i * 0.115
    for x, y, w, d in [(u, -0.25, 0.113, 0.07), (-0.25, u, 0.07, 0.113)]:
        if y > 7.37:
            continue
        h = max(0.05, roof(x, y) - 2.72)
        box(x, y, 2.72 + h / 2, w, d, h, "cedar")
for x, y in [(-0.30, 1.24), (7.76, -0.29), (-0.31, 7.36)]:
    pot(x, y, -0.25, 0.055, 3.04, "iron")
    for z in (0.18, 2.3):
        pot(x, y, z, 0.065, 0.038, "steel")
# Back and east gable ends.
for i in range(68):
    u = -0.2 + i * 0.117
    for x, y, w, d in [(u, 7.32, 0.119, 0.08), (7.69, u, 0.08, 0.119)]:
        if y > 7.36:
            continue
        h = max(0.05, roof(x, y) - 2.73)
        box(x, y, 2.72 + h / 2, w, d, h, "cedar")
# Gutter and flashing over the recessed porch.
stem((-0.32, 1.24, 2.735), (1.228, -0.314, 2.735), 0.074, "iron")
stem((-0.32, 1.24, 2.722), (-0.32, 1.24, 0.09), 0.065, "iron")
for i in range(19):
    x = -0.34 + i * 0.085
    box(x, 0.94 - x, 2.685, 0.125, 0.24, 0.097, "walnut", 0.006, -pi / 4)
part = "Entry"
for step in range(2):
    f = -0.177 + step * 0.134
    box(
        f,
        f,
        -0.247 + step * 0.155,
        2.35 - step * 0.26,
        1.935 - step * 0.448,
        0.154,
        "walnut",
        0.01,
        -pi / 4,
    )
    box(
        f, f, -0.17 + step * 0.155, 2.37 - step * 0.26, 1.958 - step * 0.448, 0.022, "oak", 0.006, -pi / 4
    )
for i in range(10):
    f = 0.37 - i * 0.10
    box(f, f, -0.013, 2.04, 0.139, 0.026, "oak", 0.004, -pi / 4)
colliders.append((0.02, 0.02, -0.13, 2.16, 1.6, 0.26, -pi / 4))
box(0.88, -0.12, 1.91, 0.16, 0.16, 0.25, "iron", 0.015, -pi / 4)
box(0.88, -0.12, 1.79, 0.13, 0.13, 0.03, "lamp", 0, -pi / 4)
light("Porch", 0.76, -0.49, 1.52, 2.8, 4.0, "ffb55a")
light("Threshold", -0.63, -0.64, 0.47, 0.43, 2.37, "ffb063", False)
box(1.25, 1.24, 0.01, 1.06, 0.6, 0.02, "sofa", 0.005, -pi / 4)
for i in range(5):
    box(1.47 + i * 0.19, 0.034, 1.52, 0.033, 0.064, 0.08, "gold", 0.008)
for x in [1.53, 1.94]:
    oval(x, 0.13, 1.21, 0.21, 0.11, 0.34, "blue" if x < 1.8 else "walnut")
    for s in (-1, 1):
        stem((x + 0.11 * s, 0.15, 1.42), (x + 0.2 * s, 0.18, 1), 0.079, "ink", 0.06)


def table(x, y, w, d, h):
    box(x, y, h - 0.027, w, d, 0.054, "oak", 0.012, block=True)
    for i in (-1, 1):
        for j in (-1, 1):
            a = x + i * (w / 2 - 0.07)
            b = y + j * (d / 2 - 0.07)
            stem((a, b, 0), (a, b, h - 0.04), 0.023, "walnut", 0.038)
    colliders.append((x, y, h / 2, w - 0.08, d - 0.08, h - 0.07, 0))


def chair(x, y, side):
    table(x, y, 0.41, 0.42, 0.46)
    for i in range(4):
        stem(
            (x + side * 0.18, y - 0.16 + i * 0.11, 0.42),
            (x + side * 0.24, y - 0.16 + i * 0.11, 0.86),
            0.018,
            "oak",
        )
    box(x + side * 0.24, y, 0.85, 0.055, 0.44, 0.098, "walnut", 0.02)


def mug(x, y, z, m):
    pot(x, y, z, 0.041, 0.10, m, 0.049)
    pot(x, y, z + 0.1, 0.04, 0.002, "walnut")
    for i in range(8):

        def p(t):
            return (x + 0.04 + 0.034 * sin(t), y, z + 0.055 + 0.032 * cos(t))

        stem(p(i * pi / 8), p((i + 1) * pi / 8), 0.007, m)


def book(x, y, z, w, d, h):
    m = rng.choice(["blue", "sage", "red", "ink", "rose", "amber"])
    box(x, y, z, w, d, h, m, 0.003)
    box(x, y - d * 0.502, z + h * 0.25, w * 0.76, 0.004, 0.012, "paper")


def pendant(x, y, bottom, r):
    pot(x, y, bottom + 0.12, 0.009, 2.6 - bottom - 0.12, "ink")
    pot(x, y, bottom, r, 0.165, "walnut", r * 0.27)
    pot(x, y, bottom - 0.009, r * 0.965, 0.012, "lamp")
    pot(x, y, bottom + 0.16, 0.044, 0.045, "gold")
    oval(x, y, bottom - 0.015, 0.05, 0.05, 0.052, "lamp")


part = "Kitchen"
table(5.07, 0.46, 1.13, 0.63, 0.76)
chair(4.37, 0.47, -1)
chair(5.79, 0.5, 1)
pendant(5.38, 0.48, 1.66, 0.24)
light("Table", 5.38, 0.51, 1.46, 1.45, 3.15, "ffc078")
plant(6.22, 0.08, 0.78, 0.082)
mug(4.77, 0.55, 0.76, "china")
mug(5.42, 0.43, 0.76, "blue")
box(5.09, 0.4, 0.777, 0.32, 0.24, 0.031, "walnut", 0.009, 0.25)
oval(5.08, 0.39, 0.83, 0.138, 0.084, 0.066, "amber")
for i in range(4):
    x = 4.65 + i * 0.62
    box(x, 1.96, 0.46, 0.616, 0.58, 0.86, "sage", 0.008, block=True)
    for j in range(2):
        box(x, 1.65, 0.265 + j * 0.41, 0.607, 0.038, 0.399, "sage", 0.006)
        box(x, 1.618, 0.383 + j * 0.41, 0.24, 0.03, 0.022, "gold", 0.005)
box(5.585, 1.934, 0.91, 2.52, 0.63, 0.052, "oak", 0.007)
box(5.59, 2.235, 1.21, 2.54, 0.02, 0.54, "tiles")
box(7.15, 1.9, 1.01, 0.67, 0.68, 1.99, "cream", 0.026, block=True)
for z, h in [(0.4, 0.72), (1.4, 1.23)]:
    box(7.15, 1.546, z, 0.67, 0.064, h, "china", 0.018)
    box(6.9, 1.49, z, 0.029, 0.047, 0.25, "steel", 0.006)
for i in range(6):
    box(
        rand(7, 7.38),
        1.5,
        rand(1.2, 1.76),
        0.081,
        0.022,
        0.067,
        rng.choice(["red", "blue", "sage", "amber"]),
        0.006,
    )
box(4.68, 1.944, 0.944, 0.51, 0.36, 0.019, "steel", 0.006)
box(4.68, 1.944, 0.956, 0.46, 0.31, 0.01, "iron")
for dx in (-1, 1):
    box(4.68 + dx * 0.239, 1.944, 0.968, 0.02, 0.36, 0.026, "steel", 0.006)
    box(4.68, 1.944 + dx * 0.165, 0.964, 0.467, 0.022, 0.026, "steel", 0.005)
pot(4.68, 2.165, 0.94, 0.019, 0.26, "steel")
stem((4.68, 2.165, 1.2), (4.68, 1.966, 1.2), 0.016, "steel")
box(5.88, 1.92, 0.95, 0.62, 0.51, 0.025, "ink", 0.009)
box(5.88, 1.61, 0.48, 0.6, 0.05, 0.66, "iron", 0.014)
box(5.88, 1.581, 0.44, 0.52, 0.014, 0.4, "screen", 0.006)
box(5.88, 1.554, 0.69, 0.52, 0.043, 0.035, "steel", 0.005)
for i in range(4):
    pot(5.72 + 0.3 * (i % 2), 1.79 + 0.25 * (i // 2), 0.965, 0.104, 0.008, "iron")
    oval(5.69 + i * 0.13, 1.56, 0.765, 0.027, 0.02, 0.027, "steel")
oval(6.04, 1.83, 1.066, 0.128, 0.121, 0.114, "iron", 20)
pot(6.04, 1.83, 1.166, 0.074, 0.019, "gold")
stem((5.96, 1.83, 1.05), (5.86, 1.83, 1.18), 0.05, "steel", 0.027)
for i in range(12):

    def arc(t):
        return (6.04 + 0.12 * cos(t), 1.83, 1.1 + 0.224 * sin(t))

    stem(arc(i * pi / 12), arc((i + 1) * pi / 12), 0.015, "walnut")
for z in (1.48, 1.91):
    box(5.18, 2.12, z, 1.59, 0.24, 0.04, "oak", 0.006)
    for i in range(7):
        x = 4.57 + i * 0.184
        h = rand(0.10, 0.22)
        pot(x, 2.1, z + 0.02, 0.065, h, rng.choice(["clay", "china", "sage", "walnut"]))
        pot(x, 2.1, z + 0.02 + h, 0.068, 0.021, "gold")
        box(x, 2.033, z + 0.02 + h * 0.5, 0.067, 0.01, 0.054, "linen")
box(5.16, 2.025, 1.454, 1.48, 0.024, 0.016, "lamp")
box(6.35, 2.08, 1.86, 0.74, 0.32, 0.75, "sage", 0.012)
plant(6.57, 1.94, 0.94, 0.088)
light("Worktop", 5.64, 1.74, 1.33, 0.45, 1.62, "ffca87", False)


def rug(x, y, w, d, m):
    for i, mat in enumerate([m, "linen", m, "walnut", m]):
        inset = [0, 0.08, 0.105, 0.18, 0.2][i]
        box(x, y, 0.009 + i * 0.0015, w - inset, d - inset, 0.014, mat)
    for i in range(7):
        box(x, y + (i - 3) * d * 0.1, 0.017, 0.089, 0.089, 0.013, "linen", 0, pi / 4)


def art(x, y, z, w, h):
    box(x, y, z, w, 0.055, h, "walnut", 0.007)
    box(x, y + 0.03, z, w - 0.036, 0.008, h - 0.036, "paper")
    box(x, y + 0.038, z, w * 0.82, 0.01, h * 0.8, "sky")
    oval(x + w * 0.19, y + 0.048, z + h * 0.16, h * 0.113, 0.005, h * 0.113, "peach", 24)
    for i in range(3):
        oval(
            x + w * (i - 1) * 0.16,
            y + 0.051 + i * 0.008,
            z - h * 0.19,
            w * 0.24,
            0.009,
            h * (0.176 + i * 0.015),
            ["sea", "leaf", "pine"][i],
            24,
        )


part = "Living"
rug(1.73, 2.71, 1.27, 1.52, "rug")
box(0.51, 2.58, 0.25, 0.84, 1.81, 0.37, "sofa", 0.052, block=True)
box(0.178, 2.58, 0.53, 0.198, 1.81, 0.64, "sofa", 0.06)
for y in [2.18, 2.98]:
    box(0.6, y, 0.435, 0.62, 0.76, 0.155, "linen", 0.065)
    box(0.336, y, 0.674, 0.226, 0.765, 0.46, "sofa", 0.083)
for y in [1.76, 3.40]:
    box(0.54, y, 0.438, 0.85, 0.14, 0.45, "sofa", 0.055)
    oval(0.52, y + (0.19 if y < 2 else -0.19), 0.665, 0.14, 0.206, 0.202, "rose" if y < 2 else "blue")
plant(0.089, 2.67, 0.93, 0.092)
box(2.864, 1.704, 0.248, 0.36, 1.32, 0.45, "oak", 0.015, block=True)
box(2.883, 1.675, 0.927, 0.076, 1.19, 0.704, "ink", 0.018)
box(2.84, 1.675, 0.927, 0.015, 1.153, 0.667, "screen", 0.006)
for y in [1.26, 2.08]:
    box(2.86, y, 0.534, 0.22, 0.028, 0.137, "iron")
plant(2.71, 0.47, 0, 0.18)
pot(0.94, 3.37, 0, 0.107, 0.026, "iron")
pot(0.94, 3.37, 0.02, 0.014, 1.285, "gold")
pot(0.94, 3.37, 1.16, 0.164, 0.24, "linen", 0.109)
light("Reading", 0.96, 3.2, 1.12, 1.04, 2.75, "ffbc78")
light("Hall", 3.8, 3.07, 2.31, 1.15, 3.54, "ffdbad")
light("HallRear", 3.77, 6.01, 2.34, 0.63, 2.72, "ffd597")


def bed(x, y, w, m):
    box(x, y, 0.26, w, 2, 0.32, "oak", 0.034, block=True)
    box(x, y + 0.959, 0.52, w + 0.05, 0.10, 0.96, "walnut", 0.028)
    box(x, y, 0.469, w - 0.024, 1.92, 0.225, "cream", 0.091)
    box(x, y - 0.25, 0.593, w + 0.02, 1.39, 0.149, m, 0.071)
    box(x, y + 0.38, 0.666, w, 0.16, 0.085, "linen", 0.038)
    for i in range(9):
        v = x + rand(-w * 0.45, w * 0.45)
        oval(v, y + rand(-0.65, 0.12), 0.655, 0.029, rand(0.115, 0.28), 0.018, m)
    for i in range(2 if w > 1 else 1):
        oval(x + ((i - 0.5) * 0.64 if w > 1 else 0), y + 0.679, 0.649, 0.311, 0.215, 0.104, "linen", 24)


def wardrobe(x, y, w):
    box(x, y, 1.095, w, 0.56, 2.19, "oak", 0.012, block=True)
    for i in [-1, 1]:
        box(x + i * w * 0.25, y + 0.29, 1.11, w * 0.5 - 0.008, 0.043, 2.12, "cream", 0.009)
        box(x + i * 0.05, y + 0.334, 1.05, 0.019, 0.03, 0.24, "gold", 0.006)


def shelf(x, y, z, w):
    box(x, y, z, w, 0.236, 0.036, "oak", 0.005)
    for i in range(2):
        box(x + (0.5 - i) * w * 0.74, y, z - 0.084, 0.026, 0.206, 0.143, "iron")
    for i in range(9):
        h = rand(0.16, 0.268)
        book(x - w * 0.42 + i * 0.056, y, z + 0.018 + h / 2, 0.052, 0.17, h)
    plant(x + w * 0.293, y, z + 0.018, 0.07)


part = "Child"
bed(1.86, 6.085, 0.93, "blue")
rug(1.52, 5.094, 1.35, 1.37, "rug")
wardrobe(0.52, 4.01, 0.96)
table(0.336, 5.49, 0.58, 1.16, 0.729)
chair(0.886, 5.48, 1)
shelf(1.69, 3.85, 1.62, 1.15)
art(1.705, 3.751, 1.095, 0.76, 0.67)
plant(0.064, 5.78, 0.938, 0.068)
box(0.397, 5.5, 0.744, 0.32, 0.232, 0.026, "blue", 0.004, 0.12)
for i in range(4):
    stem(
        (0.27, 5.212 + i * 0.021, 0.747),
        (0.429, 5.245 + i * 0.021, 0.747),
        0.006,
        ["red", "blue", "lime", "amber"][i],
    )
pot(0.381, 5.936, 0.73, 0.081, 0.017, "iron")
stem((0.381, 5.936, 0.74), (0.394, 5.94, 1.129), 0.014, "gold")
pot(0.394, 5.94, 1.075, 0.104, 0.11, "blue", 0.049)
pot(0.394, 5.94, 1.07, 0.091, 0.01, "lamp")
light("Desk", 0.43, 5.838, 1.014, 0.67, 1.59, "ffbc69", False)
light("Bedroom", 1.56, 5.18, 2.24, 1.68, 3.8, "ffdaac")
# Teddy and wooden train.
for dx in (-1, 1):
    oval(1.636 + dx * 0.092, 6.415, 1.048, 0.057, 0.052, 0.064, "oak")
    oval(1.636 + dx * 0.099, 6.31, 0.732, 0.077, 0.09, 0.066, "oak")
    oval(1.636 + dx * 0.052, 6.29, 0.98, 0.014, 0.017, 0.015, "ink")
oval(1.636, 6.404, 0.826, 0.126, 0.092, 0.14, "oak")
oval(1.636, 6.404, 0.973, 0.136, 0.12, 0.123, "oak", 18)
oval(1.636, 6.281, 0.931, 0.069, 0.042, 0.051, "linen")
oval(1.636, 6.234, 0.946, 0.024, 0.012, 0.017, "ink")
for i, m in enumerate(["red", "amber", "blue"]):
    x = 1.245 + i * 0.236
    box(x, 4.908, 0.098, 0.215, 0.133, 0.101, m, 0.012)
    for j in (-1, 1):
        stem((x + j * 0.067, 4.826, 0.064), (x + j * 0.067, 4.99, 0.064), 0.038, "walnut")
box(1.305, 4.91, 0.207, 0.086, 0.115, 0.12, "red", 0.008)
pot(1.176, 4.906, 0.14, 0.025, 0.084, "iron", 0.036)
for i in range(11):
    box(
        rand(2.54, 2.84),
        rand(6.16, 6.7),
        0.043,
        0.072,
        0.072,
        0.078,
        rng.choice(["red", "blue", "amber", "sage"]),
        0.006,
        rand(0, 2),
    )
part = "Mother"
bed(6.55, 5.996, 1.4, "rose")
wardrobe(6.21, 4.378, 1.84)
rug(5.327, 6.114, 0.79, 1.54, "linen")
table(5.53, 6.735, 0.445, 0.466, 0.5)
book(5.52, 6.64, 0.534, 0.185, 0.13, 0.058)
pot(5.524, 6.82, 0.5, 0.075, 0.298, "clay", 0.044)
pot(5.524, 6.82, 0.773, 0.134, 0.18, "linen", 0.093)
light("MotherLamp", 5.48, 6.692, 0.888, 0.83, 2.32, "ffb275")
light("MotherCeiling", 5.98, 5.58, 2.29, 1.29, 3.7, "ffdbb4")
plant(7.08, 4.533, 0, 0.186)
part = "Bath"
box(5.97, 2.383, 1.3, 3.04, 0.022, 2.58, "tiles")
box(7.483, 3.18, 1.3, 0.026, 1.57, 2.59, "tiles")
box(4.91, 2.628, 0.428, 0.66, 0.48, 0.835, "sage", 0.014, block=True)
box(4.91, 2.666, 0.85, 0.678, 0.52, 0.078, "china", 0.019)
for k in range(32):
    a = k * pi / 16
    stem(
        (4.91 + 0.256 * cos(a), 2.68 + 0.169 * sin(a), 0.912),
        (4.91 + 0.256 * cos(a + pi / 16), 2.68 + 0.169 * sin(a + pi / 16), 0.912),
        0.028,
        "china",
    )
pot(4.91, 2.67, 0.891, 0.022, 0.004, "steel")
stem((4.91, 2.474, 1.136), (4.91, 2.636, 1.136), 0.017, "steel")
pot(4.91, 2.474, 0.94, 0.018, 0.207, "steel")
box(4.91, 2.421, 1.535, 0.668, 0.054, 0.74, "screen", 0.018)
box(4.91, 2.462, 1.944, 0.61, 0.048, 0.042, "lamp")
box(5.601, 2.671, 0.447, 0.61, 0.558, 0.882, "china", 0.021, block=True)
for y, r, m in [(2.38, 0.246, "steel"), (2.355, 0.18, "screen"), (2.34, 0.142, "iron")]:
    stem((5.6, y, 0.398), (5.6, y - 0.041, 0.398), r, m, n=32)
box(5.6, 2.363, 0.788, 0.55, 0.041, 0.082, "iron")
for z in (0.934, 1.019):
    box(5.57, 2.64, z, 0.412, 0.362, 0.083, "linen", 0.029)
box(6.261, 2.53, 0.53, 0.396, 0.232, 0.674, "china", 0.052, block=True)
oval(6.261, 2.812, 0.267, 0.204, 0.272, 0.219, "china", 20)
oval(6.261, 2.812, 0.462, 0.203, 0.277, 0.047, "cream", 20)
colliders.append((6.26, 2.83, 0.24, 0.4, 0.54, 0.48, 0))
box(7.018, 2.883, 0.086, 0.879, 0.94, 0.16, "china", 0.029, block=True)
pot(7.36, 2.701, 0.87, 0.017, 1.224, "steel")
stem((7.36, 2.701, 2.093), (7.039, 2.701, 2.093), 0.016, "steel")
pot(7.039, 2.701, 2.059, 0.104, 0.03, "iron")
for i in range(8):
    box(7.45 - i * 0.054, 3.36 + 0.023 * cos(i * 1.74), 1.186, 0.067, 0.045, 1.856, "sage", 0.01)
light("Bath", 5.77, 3.301, 2.19, 1.49, 3.19, "d3e5ff")
part = "Lighting"
for x, y in [(5.77, 3.3), (1.56, 5.18), (5.98, 5.58), (3.8, 3.07), (3.77, 6.01)]:
    pot(x, y, 2.539, 0.178, 0.054, "iron")
    pot(x, y, 2.51, 0.159, 0.032, "lamp")
for x, y in [(2.95, 4.217), (4.28, 4.34), (4.28, 2.54), (3.22, 2.18)]:
    box(x, y, 1.09, 0.04, 0.09, 0.09, "cream", 0.005)

part = "Yard"
box(0, 0, -0.426, 85, 85, 0.198, "grass", block=True)
for i in range(15):
    for j in (-1, 1):
        f = -0.85 - i * 0.455
        box(f + j * 0.241, f - j * 0.241, -0.324, 0.652, 0.627, 0.047, "stone", 0.008, -pi / 4)
# A latched gate with diagonal braces at the end of the path.
for x in (-7.68, -6.19):
    box(x, -7.906, 0.5, 0.129, 0.147, 1.86, "walnut", 0.006)
    box(x, -7.906, 1.457, 0.158, 0.172, 0.06, "iron", 0.007)
for z in (0.03, 1.104):
    box(-6.94, -7.857, z, 1.38, 0.081, 0.128, "oak", 0.008)
stem((-7.619, -7.844, 0.078), (-6.25, -7.844, 1.09), 0.054, "oak")
box(-6.361, -7.768, 0.934, 0.269, 0.087, 0.07, "iron", 0.008)
for x, y, w, d in [
    (-8, 1.8, 0.069, 19.6),
    (11.6, 1.8, 0.069, 19.6),
    (1.8, -8, 19.6, 0.069),
    (1.8, 11.6, 19.6, 0.069),
]:
    colliders.append((x, y, 0.876, w, d, 2.6, 0))
    for i in range(133):
        xx = x + (i - 66) * 0.147 if w > d else x
        yy = y + (i - 66) * 0.147 if d > w else y
        box(
            xx,
            yy,
            0.538,
            0.136 if w > d else 0.04,
            0.04 if w > d else 0.136,
            rand(1.68, 1.77),
            "bark",
            0.005,
        )
        if i % 11 == 0:
            box(xx, yy, 0.574, 0.12, 0.12, 1.91, "walnut")
    for z in (0.04, 1.107):
        box(x, y, z, max(w, 0.09), max(d, 0.09), 0.1, "walnut")
oval(-1.922, 0.076, -0.147, 0.174, 0.174, 0.174, "red", 20)
for z in (-0.216, -0.099):
    pot(-1.922, 0.076, z, 0.168, 0.019, "walnut")
pot(-1.473, -0.05, -0.321, 0.163, 0.117, "steel", 0.127)
pot(-1.473, -0.05, -0.204, 0.112, 0.003, "sea")


def leaf(x, y, z, r):
    a = rand(0, 2 * pi)
    k = rand(-0.97, 0.97)
    u = Vector((cos(a), sin(a), 0)) * r
    v = Vector((-sin(a) * k, cos(a) * k, 1 - abs(k))) * r * 0.62
    p = Vector((x, y, z))
    mesh(
        [p + u, p + v, p - u, p - v, p + Vector((0, 0, r * 0.27))],
        [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)],
        rng.choice(["pine", "leaf", "grass", "leaf", "lime"]),
    )


part = "Garden"
for i in range(7000):
    x, y = rand(-8, 10), rand(-8, 10)
    if (x > -0.37 and y > -0.37 and x < 7.9 and y < 7.58) or abs(x - y) < 1.12:
        continue
    for j in range(3):
        xx, yy = x + rand(-0.11, 0.11), y + rand(-0.11, 0.11)
        h = rand(0.045, 0.171)
        pts = [
            (xx - 0.009, yy, -0.339),
            (xx + 0.009, yy, -0.339),
            (xx + rand(-0.09, 0.09), yy + rand(-0.08, 0.08), -0.34 + h),
        ]
        mesh(pts, [(0, 1, 2)], rng.choice(["grass", "leaf", "pine", "lime"]))
for i in range(47):
    x, y = rand(-1.09, -0.58), rand(1.58, 7.05)
    if i % 2:
        x, y = y, x
    for j in range(12):
        oval(
            x + rand(-0.22, 0.22),
            y + rand(-0.22, 0.22),
            rand(-0.27, 0.10),
            0.149,
            0.154,
            0.204,
            rng.choice(["leaf", "pine", "lime"]),
            8,
        )
    for j in range(46):
        leaf(x + rand(-0.35, 0.35), y + rand(-0.35, 0.35), rand(-0.09, 0.276), rand(0.055, 0.122))
    for j in range(5):
        oval(
            x + rand(-0.22, 0.22),
            y + rand(-0.22, 0.22),
            rand(0.11, 0.28),
            0.024,
            0.022,
            0.024,
            rng.choice(["cream", "rose", "amber"]),
            6,
        )
part = "Orchard"
for i in range(47):
    if i < 3:
        x, y = [(-4.2, 3.86), (7.4, -5.38), (-5.7, 8.87)][i]
        colliders.append((x, y, 0.74, 0.394, 0.394, 2.25, 0))
    else:
        a = i * 2.4
        r = rand(15, 24)
        x, y = 1.8 + r * cos(a), 1.8 + r * sin(a)
    h = rand(2.68, 4.84)
    stem((x, y, -0.38), (x + 0.18, y, h), 0.212, "bark", 0.092)
    for j in range(9):
        a = j * 2.4
        p = (x + cos(a) * rand(0.6, 1.68), y + sin(a) * rand(0.61, 1.65), h + rand(-0.53, 1.08))
        stem((x + 0.1, y, h * 0.453), p, 0.086, "bark", 0.018, 8)
        for k in range(7 if i < 3 else 3):
            xx, yy, zz = p[0] + rand(-0.65, 0.65), p[1] + rand(-0.62, 0.63), p[2] + rand(-0.61, 0.63)
            oval(xx, yy, zz, 0.81, 0.8, 0.72, rng.choice(["leaf", "pine", "grass"]), 8)
            for t in range(97 if i < 3 else 9):
                a = rand(0, 2 * pi)
                l = rand(-1.56, 1.56)
                radius = rand(0.81, 1.1)
                leaf(
                    xx + radius * cos(a) * cos(l),
                    yy + radius * sin(a) * cos(l),
                    zz + radius * sin(l) * 0.9,
                    rand(0.087, 0.20),
                )
        if i == 0:
            for k in range(6):
                oval(
                    p[0] + rand(-0.55, 0.55),
                    p[1] + rand(-0.52, 0.56),
                    p[2] - 0.855,
                    0.066,
                    0.065,
                    0.066,
                    "red",
                    8,
                )

# A separate mesh in hinge space, instanced by the game.
part = "Details"
# Ceramic clock on the end wall of the kitchen.
for x, r, m in [(7.47, 0.235, "walnut"), (7.438, 0.208, "cream")]:
    stem((x, 1.046, 1.811), (x - 0.035, 1.046, 1.811), r, m, n=48)
for j in range(12):
    a = j * pi / 6
    oval(7.396, 1.046 + 0.178 * sin(a), 1.811 + 0.178 * cos(a), 0.006, 0.01, 0.01, "walnut")
for a, r in [(0.75, 0.151), (-1.64, 0.099)]:
    stem((7.39, 1.046, 1.811), (7.39, 1.046 + r * sin(a), 1.811 + r * cos(a)), 0.008, "ink")
plant(7.16, 0.371, 0, 0.20)
# Striped runner, plates and fruit.
for j in range(3):
    box(5.203 + j * 0.026, 0.46, 0.763, 0.019, 0.626, 0.005, "red")
for j in range(3):
    pot(6.401, 1.833, 0.939 + j * 0.023, 0.106, 0.017, "cream", 0.124)
for j in range(5):
    oval(
        6.4 + 0.066 * sin(j * 1.57),
        1.83 + 0.066 * cos(j * 1.57),
        1.039 + (j == 4) * 0.065,
        0.046,
        0.045,
        0.047,
        "red" if j % 2 else "amber",
    )
# Child's handmade stars over the bed and a row of framed prints.
for i in range(15):
    x, z = rand(0.73, 2.81), rand(1.28, 2.166)
    r = rand(0.027, 0.077)
    for j in range(5):

        def star(k, x=x, z=z, r=r):
            a = k * pi / 5
            return (
                x + sin(a) * r * (0.45 if k % 2 else 1),
                7.117,
                z + cos(a) * r * (0.45 if k % 2 else 1),
            )

        mesh([(x, 7.117, z), star(j * 2), star(j * 2 + 1), star(j * 2 + 2)], [(0, 1, 2, 3)], "amber")
for x in (1.29, 1.68, 2.07):
    box(x, 7.081, 1.261, 0.306, 0.058, 0.391, "oak", 0.008)
    box(x, 7.045, 1.261, 0.281, 0.018, 0.368, "paper")
    box(x, 7.026, 1.268, 0.236, 0.024, 0.297, "sea")
    oval(x, 7.008, 1.281, 0.073, 0.009, 0.071, "amber" if x < 1.5 else "cream", 24)
    oval(x - 0.038, 6.999, 1.242, 0.063, 0.008, 0.062, "sea" if x < 1.9 else "peach", 20)
for s in (-1, 1):
    oval(1.636 + s * 0.135, 6.38, 0.839, 0.055, 0.06, 0.088, "oak")
for i in range(8):
    z = 1.67 - 0.04 * cos(i * 1.04)
    x = 0.48 + i * 0.32
    stem((x, 7.026, z), (x + 0.32, 7.026, 1.67 - 0.04 * cos((i + 1) * 1.04)), 0.005, "walnut")
    oval(x, 7.026, z - 0.03, 0.026, 0.026, 0.034, "lamp")
light("Fairylights", 1.58, 6.96, 1.63, 0.41, 1.48, "ffac49", False)
# Low radiator and fins under the desk.
for j in range(15):
    box(0.073, 5.09 + 0.056 * j, 0.376, 0.118, 0.043, 0.53, "cream", 0.012)
for z in (0.168, 0.563):
    stem((0.068, 5.014, z), (0.068, 5.976, z), 0.026, "cream")
for i in range(5):
    box(1.83 + i * 0.078, 5.49, 0.667, 0.029, 0.131, 0.006, "cream")
for y in [5.45, 6.02]:
    box(7.47, y, 1.53, 0.051, 0.455, 0.635, "oak", 0.008)
    box(7.44, y, 1.53, 0.021, 0.415, 0.585, "paper")
    box(7.419, y, 1.53, 0.023, 0.35, 0.50, "sage" if y < 6 else "rose")
    for i in range(5):
        oval(7.391, y + 0.077 * cos(i * 1.23), 1.53 + 0.101 * sin(i * 1.23), 0.014, 0.068, 0.085, "linen")
# Entry bench props and a folded throw.
for i in range(2):
    oval(1.69 + i * 0.194, 0.216, 0.108, 0.081, 0.165, 0.112, "walnut")
    oval(1.69 + i * 0.194, 0.169, 0.206, 0.062, 0.074, 0.013, "ink")
box(0.69, 3.292, 0.692, 0.49, 0.254, 0.069, "blue", 0.026)
box(0.932, 3.292, 0.452, 0.052, 0.254, 0.495, "blue", 0.021)
for j in range(9):
    stem((0.936, 3.181 + j * 0.026, 0.223), (0.937, 3.181 + j * 0.026, 0.168), 0.006, "cream")
light("Foyer", 1.43, 1.42, 2.21, 0.64, 2.84, "ffca85")
pot(1.43, 1.42, 2.55, 0.138, 0.049, "iron")
pot(1.43, 1.42, 2.537, 0.126, 0.014, "lamp")

part = "Door"
box(0.48, 0, 1.045, 0.96, 0.069, 2.09, "ink", 0.009)
for z, h in [(0.479, 0.641), (1.479, 1.038)]:
    box(0.48, 0, z, 0.765, 0.079, h, "iron", 0.009)
    box(0.48, 0, z, 0.72, 0.088, h - 0.052, "ink", 0.008)
for s in (-1, 1):
    box(0.84, s * 0.055, 0.983, 0.068, 0.042, 0.22, "iron", 0.006)
    box(0.785, s * 0.109, 1.04, 0.164, 0.045, 0.034, "gold", 0.008)
    box(0.84, s * 0.082, 1.04, 0.034, 0.07, 0.034, "gold", 0.005)


def assemble():
    for (name, bevel), (vertices, polys, slots, indices) in groups.items():
        collection = scene.collection.children.get(name)
        if not collection:
            collection = bpy.data.collections.new(name)
            scene.collection.children.link(collection)
        geo = bpy.data.meshes.new(name)
        geo.from_pydata(vertices, [], polys)
        geo.update()
        for key in slots:
            geo.materials.append(mats[key][0])
        geo.polygons.foreach_set("material_index", indices)
        if not bevel and name in smooth:
            shade = np.zeros(len(polys), dtype=bool)
            for start, count in smooth[name]:
                shade[start : start + count] = True
            geo.polygons.foreach_set("use_smooth", shade)
        uv = geo.uv_layers.new()
        coords = []
        for face in geo.polygons:
            axis = max(range(3), key=lambda k: abs(face.normal[k]))
            tex = mats[slots[face.material_index]][1]
            size = {"floor": 1.55, "check": 0.76, "tile": 1.17, "grass": 3, "roof": 2.7}.get(tex, 1.3)
            for v in face.vertices:
                x, y, z = vertices[v]
                u, t = [(y, z), (x, z), (x, y)][axis]
                if tex == "cedar":
                    u, t = t, u
                coords.extend((u / size, t / size))
        uv.data.foreach_set("uv", np.asarray(coords, dtype=np.float32))
        if geo.validate():
            print("Repaired geometry", name)
        ob = bpy.data.objects.new(name, geo)
        collection.objects.link(ob)
        if bevel:
            mod = ob.modifiers.new("Eased edges", "BEVEL")
            mod.width = bevel
            mod.segments = 3 if bevel > 0.02 else 2
            mod.harden_normals = True
    for name, x, y, z, p, r, color, shadow in lights:
        bulb = bpy.data.lights.new(name, "POINT")
        bulb.color = [v / 255 for v in bytes.fromhex(color)]
        bulb.energy = p * 63
        bulb.shadow_soft_size = 0.14
        ob = bpy.data.objects.new(name, bulb)
        ob.location = (-x, -y, z)
        scene.collection.objects.link(ob)
    cam = bpy.data.cameras.new("Yard")
    cam.lens = 28
    ob = bpy.data.objects.new("Yard View", cam)
    scene.collection.objects.link(ob)
    ob.location = (5.2, 7.23, 1.52)
    ob.rotation_euler = (Vector((-2.53, -1.84, 1.91)) - ob.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = ob
    bpy.context.view_layer.update()


assemble()
print(scene.name, len(scene.objects), len(colliders))


def export():
    import json

    for door in [False, True]:
        for ob in scene.objects:
            ob.select_set(ob.type == "MESH" and ob.name.startswith("Door") == door)
        path = out / ("FrontDoor.glb" if door else "FamilyHouse.glb")
        result = bpy.ops.export_scene.gltf(
            filepath=str(path),
            use_selection=True,
            export_apply=True,
            export_cameras=False,
            export_lights=False,
        )
        print(path, result)
    for ob in scene.objects:
        ob.select_set(False)
        if ob.name.startswith("Door"):
            ob.location = (-0.205, -0.885, 0)
            ob.rotation_euler.z = -pi / 4
    bpy.context.view_layer.update()
    (root / "_scratch").mkdir(exist_ok=True)
    bpy.data.libraries.write(str(root / "_scratch/home-source.blend"), {scene}, compress=True)

    (root / "_scratch/home.json").write_text(json.dumps([colliders, lights]))


export()
