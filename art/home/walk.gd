# Run against the real main scene with --autostart and a real-time frame cap.
extends SceneTree

const ROUTE := [
	Vector2(2.52, 4.50), Vector2(3.73, 4.50),
	Vector2(3.73, 5.10), Vector2(5.05, 5.10), Vector2(3.73, 5.10), # Mother
	Vector2(3.73, 3.17), Vector2(4.68, 3.23), Vector2(5.95, 3.50), # Bath
	Vector2(4.68, 3.23), Vector2(3.74, 3.17),
	Vector2(3.74, 1.20), Vector2(5.32, 1.20), Vector2(3.74, 1.20), # Kitchen
	Vector2(3.74, 2.96), Vector2(1.79, 2.96), Vector2(1.53, 1.53),
	Vector2(-2, -2), Vector2(-1.12, -1.12), Vector2(1.39, 1.39), # Return via porch
]

func _initialize():
	run.call_deferred()


func run():
	change_scene_to_file("res://src/Main.tscn")
	for i in 1400:
		await process_frame
		if get_first_node_in_group("player") and not paused:
			break
	var body = get_first_node_in_group("player")
	if not body:
		quit(1)
		return
	for i in 10:
		await physics_frame
	if abs(body.global_position.y) > .03:
		push_error("Spawn above floor at ", body.global_position)
		quit(1)
		return
	for target in ROUTE:
		for i in 190:
			await physics_frame
			var delta = Vector3(-target.x, 0, target.y) - body.global_position
			delta.y = 0
			if delta.length() < .046:
				break
			if i == 189:
				push_error("Blocked at ", body.global_position, " en route to ", target)
				quit(1)
				return
			body.look_at(body.global_position + delta)
			body.Yaw = body.rotation.y
			Input.action_press("move_forward")
		Input.action_release("move_forward")
		print("Reached ", body.global_position)
		if target == Vector2(1.53, 1.53):
			body.look_at(Vector3(-.54, body.global_position.y, .54))
			body.Yaw = body.rotation.y
			for i in 5:
				await physics_frame
			var action = InputEventAction.new()
			action.action = "interact"
			action.pressed = true
			root.push_input(action)
			for i in 50:
				await physics_frame
	print("WALK PASS")
	quit()
