"""Load Horror's local PBR library into Blender without changing the scene."""
import json
from pathlib import Path

import bpy

LIBRARY = Path(__file__).resolve().parents[2] / "_references" / "pbr-library"


def load_material(asset_id: str):
    """Create or reuse a material from a local manifest entry."""
    entries = json.loads((LIBRARY / "manifest.json").read_text(encoding="utf-8-sig"))
    entry = next((item for item in entries if item["id"] == asset_id), None)
    if entry is None:
        raise KeyError(f"Unknown PBR material: {asset_id}")
    name = "Horror_PBR_" + asset_id
    existing = bpy.data.materials.get(name)
    if existing:
        return existing
    files = {item["map"]: LIBRARY / item["file"] for item in entry["files"]}
    for path in files.values():
        if not path.is_file():
            raise FileNotFoundError(path)
    material = bpy.data.materials.new(name)
    material.use_nodes = True
    nodes = material.node_tree.nodes
    links = material.node_tree.links
    shader = next(node for node in nodes if node.type == "BSDF_PRINCIPLED")
    shader.location = (320, 100)
    output = next(node for node in nodes if node.type == "OUTPUT_MATERIAL")
    output.location = (640, 100)
    for index, (kind, path) in enumerate(files.items()):
        image = bpy.data.images.load(str(path), check_existing=True)
        image.colorspace_settings.name = "sRGB" if kind == "Diffuse" else "Non-Color"
        texture = nodes.new("ShaderNodeTexImage")
        texture.image = image
        texture.label = kind
        texture.location = (-640, 300 - index * 270)
        if kind == "Diffuse":
            links.new(texture.outputs["Color"], shader.inputs["Base Color"])
        elif kind == "Rough":
            links.new(texture.outputs["Color"], shader.inputs["Roughness"])
        elif kind == "nor_gl":
            normal = nodes.new("ShaderNodeNormalMap")
            normal.location = (-260, texture.location.y)
            links.new(texture.outputs["Color"], normal.inputs["Color"])
            links.new(normal.outputs["Normal"], shader.inputs["Normal"])
        elif kind == "Metal":
            links.new(texture.outputs["Color"], shader.inputs["Metallic"])
    material["source"] = entry["source"]
    material["license"] = entry["license"]
    return material
