"""Build the family home's garden dressing in Blender and export it for Godot."""
from math import pi, tau
from pathlib import Path
from random import Random

import bpy
from mathutils import Matrix, Vector

ROOT = Path(__file__).resolve().parents[2]
ASSETS = ROOT / "_references/home-assets"
OUTPUT = ROOT / "src/game/level/home/GardenDressing.glb"
GROUND = -0.324


def surface_material(asset_id, name):
    folder = ASSETS / "ambientCG" / asset_id / "1K"
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    tree = material.node_tree
    shader = next(node for node in tree.nodes if node.type == "BSDF_PRINCIPLED")
    for suffix, input_name in (("Color", "Base Color"), ("Roughness", "Roughness"), ("NormalGL", "Normal")):
        image = tree.nodes.new("ShaderNodeTexImage")
        image.image = bpy.data.images.load(str(folder / f"{asset_id}_1K-JPG_{suffix}.jpg"), check_existing=True)
        if suffix != "Color":
            image.image.colorspace_settings.name = "Non-Color"
        if suffix == "NormalGL":
            normal = tree.nodes.new("ShaderNodeNormalMap")
            normal.inputs["Strength"].default_value = 0.6
            tree.links.new(image.outputs["Color"], normal.inputs["Color"])
            tree.links.new(normal.outputs["Normal"], shader.inputs[input_name])
        else:
            tree.links.new(image.outputs["Color"], shader.inputs[input_name])
    return material


def board(name, position, dimensions, material):
    bpy.ops.mesh.primitive_cube_add(size=1, location=position)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    obj.data.materials.append(material)
    bevel = obj.modifiers.new("Rounded board edges", "BEVEL")
    bevel.width = 0.009
    bevel.segments = 2
    bpy.ops.object.modifier_apply(modifier=bevel.name)
    return obj


def grass_models(name, variants):
    source = next((ASSETS / "PolyHaven" / name).glob("*.blend"))
    existing_images = set(bpy.data.images)
    with bpy.data.libraries.load(str(source)) as (available, loaded):
        loaded.objects = list(variants)
    for image in set(bpy.data.images) - existing_images:
        if image.source != "FILE" or image.packed_file:
            continue
        filepath = source.parent / "textures" / Path(image.filepath).name
        if not filepath.is_file():
            raise FileNotFoundError(filepath)
        image.filepath = str(filepath)
        image.reload()
    return loaded.objects


def add_paving(scene):
    vertices, faces = [], []
    rotation = Matrix.Rotation(-pi / 4, 3, "Z")
    for step in range(15):
        center = 0.85 + step * 0.455
        for side in (-1, 1):
            start = len(vertices)
            for dx, dy in ((-0.318, -0.305), (0.318, -0.305), (0.318, 0.305), (-0.318, 0.305)):
                offset = rotation @ Vector((dx, dy, 0))
                vertices.append((center - side * 0.241 + offset.x, center + side * 0.241 + offset.y, -0.299))
            faces.append(tuple(range(start, start + 4)))
    mesh = bpy.data.meshes.new("Paving surfaces")
    mesh.from_pydata(vertices, [], faces)
    uv = mesh.uv_layers.new(name="Paving UV")
    for loop in mesh.loops:
        x, y, _ = vertices[loop.vertex_index]
        uv.data[loop.index].uv = (x / 1.65, y / 1.65)
    mesh.update()
    mesh.materials.append(surface_material("PavingStones036", "Moss between paving stones"))
    scene.collection.objects.link(bpy.data.objects.new("Paving surfaces", mesh))


def join_meshes(objects, name):
    bpy.ops.object.select_all(action="DESELECT")
    for obj in objects:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.object.join()
    objects[0].name = name


def build():
    scene = bpy.data.scenes.new("Family Home – Garden Dressing")
    bpy.context.window.scene = scene
    with bpy.context.temp_override(scene=scene, view_layer=scene.view_layers[0]):
        populate(scene)


