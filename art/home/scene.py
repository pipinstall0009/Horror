"""Rebuild geometry proxies and lighting for the imported Blender models."""

import json
from math import pi
from pathlib import Path

root = Path(__file__).resolve().parents[2]
colliders, lights = json.loads((root / "_scratch/home.json").read_text())


def vec(*values):
    return "Vector3(" + ", ".join(f"{v:.6f}" for v in values) + ")"


scene = """[gd_scene format=3 uid="uid://d51vws4xnnk3a"]

[ext_resource type="PackedScene" uid="uid://bnhggrdsdybux" path="res://src/game/level/home/FamilyHouse.glb" id="1"]
[ext_resource type="PackedScene" uid="uid://cp1mvdpe00cje" path="res://src/game/level/home/FrontDoor.glb" id="2"]
[ext_resource type="Script" path="res://src/game/interaction/HingedDoor.cs" id="3"]
[ext_resource type="Script" path="res://src/game/level/PlayableLevel.cs" id="4"]
[ext_resource type="PackedScene" path="res://src/game/level/home/Child.tscn" id="5"]

[sub_resource type="ProceduralSkyMaterial" id="Dusk"]
sky_top_color = Color(0.04, 0.105, 0.22, 1)
sky_horizon_color = Color(0.39, 0.47, 0.6, 1)
ground_horizon_color = Color(0.36, 0.44, 0.55, 1)
ground_bottom_color = Color(0.05, 0.09, 0.13, 1)

[sub_resource type="Sky" id="Sky"]
sky_material = SubResource("Dusk")

[sub_resource type="Environment" id="Evening"]
background_mode = 2
sky = SubResource("Sky")
ambient_light_source = 2
ambient_light_color = Color(0.54, 0.64, 0.83, 1)
ambient_light_energy = 0.255
tonemap_mode = 2
ssao_enabled = true
ssao_radius = 0.58
ssao_intensity = 2.2
ssil_enabled = true
ssil_radius = 1.6
glow_enabled = true
glow_intensity = 0.47
fog_enabled = true
fog_light_color = Color(0.26, 0.36, 0.48, 1)
fog_density = 0.013
fog_sky_affect = 0.24

[sub_resource type="StandardMaterial3D" id="WindowGlass"]
transparency = 1
cull_mode = 2
albedo_color = Color(0.49, 0.65, 0.72, 0.068)
metallic = 0.0
metallic_specular = 0.12
roughness = 0.32

[sub_resource type="QuadMesh" id="Pane"]
material = SubResource("WindowGlass")

[sub_resource type="BoxShape3D" id="Door"]
size = Vector3(0.96, 2.09, 0.082)

[sub_resource type="BoxShape3D" id="Steps"]
size = Vector3(2.1, 0.12, 0.84)

"""
nodes = """[node name="FamilyHome" type="Node3D"]
script = ExtResource("4")
PlayerTemplate = ExtResource("5")

[node name="House" parent="." instance=ExtResource("1")]

[node name="BlueHour" type="WorldEnvironment" parent="."]
environment = SubResource("Evening")

[node name="SkyLight" type="DirectionalLight3D" parent="."]
rotation = Vector3(-0.66, 2.49, 0)
light_color = Color(0.59, 0.74, 1, 1)
light_energy = 0.43
shadow_enabled = true
directional_shadow_max_distance = 36.0

[node name="PlayerSpawn" type="Marker3D" parent="."]
position = Vector3(-2.52, 0.04, 4.63)
rotation = Vector3(0, -2.12, 0)

[node name="FrontDoor" type="StaticBody3D" parent="."]
position = Vector3(-0.205, 0, 0.885)
rotation = Vector3(0, -0.785398, 0)
collision_layer = 5
script = ExtResource("3")
Flag = "home.front_door"

[node name="Leaf" parent="FrontDoor" instance=ExtResource("2")]

[node name="Panel" type="CollisionShape3D" parent="FrontDoor"]
position = Vector3(-0.48, 1.045, 0)
shape = SubResource("Door")

[node name="Structure" type="StaticBody3D" parent="."]

[node name="Steps" type="CollisionShape3D" parent="Structure"]
position = Vector3(0.77, -0.206, -0.77)
rotation = Vector3(-0.403, -0.785398, 0)
shape = SubResource("Steps")

"""
for i, (x, y, z, w, d, h, a) in enumerate(colliders):
    scene += f'[sub_resource type="BoxShape3D" id="Box{i}"]\nsize = {vec(w, h, d)}\n\n'
    nodes += f'[node name="Part{i}" type="CollisionShape3D" parent="Structure"]\nposition = {vec(-x, z, y)}\nrotation = {vec(0, a, 0)}\nshape = SubResource("Box{i}")\n\n'
for name, x, y, z, w, h, a in [
    ("Kitchen", 5.2, -0.125, 1.525, 2.75, 1.55, 0),
    ("Bedroom", -0.125, 5.48, 1.575, 1.2, 1.35, pi / 2),
    ("Living", -0.125, 2.43, 1.575, 1.2, 1.35, pi / 2),
    ("Rear", 6.1, 7.25, 1.575, 1.4, 1.35, 0),
]:
    nodes += f"""[node name="{name}Window" type="MeshInstance3D" parent="."]
position = {vec(-x, z, y)}
rotation = {vec(0, a, 0)}
scale = {vec(w, h, 1)}
mesh = SubResource("Pane")
cast_shadow = 0

"""
for name, x, y, z, p, r, color, shadow in lights:
    rgb = ", ".join(f"{v / 255:.4f}" for v in bytes.fromhex(color))
    nodes += f"""[node name="{name}" type="OmniLight3D" parent="."]
position = {vec(-x, z, y)}
light_color = Color({rgb}, 1)
light_energy = {round(p * (0.53 if shadow else 0.61), 3)}
omni_range = {r}
omni_attenuation = 1.38
shadow_enabled = {str(shadow).lower()}
shadow_blur = 2.5
light_size = 0.073

"""
(root / "src/game/level/home/FamilyHome.tscn").write_text(scene + nodes.rstrip() + "\n", encoding="utf8", newline="\n")
