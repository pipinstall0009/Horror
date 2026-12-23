"""Build the editable Horror town study from the repository's house model."""
from math import atan2, cos, pi, sin
from pathlib import Path
from random import Random

import bmesh
import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
OUTPUT = ROOT / "_scratch/town-source.blend"
FACES = (
    (0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
    (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7),
)


class Town:
    def __init__(self, scene):
        self.scene = scene
        self.random = Random(4182)
        self.materials = {}
        self.geometry = {}
        self.streets = self.collection("01 Streets and paths")
        self.homes = self.collection("03 Residential blocks")
        self.landmarks = self.collection("04 Landmark plots")
        self.green = self.collection("05 Trees and edges")
        self.presentation = self.collection("06 Cameras and light")
        self.markers = self.collection("07 Route markers")
        self.palette()

    def collection(self, name, parent=None):
        child = bpy.data.collections.new(name)
        (parent if parent is not None else self.scene.collection).children.link(child)
        return child

    def material(self, name, color, emission=0.0, roughness=0.82):
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*color, 1)
        material.use_nodes = True
        shader = next(n for n in material.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        shader.inputs["Base Color"].default_value = (*color, 1)
        shader.inputs["Roughness"].default_value = roughness
        if emission > 0:
            shader.inputs["Emission Color"].default_value = (*color, 1)
            shader.inputs["Emission Strength"].default_value = emission
        self.materials[name] = material

    def palette(self):
        colors = {
            "Lawn": (.046, .100, .084), "Verge": (.067, .129, .099),
            "Field": (.073, .157, .090), "Garden": (.106, .119, .063),
            "Asphalt": (.080, .102, .130), "Side asphalt": (.099, .115, .129),
            "Parking": (.108, .125, .139), "Gravel": (.235, .185, .128),
            "Walkway": (.245, .249, .229), "Kerb": (.327, .340, .318),
            "Line": (.535, .535, .448), "Playing court": (.266, .199, .131),
            "Fence": (.167, .111, .076), "Bark": (.092, .066, .054),
            "Canopy dark": (.042, .094, .076), "Canopy blue": (.066, .149, .136),
            "Canopy light": (.086, .172, .127), "Brick": (.268, .125, .106),
            "White": (.530, .512, .435), "Cream": (.474, .411, .303),
            "Sage": (.236, .305, .253), "Slate": (.191, .247, .291),
            "Red": (.365, .158, .140), "Roof blue": (.054, .082, .125),
            "Roof green": (.072, .113, .104), "Roof red": (.191, .099, .085),
            "Roof dark": (.069, .079, .089), "Plinth": (.209, .202, .181),
            "Trim": (.405, .414, .381), "Metal": (.116, .142, .153),
            "Glass": (.064, .114, .158), "Earth": (.134, .093, .063),
            "Concrete": (.287, .286, .258), "Bus glass": (.158, .248, .285),
            "Yellow": (.653, .356, .052), "Mark red": (.481, .041, .031),
        }
        for name, color in colors.items():
            self.material(name, color)
        self.material("Window warm", (1.0, .61, .27), 1.55)
        self.material("Window soft", (.86, .76, .53), .78)
        self.material("Street lamps", (1.0, .71, .38), 4.0)

    def mesh(self, name, points, faces, material, collection, pos=(0, 0, 0)):
        data = bpy.data.meshes.new(name)
        data.from_pydata(points, [], faces)
        data.update()
        data.materials.append(self.materials[material])
        obj = bpy.data.objects.new(name, data)
        collection.objects.link(obj)
        obj.location = pos
        return obj

    def box(self, name, x, y, base, width, length, height, material, group, angle=0):
        if material not in self.geometry:
            data = bpy.data.meshes.new(f"Box · {material}")
            data.from_pydata(
                [(-.5, -.5, 0), (.5, -.5, 0), (.5, .5, 0), (-.5, .5, 0),
                 (-.5, -.5, 1), (.5, -.5, 1), (.5, .5, 1), (-.5, .5, 1)], [], FACES,
            )
            data.materials.append(self.materials[material])
            self.geometry[material] = data
        obj = bpy.data.objects.new(name, self.geometry[material])
        group.objects.link(obj)
        obj.location = (x, y, base)
        obj.scale = (width, length, height)
        obj.rotation_euler.z = angle
        return obj

    def segment(self, name, a, b, width, base, height, material, group):
        dx, dy = b[0] - a[0], b[1] - a[1]
        return self.box(name, (a[0] + b[0]) / 2, (a[1] + b[1]) / 2, base,
                        (dx * dx + dy * dy) ** .5, width, height, material, group, atan2(dy, dx))

    def strip(self, name, centerline, width, z, material):
        edges = []
        for index, point in enumerate(centerline):
            before = Vector(centerline[max(0, index - 1)])
            after = Vector(centerline[min(len(centerline) - 1, index + 1)])
            direction = (after - before).normalized()
            left = Vector((-direction.y, direction.x)) * width / 2
            edges.extend(((point[0] + left.x, point[1] + left.y, z),
                          (point[0] - left.x, point[1] - left.y, z)))
        faces = [(i, i + 1, i + 3, i + 2) for i in range(0, len(edges) - 2, 2)]
        return self.mesh(name, edges, faces, material, self.streets)

    def roads(self):
        self.box("Town terrain", 0, 12, -.75, 870, 830, .75, "Lawn", self.streets)
        line = [(0, -126), (0, -69), (0, -23), (0, 36), (0, 80), (-2, 101),
                (-10, 119), (-28, 133), (-58, 139)]
        self.strip("Main Street · asphalt", line, 11.2, .055, "Asphalt")
        for side in (-1, 1):
            shifted = lambda offset: [(x + side * offset, y) for x, y in line]
            # Keep elevated kerbs and sidewalks out of the vehicle crossings.
            for start, end in ((-126, -79.4), (-72.6, -26.4), (-19.6, 19.6),
                               (26.4, 62.6), (69.4, 80)):
                for name, offset, width, z, material in (
                    ("Edge line", 4.85, .13, .059, "Line"),
                    ("Paved sidewalk", 7.1, 2.2, .093, "Walkway"),
                    ("Street kerb", 5.85, .22, .119, "Kerb"),
                ):
                    self.strip(name, [(side * offset, start), (side * offset, end)], width, z, material)
            self.strip("Northern sidewalk", shifted(7.1)[4:], 2.2, .093, "Walkway")
        for index, (a, b) in enumerate(zip(line, line[1:])):
            direction = Vector((b[0] - a[0], b[1] - a[1]))
            for distance in range(3, int(direction.length) - 1, 7):
                p = Vector(a) + direction.normalized() * distance
                q = p + direction.normalized() * 3.05
                if any(abs(p.y - junction) < 4 for junction in (-76, -23, 23, 66)):
                    continue
                self.segment(f"Centre dash {index}", p, q, .135, .058, .005, "Line", self.streets)

        for y, extents in ((-76, (-112, 48)), (-23, (-107, 102)), (23, (-103, 105)), (66, (-106, 102))):
            west, east = extents
            for a, b in ((west, -5), (5, east)):
                group = self.streets
                material = "Gravel" if y == -76 and b < 0 else "Side asphalt"
                self.segment(f"Cross street {y}", (a, y), (b, y), 6.5, .01, .05, material, group)
                self.segment(f"Side path {y}", (a, y + 4.3), (b, y + 4.3), 1.25, .015, .07, "Walkway", group)
                for x in (-7.1, 7.1):
                    if not a < x < b:
                        continue
                    for offset in (-1.4, -.5, .4, 1.3):
                        self.box("Cross-street stripes", x + offset, y, .061, .46, 4.3, .01, "Line", group)
            for index in range(9):
                self.box("Main crossing", -4.1 + index * 1.025, y - 5.05, .061, .55, 2.25, .01, "Line", group)
        for x, start, end in ((-92, -75, 98), (-60, -23, 74), (47, -76, -26), (52, -19, 22), (104, -22, 92)):
            self.segment(f"Local lane {x}", (x, start), (x, end), 4.3, .007, .046, "Gravel", self.streets)
        self.strip("Northern bypass", [(-139, 120), (-88, 115), (-43, 109), (24, 108),
                                     (77, 107), (132, 120), (170, 128)], 7, .038, "Side asphalt")
        for y in (102, 113):
            self.segment("Service lane", (23, y), (102, y - 3), 4.1, .006, .031, "Gravel", self.streets)

    def roof(self, x, y, z, width, length, rise, mode, material, group):
        a, b = width / 2 + .32, length / 2 + .32
        if mode == "hip":
            hip = max(.5, b - a * .65)
            points = [(-a, -b, 0), (a, -b, 0), (a, b, 0), (-a, b, 0),
                      (0, -hip, rise), (0, hip, rise)]
            faces = [(0, 1, 4), (1, 2, 5, 4), (2, 3, 5), (3, 0, 4, 5)]
        else:
            points = [(-a, -b, 0), (a, -b, 0), (a, b, 0), (-a, b, 0),
                      (0, -b, rise), (0, b, rise)]
            faces = [(0, 1, 4), (1, 2, 5, 4), (2, 3, 5), (3, 0, 4, 5)]
        return self.mesh(f"{mode.title()} roof", points, faces, material, group, (x, y, z))

    def facade(self, x, y, width, length, floor_count, group, glow):
        for floor in range(floor_count):
            z = .98 + floor * 2.58
            count = max(2, round(width / 2.3))
            for i in range(count):
                px = x - width / 2 + (i + .5) * width / count
                if floor == 0 and i == count // 2:
                    continue
                for side in (-1, 1):
                    py = y + side * (length / 2 + .038)
                    self.box("Window frame", px, py, z, 1.11, .11, 1.19, "Trim", group)
                    lit = self.random.random() < glow
                    self.box("Window", px, py + side * .064, z + .10, .87, .028, .97,
                             "Window soft" if lit else "Glass", group)
                    if lit:
                        self.box("Window divider", px, py + side * .082, z + .08, .048, .024, 1.0, "Trim", group)
            for side in (-1, 1):
                px = x + side * (width / 2 + .05)
                for py in (y - length * .27, y + length * .27):
                    self.box("Side window", px, py, z + .1, .11, 1.0, .98,
                             "Window warm" if self.random.random() < glow * .68 else "Glass", group)
        self.box("Door", x + .36, y - length / 2 - .069, .14, 1.05, .19, 2.0, "Metal", group)
        self.box("Door step", x + .36, y - length / 2 - .71, .045, 1.82, 1.35, .15, "Concrete", group)

    def house(self, label, x, y, width, length, floors, mode, color, group):
        height = 2.7 * floors + .12
        roof_color = self.random.choice(("Roof blue", "Roof green", "Roof red", "Roof dark"))
        self.box(label, x, y, .12, width, length, height, color, group)
        self.box("Foundation skirt", x, y, .055, width + .18, length + .18, .32, "Plinth", group)
        self.roof(x, y, height + .12, width, length, 1.55 + width * .07, mode, roof_color, group)
        if floors == 1 and width > 8.0 and self.random.random() < .44:
            ext_x = x + width * .41
            self.box("House wing", ext_x, y + length * .26, .14, width * .52, length * .61, 2.27, color, group)
            self.roof(ext_x, y + length * .26, 2.41, width * .52, length * .61, 1.34, "gable", roof_color, group)
        self.facade(x, y, width, length, floors, group, .39)

    def fence(self, x, y, width, length, group, opening=3.0):
        a, b = width / 2, length / 2
        for p, q in (((x - a, y - b), (x - a, y + b)), ((x + a, y - b), (x + a, y + b)),
                     ((x - a, y + b), (x + a, y + b)),
                     ((x - a, y - b), (x - opening / 2, y - b)),
                     ((x + opening / 2, y - b), (x + a, y - b))):
            self.segment("Lot fence", p, q, .10, .05, 1.12, "Fence", group)
            delta = Vector(q) - Vector(p)
            for i in range(0, int(delta.length), 3):
                point = Vector(p) + delta.normalized() * i
                self.box("Fence post", *point, .04, .19, .19, 1.27, "Fence", group)

    def neighborhoods(self):
        lot_centers = [
            (-20, -45), (-48, -39), (-72, -48), (-104, -49), (-21, -9), (-40, -9),
            (-71, -11), (-105, -8), (-21, 10), (-75, 10), (-107, 9),
            (-22, 41), (-43, 43), (-72, 41), (-105, 41), (-22, 54), (-78, 54),
            (-28, 83), (-52, 85), (-76, 84), (-105, 85), (-15, 103),
            (17, 41), (18, 54), (18, 83), (41, 88), (65, 91), (84, 91),
            (73, -61), (98, -64), (95, -42), (91, 8), (70, 8),
        ]
        for index, (x, y) in enumerate(lot_centers, 1):
            group = self.collection(f"Lot {index:02}", self.homes)
            width = self.random.uniform(7.5, 10.8)
            length = self.random.uniform(6.1, 8.8)
            floors = 2 if index % 5 in (1, 4) else 1
            style = self.random.choice(("gable", "hip", "gable"))
            self.box("Lot ground", x, y, .008, 17.8, 14.1, .027, "Verge", group)
            self.house("House massing", x - 1.1, y + .75, width, length, floors, style,
                       self.random.choice(("White", "Cream", "Sage", "Slate", "Red")), group)
            if index % 3 != 0:
                self.fence(x, y, 17.8, 14.1, group)
            self.box("Front path", x - .7, y - 5.2, .04, 1.05, 3.6, .033, "Walkway", group)
            if index % 4 == 0:
                for bed in range(4):
                    self.box("Kitchen garden bed", x + 5.1, y - 4.3 + bed * .92, .06, 3.1, .55, .16, "Garden", group)
            if index % 4 == 2:
                self.box("Small garage", x + 5.8, y - 4.25, .08, 3.6, 3.25, 2.12, "Slate", group)
                self.roof(x + 5.8, y - 4.25, 2.20, 3.6, 3.25, .69, "gable", "Roof blue", group)
            self.tree(x + 6.16, y + 4.77, self.random.uniform(2.7, 4.2), group)
            if index % 3 == 0:
                self.vehicle(x + 5.0, y - 5.4, group, ("Slate", "Red", "Cream")[index % 3], .4)

    def flat(self, name, x, y, width, length, floors, color, group):
        h = floors * 2.9 + .2
        self.box(name, x, y, .065, width, length, h, color, group)
        self.box("Roof slab", x, y, h + .065, width + .24, length + .24, .21, "Roof dark", group)
        for sign in (-1, 1):
            self.box("Parapet", x, y + sign * (length / 2), h + .26, width + .23, .22, .36, "Trim", group)
            self.box("Parapet", x + sign * (width / 2), y, h + .26, .22, length, .36, "Trim", group)
        self.facade(x, y, width, length, floors, group, .58)
        return h + .27

    def point(self, name, position, energy, color, radius, group=None):
        data = bpy.data.lights.new(name, "POINT")
        data.energy = energy
        data.color = color
        data.shadow_soft_size = radius
        light = bpy.data.objects.new(name, data)
        (group if group is not None else self.presentation).objects.link(light)
        light.location = position
        return light

    def cylinder(self, name, loc, radius, top_radius, height, material, group, count=12):
        points = [(r * cos(2 * pi * i / count), r * sin(2 * pi * i / count), z)
                  for z, r in ((0, radius), (height, top_radius)) for i in range(count)]
        faces = [tuple(reversed(range(count))), tuple(range(count, 2 * count))]
        faces += [(i, (i + 1) % count, (i + 1) % count + count, i + count) for i in range(count)]
        return self.mesh(name, points, faces, material, group, loc)

    def tree(self, x, y, height, group):
        self.box("Trunk", x, y, .0, height * .095, height * .095, height * .61, "Bark", group,
                 self.random.random())
        for index, (ox, oy, oz, scale) in enumerate(((0, 0, .72, .58), (.20, -.09, .61, .40),
                                                    (-.21, .10, .61, .43))):
            material = ("Canopy dark", "Canopy blue", "Canopy light")[index]
            if ("tree", material) not in self.geometry:
                mesh = bpy.data.meshes.new(f"Crown · {material}")
                bm = bmesh.new()
                bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1)
                bm.to_mesh(mesh)
                bm.free()
                mesh.materials.append(self.materials[material])
                self.geometry[("tree", material)] = mesh
            obj = bpy.data.objects.new("Crown", self.geometry[("tree", material)])
            group.objects.link(obj)
            obj.location = (x + height * ox, y + height * oy, height * oz)
            obj.scale = (height * scale * .79, height * scale * .69, height * scale * .73)
            obj.rotation_euler.z = self.random.random() * pi

    def marker(self, name, x, y, z=.12):
        obj = bpy.data.objects.new(name, None)
        self.markers.objects.link(obj)
        obj.empty_display_type = "ARROWS"
        obj.empty_display_size = 1.4
        obj.location = (x, y, z)
        return obj

    def vehicle(self, x, y, group, material, yaw=0):
        self.box("Vehicle silhouette", x, y, .2, 1.66, 3.8, .58, material, group, yaw)
        self.box("Vehicle cabin", x, y, .75, 1.37, 1.96, .59, "Glass", group, yaw)

    def hero_home(self):
        group = self.collection("02 Family home · existing model")
        root = bpy.data.objects.new("Family home · placement", None)
        root.empty_display_size = 1.5
        group.objects.link(root)
        root.location = (-37, -58, .326)
        root.rotation_euler.z = -pi * .5
        path = ROOT / "art/home/FamilyHouse.blend"
        with bpy.data.libraries.load(str(path), link=False) as (source, target):
            target.objects = [name for name in source.objects if not name.startswith(("Orchard", "Yard View"))]
        for obj in target.objects:
            if obj is None or obj.type != "MESH":
                continue
            group.objects.link(obj)
            obj.parent = root
            # The original yard includes a ground plane larger than the whole plot.
            if any(poly.area > 500 for poly in obj.data.polygons):
                obj.data = obj.data.copy()
                bm = bmesh.new()
                bm.from_mesh(obj.data)
                bmesh.ops.delete(bm, geom=[face for face in bm.faces if face.calc_area() > 500], context="FACES")
                bm.to_mesh(obj.data)
                bm.free()
        self.point("Porch glow", (-36.0, -57.2, 2.45), 190, (1, .59, .30), .42, group)
        self.point("Kitchen window glow", (-34.2, -53.4, 2.10), 150, (1, .66, .41), 1.05, group)
        for x, y in ((-41, -65), (-29, -53), (-43, -51)):
            self.tree(x, y, 3.8, group)
        self.box("Home plot", -38.8, -56.2, .005, 19, 19, .017, "Verge", group)
        self.segment("Gate path to street", (-29.1, -65.0), (-29.1, -74.7), 1.42, .023, .034, "Walkway", group)
        self.marker("01 Family home · gate", -29.1, -65)
        self.marker("02 Route to the main street", -8, -72)

    def landmarks_set(self):
        def plot(name, x, y):
            group = self.collection(name, self.landmarks)
            self.marker(name, x, y)
            return group

        group = plot("03 Bus stop", 8.5, -66)
        self.box("Bus bay", 7.3, -65.5, .059, 3.2, 11.8, .012, "Parking", group)
        self.box("Shelter base", 10.0, -66, .051, 2.25, 4.2, .12, "Concrete", group)
        self.box("Shelter back", 10.80, -66, .14, .07, 3.5, 2.27, "Bus glass", group)
        self.box("Shelter roof", 10.04, -66, 2.45, 1.96, 3.96, .13, "Roof blue", group)
        for dy in (-1.74, 1.74):
            self.box("Shelter post", 9.30, -66 + dy, .15, .095, .095, 2.38, "Metal", group)
        self.box("Bus sign", 8.95, -68.44, 1.63, .12, .48, .52, "Slate", group)
        self.box("Sign pole", 8.95, -68.44, .06, .08, .08, 1.72, "Metal", group)

        group = plot("04 Corner shop", 19, -52)
        self.box("Shop paved forecourt", 19.6, -53.7, .028, 19.1, 14.9, .05, "Parking", group)
        self.flat("Shop volume", 20.4, -50.5, 10.6, 7.7, 1, "Cream", group)
        self.box("Shop canopy", 20.4, -54.62, 2.44, 9.2, 1.26, .22, "Roof red", group)
        self.box("Lit shop sign", 20.4, -55.20, 2.87, 4.20, .11, .49, "Window warm", group)
        self.vehicle(14.5, -53.5, group, "Slate")
        self.point("Shop sign spill", (20.3, -55.6, 3), 65, (1, .71, .38), 1.15)

        group = plot("05 Clinic", 23, -35)
        self.box("Ambulance forecourt", 21, -36.4, .028, 24, 16.4, .048, "Parking", group)
        self.flat("Clinic main volume", 20.0, -32.25, 11, 7.0, 2, "White", group)
        self.flat("Clinic ambulance wing", 29.3, -33.25, 7.5, 7.4, 1, "White", group)
        self.box("Medical cross vertical", 20.1, -35.82, 4.16, .48, .10, 1.45, "Mark red", group)
        self.box("Medical cross horizontal", 20.1, -35.87, 4.65, 1.48, .11, .46, "Mark red", group)
        self.vehicle(22.7, -38.2, group, "White")

        group = plot("06 School", 26.1, 2)
        self.box("School plot", 25.7, -.55, .008, 29.8, 37.1, .042, "Verge", group)
        self.flat("School main block", 29.4, 4.2, 15.7, 13.2, 3, "Brick", group)
        self.flat("School low wing", 40.6, 8.1, 6.7, 7.25, 2, "Brick", group)
        self.box("School entrance forecourt", 27.2, -6.3, .057, 14.6, 6.6, .058, "Walkway", group)
        self.box("Entrance canopy", 27.0, -3.00, 2.7, 5.5, 2.8, .22, "Roof blue", group)
        self.box("School court", 17.8, .55, .056, 7.1, 17.3, .053, "Playing court", group)
        for x in (14.78, 20.82):
            self.segment("Court boundary", (x, -7.36), (x, 8.02), .09, .111, .009, "Line", group)
        for y in (-7.36, .35, 8.02):
            self.segment("Court line", (14.78, y), (20.82, y), .09, .111, .009, "Line", group)
        self.box("Playground surface", 20.1, -14.2, .051, 11.6, 7.0, .045, "Playing court", group)
        for x in (17.7, 22.9):
            self.box("Play tower", x, -13.9, .11, .86, 1.35, 1.38, "Red", group)
            self.roof(x, -13.9, 1.49, .98, 1.44, .66, "gable", "Yellow", group)
        self.marker("06a School entrance", 27, -6)
        self.point("School entrance", (26.9, -4.05, 2.55), 115, (1, .75, .46), .78)

        group = plot("07 Chapel", 62, -43)
        self.house("Nave", 61.7, -40.3, 8, 12.1, 1, "gable", "White", group)
        self.box("Bell tower", 62.15, -47.0, .1, 3.55, 3.65, 7.95, "White", group)
        self.roof(62.15, -47, 8.05, 3.55, 3.65, 2.1, "hip", "Roof dark", group)
        self.box("Steeple finial", 62.15, -47, 10.03, .13, .13, .83, "Metal", group)
        self.box("Bell opening", 62.15, -48.84, 6.58, .78, .13, .97, "Roof dark", group)
        self.segment("Chapel path", (62.1, -48.8), (62.1, -54.2), 1.8, .06, .055, "Walkway", group)

        group = plot("08 Roadside motel", 68, -12)
        self.box("Motel parking", 67, -12.98, .046, 24.5, 11.7, .055, "Parking", group)
        self.flat("Motel rooms", 69, -8.75, 20.4, 6.55, 2, "Cream", group)
        self.box("Upper gallery", 69, -12.46, 2.95, 19.0, 1.1, .24, "Metal", group)
        self.box("Motel sign", 63.5, -15.55, 4.12, 2.90, .22, .72, "Window warm", group)
        self.box("Sign support", 63.5, -15.55, .03, .15, .15, 4.23, "Metal", group)
        for x, color in ((60, "Red"), (66.1, "Slate"), (73, "White")):
            self.vehicle(x, -15.9, group, color, .08)

        group = plot("09 Construction site", 32, -86)
        self.box("Exposed earth", 31.5, -85.0, .012, 23, 17, .045, "Earth", group)
        self.fence(31.5, -85.0, 23, 17, group, 4.8)
        self.box("Building foundation", 31.0, -82.5, .058, 12.7, 9.3, .27, "Concrete", group)
        for x in (25, 30.5, 37.0):
            for y in (-86.4, -79.2):
                self.box("Formwork upright", x, y, .32, .26, .26, 2.35, "Fence", group)
        for x in (26, 34.0):
            self.box("Stack of timber", x, -90.3, .055, 4.5, 1.5, .47, "Gravel", group)
        self.box("Excavator tracks", 41, -84.7, .11, 2.68, 3.78, .63, "Metal", group)
        self.box("Excavator body", 41, -84.7, .74, 2.5, 2.34, 1.13, "Yellow", group)
        self.box("Excavator cab", 41.6, -85.0, 1.78, 1.0, 1.41, 1.34, "Glass", group)
        self.box("Excavator boom", 39.32, -83.78, 1.67, 3.6, .34, .38, "Yellow", group, -.37)

        group = plot("10 Factory and chimney", 42, 51)
        self.box("Industrial yard", 46, 50.2, .015, 27, 22, .054, "Gravel", group)
        self.flat("Brick workshop", 46, 51, 19, 11.4, 2, "Brick", group)
        self.flat("Boiler house", 39.6, 57.5, 6.6, 7.8, 1, "Red", group)
        self.cylinder("Chimney", (39.7, 60.0, .06), .96, .59, 19.4, "Brick", group, 16)
        self.cylinder("Chimney lip", (39.7, 60.0, 19.38), .65, .65, .39, "Metal", group)

        group = plot("11 Sports field", 78, 49)
        self.box("Field base", 78, 46, .024, 29, 20, .062, "Field", group)
        for bound in (-1, 1):
            self.segment("Field touch line", (65, 46 + bound * 8), (91, 46 + bound * 8), .105, .087, .01, "Line", group)
            for y in (44.5, 47.5):
                self.box("Goalpost", 78 + bound * 13, y, .09, .14, .14, 1.38, "White", group)
            self.box("Goal crossbar", 78 + bound * 13, 46, 1.45, .14, 3.12, .11, "White", group)
        for x in (65, 78, 91):
            self.segment("Field boundary", (x, 38), (x, 54), .105, .09, .01, "Line", group)
        points = [(78 + 2.25 * cos(i * pi / 12), 46 + 2.25 * sin(i * pi / 12)) for i in range(24)]
        for a, b in zip(points, points[1:] + points[:1]):
            self.segment("Centre circle", a, b, .105, .092, .012, "Line", group)

        group = plot("12 Water tower", 61, 76)
        for dx in (-1.93, 1.93):
            for dy in (-1.93, 1.93):
                self.box("Tower leg", 61 + dx, 76 + dy, .07, .19, .19, 13.6, "Metal", group)
        for z in (2.4, 6.8, 10.8, 13.2):
            for side in (-1, 1):
                self.box("Tower perimeter brace", 61, 76 + 1.93 * side, z, 4.15, .16, .20, "Metal", group)
                self.box("Tower perimeter brace", 61 + 1.93 * side, 76, z, .16, 4.15, .20, "Metal", group)
        for side in (-1, 1):
            for bottom, top in ((2.4, 6.8), (6.8, 10.8), (10.8, 13.2)):
                for opposite in (-1, 1):
                    start = Vector((61 - opposite * 1.93, 76 + side * 1.93, bottom))
                    end = Vector((61 + opposite * 1.93, 76 + side * 1.93, top))
                    brace = self.box("Tower diagonal brace", *start, .13, .13, (end - start).length, "Metal", group)
                    brace.rotation_euler = (end - start).to_track_quat("Z", "Y").to_euler()
        self.cylinder("Water tank bottom", (61, 76, 13.1), 1.95, 2.43, 1.25, "Slate", group, 20)
        self.cylinder("Water tank", (61, 76, 14.35), 2.43, 2.43, 3.52, "Slate", group, 20)
        self.cylinder("Water tank roof", (61, 76, 17.87), 2.56, .42, .86, "Roof blue", group, 20)

        group = plot("13 Substation", 92, 74)
        self.box("Switchyard gravel", 91.5, 73.5, .025, 15.5, 15, .058, "Gravel", group)
        self.fence(91.5, 73.5, 15.5, 15, group)
        for x in (87.1, 92, 96.9):
            self.box("Transformer housing", x, 72.9, .15, 2.8, 2.4, 1.5, "Metal", group)
            for y in (70.5, 76.25):
                self.box("Switchgear stand", x, y, .08, .21, .21, 3.75, "Metal", group)
                self.box("Switchgear crossarm", x, y, 3.70, 2.40, .16, .18, "Metal", group)
        self.marker("14 Northern edge · bypass", 10, 113)

    def landscape(self):
        for x, y in [(-95, -24), (-79, -60), (-61, -64), (-51, -63), (-21, -60), (-59, -16), (-24, -27), (-12, -41), (-16, -59), (-50, -72),
                     (-58, -40), (-15, 17), (-14, 28), (-31, 71), (-67, 25), (-39, 12), (-34, 31), (-72, 1), (13, 15), (10, 71),
                     (41, -57), (43, -47), (45, -39), (55, -55), (51, -34),
                     (54, -5), (45, 15), (42, 30), (85, 28), (97, 36), (29, 78), (52, 63),
                     (47, -63), (61, -61), (71, -48), (70, -25), (36, -19), (32, 16), (35, 73)]:
            self.tree(x, y, self.random.uniform(4.1, 6.6), self.green)
        for _ in range(245):
            x = self.random.uniform(-139, 138)
            y = self.random.uniform(-93, 162)
            if not (x < -112 or x > 109 or (y > 123 and not (-60 < x < -22 and y < 145)) or (y < -83 and x < -49)):
                continue
            self.tree(x, y, self.random.uniform(4.1, 7.15), self.green)

        for index, y in enumerate(range(-108, 109, 15)):
            side = -1 if index % 2 == 0 else 1
            x = side * 5.8 - (2 if y > 91 else 0)
            self.cylinder("Street light pole", (x, y, .08), .102, .080, 5.18, "Metal", self.streets, 8)
            self.segment("Street light outreach", (x, y), (x - side * 1.31, y), .13, 5.07, .14, "Metal", self.streets)
            self.box("Lamp head", x - side * 1.33, y, 4.98, .48, .25, .11, "Street lamps", self.streets)
            self.point(f"Light pool {index:02}", (x - side * 1.33, y, 4.97), 455, (1, .63, .32), .57)
        for y in range(-93, 95, 21):
            self.cylinder("Wood utility pole", (-8.8, y, .08), .126, .088, 6.1, "Bark", self.streets, 8)
            self.box("Utility crossarm", -8.8, y, 5.72, 1.4, .12, .14, "Bark", self.streets)
            if y + 21 < 95:
                for offset in (-.56, .56):
                    self.segment("Overhead wire", (-8.8 + offset, y), (-8.8 + offset, y + 21),
                                 .035, 5.83, .034, "Metal", self.streets)

    def camera(self, name, position, target, lens=36, ortho=None):
        data = bpy.data.cameras.new(name)
        camera = bpy.data.objects.new(name, data)
        self.presentation.objects.link(camera)
        camera.location = position
        camera.rotation_euler = (Vector(target) - camera.location).to_track_quat("-Z", "Y").to_euler()
        data.lens = lens
        data.clip_end = 750
        if ortho is not None:
            data.type = "ORTHO"
            data.ortho_scale = ortho
        return camera

    def lighting(self):
        scene = self.scene
        world = bpy.data.worlds.new("Blue-hour ambient")
        world.use_nodes = True
        background = next(node for node in world.node_tree.nodes if node.type == "BACKGROUND")
        background.inputs["Color"].default_value = (.42, .51, .69, 1)
        background.inputs["Strength"].default_value = .38
        scene.world = world

        data = bpy.data.lights.new("Cool skylight", "SUN")
        data.energy = .82
        data.color = (.58, .72, 1.0)
        data.angle = .16
        light = bpy.data.objects.new("Cool skylight", data)
        self.presentation.objects.link(light)
        light.rotation_euler = (.59, -.48, -.20)

        scene.camera = self.camera("01 Aerial · main street", (-99, -157, 113), (1.0, -11, 1.1), 34)
        self.camera("02 Plan · north up", (0, 11, 245), (0, 11, 0), ortho=274)
        self.camera("03 Street · from home", (-21, -79, 7.9), (14, -37, 3.7), 31)
        scene.render.engine = "BLENDER_EEVEE"
        scene.render.resolution_x = 1536
        scene.render.resolution_y = 864
        scene.render.resolution_percentage = 100
        scene.view_settings.view_transform = "AgX"