def populate(scene):
    templates = grass_models("grass_medium_01", (
        "grass_medium_01_small_a_LOD2", "grass_medium_01_small_b_LOD2",
        "grass_medium_01_tiny_c_LOD2", "grass_medium_01_mid_b_LOD2",
    ))
    grass = bpy.data.materials.new("Poly Haven grass")
    grass.use_nodes = True
    tree = grass.node_tree
    shader = next(node for node in tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Roughness"].default_value = 0.84
    textures = ASSETS / "PolyHaven/grass_medium_01/textures"
    for suffix in ("diff_1k.jpg", "alpha_1k.png"):
        image = tree.nodes.new("ShaderNodeTexImage")
        image.image = bpy.data.images.load(str(textures / f"grass_medium_01_{suffix}"), check_existing=True)
        if suffix.startswith("diff"):
            tree.links.new(image.outputs["Color"], shader.inputs["Base Color"])
        else:
            image.image.colorspace_settings.name = "Non-Color"
            mask = tree.nodes.new("ShaderNodeMath")
            mask.operation = "GREATER_THAN"
            mask.inputs[1].default_value = 0.38
            tree.links.new(image.outputs["Color"], mask.inputs[0])
            tree.links.new(mask.outputs[0], shader.inputs["Alpha"])
    for template in templates:
        template.data.materials.clear()
        template.data.materials.append(grass)
    material = surface_material("Planks037A", "Weathered planter boards")
    soil = bpy.data.materials.new("Damp garden soil")
    soil.use_nodes = True
    shader = next(node for node in soil.node_tree.nodes if node.type == "BSDF_PRINCIPLED")
    shader.inputs["Base Color"].default_value = (0.045, 0.027, 0.014, 1)
    shader.inputs["Roughness"].default_value = 0.96
    plants = []
    rng = Random(93482)

    def tuft(x, y, z, height):
        source = rng.choice(templates)
        obj = bpy.data.objects.new("Grass tuft", source.data)
        scene.collection.objects.link(obj)
        minimum = Vector(tuple(min(v.co[i] for v in source.data.vertices) for i in range(3)))
        maximum = Vector(tuple(max(v.co[i] for v in source.data.vertices) for i in range(3)))
        scale = height / (maximum.z - minimum.z)
        obj.scale = (scale, scale, scale)
        obj.rotation_euler.z = rng.uniform(0, tau)
        offset = obj.rotation_euler.to_matrix() @ Vector(((minimum.x + maximum.x) / 2, (minimum.y + maximum.y) / 2, 0))
        obj.location = (x - offset.x * scale, y - offset.y * scale, z - minimum.z * scale)
        plants.append(obj)

    for x, y in ((-4.25, 1.53), (-6.25, 1.53)):
        for dy in (-0.225, 0.225):
            board("Planter long edge", (x, y + dy, GROUND + 0.15), (1.25, 0.055, 0.30), material)
        for dx in (-0.60, 0.60):
            board("Planter end", (x + dx, y, GROUND + 0.15), (0.05, 0.40, 0.30), material)
        for dx in (-0.48, 0.48):
            for dy in (-0.242, 0.242):
                board("Planter corner batten", (x + dx, y + dy, GROUND + 0.15), (0.06, 0.035, 0.31), material)
        board("Planter soil", (x, y, GROUND + 0.24), (1.15, 0.40, 0.04), soil)
        for _ in range(17):
            tuft(x + rng.uniform(-0.49, 0.49), y + rng.uniform(-0.15, 0.15), GROUND + 0.257, rng.uniform(0.13, 0.34))

    for center, side, count in ((2.3, -1, 21), (3.5, 1, 23), (4.8, -1, 28), (6.0, 1, 26), (7.0, -1, 25)):
        for _ in range(count):
            along = center + rng.uniform(-0.44, 0.44)
            across = side * rng.uniform(0.62, 1.02)
            tuft(along + across, along - across, GROUND - 0.004, rng.uniform(0.11, 0.24))
    for _ in range(16):
        tuft(rng.uniform(5.4, 6.07), rng.uniform(7.46, 7.72), GROUND - 0.005, rng.uniform(0.16, 0.32))
    join_meshes([obj for obj in scene.objects if obj not in plants], "Planters")
    join_meshes(plants, "Poly Haven garden grass")
    add_paving(scene)
    bpy.ops.object.select_all(action="SELECT")
    result = bpy.ops.export_scene.gltf(
        filepath=str(OUTPUT), export_format="GLB", use_selection=True,
        export_tangents=True, export_animations=False,
    )
    if "FINISHED" not in result:
        raise RuntimeError(f"Export failed: {result}")
    print(f"Garden dressing exported to {OUTPUT}")


if __name__ == "__main__":
    build()
