extends SceneTree

var animation: AnimationPlayer

func _initialize() -> void:
	run.call_deferred()

func wait_clip(clip: StringName, frames := 100) -> bool:
	for i in frames:
		await process_frame
		if animation.assigned_animation == clip:
			return true
	push_error("Character lab expected %s, got %s" % [clip, animation.assigned_animation])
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
	for i in 850:
		await process_frame
		if root.find_child("CharacterLab", true, false) and get_first_node_in_group("player"):
			break
	var lab := root.find_child("CharacterLab", true, false)
	if lab == null:
		push_error("CharacterLab did not load.")
		quit(1)
		return
	var player := get_first_node_in_group("player") as CharacterBody3D
	if player == null:
		push_error("Missing lab player")
		quit(1)
		return
	animation = player.get_node("Visual").find_child("AnimationPlayer", true, false) as AnimationPlayer
	var skeleton := player.get_node("Visual").find_child("Skeleton3D", true, false) as Skeleton3D
	if player == null or animation == null or skeleton == null or skeleton.get_bone_count() != 52:
		push_error("Player, skin or animation player missing.")
		quit(1)
		return
	if not await wait_clip(&"Idle"):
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
	if not await wait_clip(&"Idle"):
		return
	await pulse(&"jump")
	if not await wait_clip(&"Jump"):
		return
	if not await wait_clip(&"Idle"):
		return
	key(KEY_F7)
	if not await wait_clip(&"Wave"):
		return
	player.position = Vector3.ZERO
	player.velocity = Vector3.ZERO
	key(KEY_F6)
	var first_person := player.get_node("Head/Camera") as Camera3D
	for i in 12:
		await physics_frame
	var panel := lab.get_node("NarrativePanel") as CanvasLayer
	var interact := InputEventAction.new()
	interact.action = &"interact"
	interact.pressed = true
	root.push_input(interact)
	for i in 8:
		await process_frame
	if not first_person.current or not panel.visible:
		push_error("First-person camera or narrative interaction failed.")
		quit(1)
		return
	print("CHARACTER LAB PASS")
	quit()