def build():
    scene = bpy.data.scenes.new("Horror · Town Blockout")
    scene.unit_settings.system = "METRIC"
    town = Town(scene)
    town.roads()
    town.hero_home()
    town.neighborhoods()
    town.landmarks_set()
    town.landscape()
    town.lighting()
    for name, color in (("01 Streets and paths", "COLOR_04"), ("02 Family home", "COLOR_02"),
                        ("03 Residential blocks", "COLOR_05"), ("04 Landmark plots", "COLOR_01"),
                        ("05 Trees and edges", "COLOR_03"), ("07 Route markers", "COLOR_06")):
        collection = next(item for item in scene.collection.children if item.name.startswith(name))
        collection.color_tag = color
    scene["purpose"] = "Editable town layout. Landmark interiors are separate production tasks."
    scene["main_street_width_m"] = 11.2
    if bpy.context.window is not None:
        bpy.context.window.scene = scene
        for screen in bpy.data.screens:
            for area in screen.areas:
                if area.type == "VIEW_3D":
                    space = area.spaces.active
                    space.camera = scene.camera
                    space.region_3d.view_perspective = "CAMERA"
                    space.shading.color_type = "MATERIAL"
                    space.overlay.show_overlays = True
    OUTPUT.parent.mkdir(exist_ok=True)
    bpy.data.libraries.write(str(OUTPUT), {scene}, compress=True)
    print(f"Saved {OUTPUT}: {len(scene.objects)} objects across {len(scene.collection.children)} top-level collections")


if __name__ == "__main__":
    build()
