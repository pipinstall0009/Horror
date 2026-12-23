extends SceneTree

var animation: AnimationPlayer

func _initialize() -> void:
	run.call_deferred()

func wait_clip(clip: StringName) -> bool:
	for i in 120:
		await process_frame
		if animation.assigned_animation == clip:
			return true
	push_error("Expected %s, got %s" % [clip, animation.assigned_animation])
	quit(1)
	return false

func key(code: Key) -> void:
	var event := InputEventKey.new()
	event.physical_keycode = code
	event.pressed = true
	root.push_input(event)
	event.pressed = false
	root.push_input(event)

func pulse(action: StringName) -> void:
	Input.action_press(action)
	for i in 3:
		await physics_frame
	Input.action_release(action)

func run() -> void:
	change_scene_to_file("res://src/Main.tscn")
	for i in 1000:
		await process_frame
		if get_first_node_in_group("player") != null:
			break
	var player := get_first_node_in_group("player") as CharacterBody3D
	if player == null:
		push_error("Game player did not spawn.")
		quit(1)
		return
	var visual := player.get_node_or_null("Visual")
	if visual == null:
		push_error("Game player has no visual.")
		quit(1)
		return
	animation = visual.find_child("AnimationPlayer", true, false) as AnimationPlayer
	var meshes := visual.find_children("*", "MeshInstance3D", true, false)
	var camera := player.get_node("Head/Camera") as Camera3D
	var preview := player.get_node("Head/PreviewArm/PreviewCamera") as Camera3D
	if animation == null or meshes.is_empty() or not camera.current or camera.cull_mask & 2 != 0:
		push_error("Invalid player visual or first-person camera.")
		quit(1)
		return
	var has_body := false
	var has_skin := false
	for mesh in meshes:
		if mesh.name.begins_with("FirstPersonBody"):
			has_skin = true
			if not mesh.layers & camera.cull_mask or mesh.layers & preview.cull_mask:
				push_error("First person skin must be exclusive to gameplay.")
				quit(1)
				return
			continue
		has_body = true
		if mesh.layers & camera.cull_mask or not mesh.layers & preview.cull_mask:
			push_error("Body visibility is wrong for first-person or preview.")
			quit(1)
			return
	if not has_body or not has_skin:
		push_error("Both character skins are required.")
		quit(1)
		return
	if not await wait_clip(&"Idle"):
		return
	key(KEY_F6)
	for i in 3:
		await process_frame
	if not preview.current:
		push_error("Preview camera did not activate.")
		quit(1)
		return
	Input.action_press(&"move_forward")
	if not await wait_clip(&"Walk"):
		return
	Input.action_press(&"sprint")
	if not await wait_clip(&"Run"):
		return
	Input.action_release(&"sprint")
	await pulse(&"crouch")
	if not await wait_clip(&"CrouchWalk"):
		return
	Input.action_release(&"move_forward")
	if not await wait_clip(&"CrouchIdle"):
		return
	await pulse(&"crouch")
	await pulse(&"jump")
	if not await wait_clip(&"Jump"):
		return
	key(KEY_F6)
	for i in 3:
		await process_frame
	if not camera.current:
		push_error("First-person camera did not return.")
		quit(1)
		return
	print("GAME CHARACTER PASS")
	quit()
