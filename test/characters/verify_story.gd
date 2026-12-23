extends SceneTree

# Exercise the real movement controller, interaction rays and keyboard choices.
var body: CharacterBody3D
var level: Node3D
var failed := false
var scenario := 0

func click_menu(panel: Node, title: String):
	for button in panel.find_children("*", "Button", true, false):
		if button is Button and button.is_visible_in_tree() and button.text == title:
			button.pressed.emit()
			await frames(6)
			return
	check(false, "Missing menu action " + title)


func _initialize():
	run.call_deferred()

func check(ok: bool, message: String):
	if not ok and not failed:
		failed = true
		push_error(message)
		quit(1)

func frames(count: int):
	for i in count:
		await physics_frame

func load_level(id: String):
	for i in 1700:
		await process_frame
		level = root.find_child(id, true, false)
		body = get_first_node_in_group("player")
		if level and body and not paused and body.InputEnabled:
			await frames(10)
			print("ENTER ", id, " ", body.position)
			return
	check(false, "Failed to reach " + id)

func walk(x: float, z: float):
	var target := Vector3(x, 0, z)
	for i in 350:
		await physics_frame
		var offset := target - body.global_position
		offset.y = 0
		if offset.length() < 0.09:
			Input.action_release("move_forward")
			await frames(2)
			return
		body.look_at(body.global_position + offset)
		body.Yaw = body.rotation.y
		Input.action_press("move_forward")
	check(false, "STUCK %s toward %s" % [body.position, target])

func key(code: Key):
	var event := InputEventKey.new()
	event.physical_keycode = code
	event.pressed = true
	root.push_input(event)
	event.pressed = false
	root.push_input(event)
	await frames(4)

func shot(id: String):
	if DisplayServer.get_name() != "headless" and "--story-shots" in OS.get_cmdline_user_args():
		await RenderingServer.frame_post_draw
		var frame := root.get_texture().get_image()
		frame.resize(1024, 576)
		frame.save_png("res://_scratch/story-" + str(scenario) + "-" + id + ".png")

func interact(id: String, conversation := true):
	var point: Vector3 = level.get_node(id).global_position
	if id == "FrontDoor":
		point = level.get_node("FrontDoor/Panel").global_position
	body.look_at(Vector3(point.x, body.position.y, point.z))
	body.Yaw = body.rotation.y
	var head: Node3D = body.get_node("Head")
	head.look_at(point)
	body.Pitch = head.rotation.x
	await frames(12)
	await shot(id + "-aim")
	var action := InputEventAction.new()
	action.action = "interact"
	action.pressed = true
	root.push_input(action)
	action.pressed = false
	root.push_input(action)
	if conversation:
		await frames(14)
		print("TALK ", id, " ", body.position)
		await shot(id)
		check(level.get_node("NarrativePanel").visible, "Cannot interact with " + id)
		head.rotation = Vector3.ZERO
		body.Pitch = 0

func reply(code: Key, last: bool):
	var panel := level.get_node("NarrativePanel")
	for i in 180:
		await process_frame
		var buttons := panel.find_children("*", "Button", true, false)
		if buttons.size() > 0 and not buttons[0].disabled:
			break
	await key(code)
	check(panel.visible != last, "Wrong dialogue state at " + level.name)

func run():
	for argument in OS.get_cmdline_user_args():
		if argument.begins_with("--scenario="):
			scenario = int(argument.get_slice("=", 1))
	if scenario > 0 and "--autostart" in OS.get_cmdline_user_args():
		push_error("Scenario profiles are selected in the new story menu. Run without --autostart.")
		quit(1)
		return
	var play := "--story-console" in OS.get_cmdline_user_args() or scenario in [3, 4, 5, 7]
	change_scene_to_file("res://src/Main.tscn")
	if scenario > 0:
		for i in 1500:
			await process_frame
			if root.find_child("MainMenu", true, false):
				break
		await frames(65)
		var menu := root.find_child("MainMenu", true, false)
		await shot("main")
		await click_menu(menu, "Новая история")
		await shot("setup")
		await click_menu(menu, "Начать путешествие")
		for option in menu.find_children("*", "OptionButton", true, false):
			if option.is_visible_in_tree() and option.item_count == 12:
				var profile_index := [1, 3, 9, 8, 10, 1, 0][clampi(scenario - 1, 0, 6)]
				option.select(profile_index)
				option.item_selected.emit(profile_index)
				break
		await click_menu(menu, "Войти в историю")
	await load_level("FamilyHome")
	var visual := body.get_node("Visual")
	var first := visual.find_child("FirstPersonBody*", true, false) as MeshInstance3D
	var rig := visual.find_child("Skeleton3D", true, false) as Skeleton3D
	check(first != null and first.layers == 524288 and rig.get_bone_count() == 52, "Missing first person skin or finger rig")
	check(rig.find_bone("Middle3.L") >= 0 and rig.find_bone("Thumb3.R") >= 0, "Missing fingertip bones")
	if scenario in [2, 5, 7]:
		body.Pitch = -1.35
		body.get_node("Head").rotation.x = body.Pitch
		await frames(15)
		await shot("body")
		body.Pitch = 0.0
		body.get_node("Head").rotation.x = 0.0
	if scenario == 6:
		await interact("ReadingNote")
		await reply(KEY_1, true)
	if scenario == 7:
		await key(KEY_H)
	await walk(-3.73, 4.5)
	if scenario == 6:
		await walk(-3.74, 3.16)
		await interact("MirrorPractice")
		await reply(KEY_1, false)
		await reply(KEY_1, true)
		await walk(-3.74, 2.96)
	await walk(-3.73, 1.2)
	await interact("KitchenTalk")
	var mother := level.get_node("MotherActor").find_child("AnimationPlayer", true, false) as AnimationPlayer
	check(mother.assigned_animation == &"Talk", "Mother did not start speaking")
	var skeleton := level.get_node("MotherActor").find_child("Skeleton3D", true, false) as Skeleton3D
	var jaw := skeleton.find_bone("Jaw")
	check(jaw >= 0, "No jaw in the rig")
	var pose := skeleton.get_bone_pose_rotation(jaw)
	await frames(13)
	check(not pose.is_equal_approx(skeleton.get_bone_pose_rotation(jaw)), "Jaw is frozen")
	await shot("gesture")
	await frames(125)
	check(mother.assigned_animation == &"Listen", "Mother did not wait for an answer")
	if scenario == 2:
		await reply(KEY_2, false)
		await frames(35)
		await shot("fumble")
		await reply(KEY_2, true)
	elif scenario == 6:
		await reply(KEY_2, false)
		await reply(KEY_1, true)
	elif scenario == 4:
		await reply(KEY_3, false)
		await reply(KEY_1, true)
	else:
		if scenario == 7:
			await key(KEY_ESCAPE)
			check(body.InputEnabled, "Suspended scene held cursor")
			await interact("KitchenTalk")
		await reply(KEY_1, false)
		await reply(KEY_1, true)
	check(mother.assigned_animation == &"Idle", "Mother did not return to idle")
	await key(KEY_J)
	var panel := level.get_node("NarrativePanel")
	check(panel.visible, "Missing journal")
	var notebook := panel.get_node("JournalNotebook")
	var artwork := notebook.find_children("*", "TextureRect", true, false)[0] as TextureRect
	var rect := artwork.get_global_rect()
	var viewport_size := root.get_visible_rect().size
	if DisplayServer.get_name() != "headless":
		check(rect.get_center().x >= viewport_size.x * 0.72 and rect.end.x <= viewport_size.x, "Notebook must sit on the right")
	var found := false
	for label in panel.find_children("*", "Label", true, false):
		if label.text.contains({2:"Да ничего", 4:"по моим часам", 6:"я сам решу"}.get(scenario, "Напишу")):
			found = true
	check(found, "Journal did not remember the promise")
	for button in notebook.find_children("*", "Button", true, false):
		if button.text == "Заметки":
			button.pressed.emit()
			break
	found = false
	for label in notebook.find_children("*", "Label", true, false):
		if label.text == ("У кухни" if scenario == 2 else "Пять минут" if scenario == 4 else "Перед зеркалом" if scenario == 6 else "Надо написать маме"):
			found = true
	check(found, "Journal notes tab did not display the authored entry")
	await frames(15)
	await shot("journal")
	await key(KEY_J)
	await walk(-3.74, 2.96)
	await walk(-1.79, 2.96)
	await walk(-1.53, 1.53)
	await interact("FrontDoor", false)
	await frames(50)
	await walk(2, -2)
	await walk(3.5, -3.9)
	await interact("YardObservation")
	if play:
		await reply(KEY_2, true)
	else:
		await reply(KEY_1, false)
		await reply(KEY_1, true)
	await walk(4.7, -5.05)
	if scenario in [3, 5]:
		await key(KEY_TAB)
		check(level.get_node("NarrativePanel").visible, "No message")
	else:
		await interact("FriendMessage")
	if not play:
		await reply(KEY_1, false)
	await reply(KEY_1, true)
	await walk(6.34, -6.93)
	await interact("VisitFriend", false)
	await load_level("FriendHome")
	await walk(0.4, -0.4)
	await interact("GreetFriend")
	if play:
		await reply(KEY_1 if scenario == 4 else KEY_2, false)
		await reply(KEY_1, true)
		await interact("ConsoleActivity")
	else:
		await reply(KEY_1, false)
		await reply(KEY_2, true)
		await frames(88)
		check(level.get_node("FriendActor").position.distance_to(level.get_node("FriendByWindow").position) < 0.05, "Friend did not move")
		await interact("WindowActivity")
		await reply(KEY_1, false)
	await reply(KEY_1, true)
	if scenario in [3, 5]:
		await key(KEY_TAB)
		await frames(12)
		await shot("phone")
		check(level.get_node("NarrativePanel").visible, "Missing return message")
		await reply(KEY_1 if scenario == 3 else KEY_2, true)
	await walk(0, 1.6)
	await interact("ReturnHome", false)
	await load_level("FamilyHome")
	await walk(1.3, -1.3)
	await walk(-1.53, 1.53)
	await walk(-1.79, 2.96)
	await walk(-3.74, 2.96)
	await walk(-3.73, 1.2)
	await interact("NextConversation")
	if scenario in [3, 5, 7]:
		var expected := "Подвинься" if scenario == 3 else "второй раз"
		check(level.get_node("NarrativePanel").find_children("*", "Label", true, false).any(func(label): return label.text.contains(expected)), "Wrong supper branch")
	await reply(KEY_2 if scenario == 5 else KEY_1, true)
	await key(KEY_J)
	await shot("last")
	check(not body.InputEnabled, "Journal should release the cursor")
	panel = level.get_node("NarrativePanel")
	notebook = panel.get_node("JournalNotebook")
	var previous: Button
	var next: Button
	for button in notebook.find_children("*", "Button", true, false):
		if button.text.contains("Назад"):
			previous = button
		elif button.text.contains("Дальше"):
			next = button
	check(previous != null and next != null and not previous.disabled and next.disabled, "Journal must start at the latest entry")
	previous.pressed.emit()
	check(not next.disabled, "Journal did not move to the previous entry")
	next.pressed.emit()
	check(next.disabled, "Journal did not return to the latest entry")
	if scenario in [4, 5, 6]:
		await click_menu(notebook, "Осмыслить вечер")
		check(not notebook.visible and panel.visible, "Reflection did not open")
		await frames(12)
		await shot("reflect")
		await reply(KEY_1, true)
		await key(KEY_J)
		await click_menu(notebook, "Заметки")
		check(notebook.find_children("*", "Label", true, false).any(func(label): return label.text.contains("Перед сном")), "Reflection did not produce a page")
	await key(KEY_J)
	check(body.InputEnabled, "Journal did not return control")
	if scenario == 7:
		await key(KEY_ESCAPE)
		await frames(16)
		var pause_menu := root.find_child("PauseMenu", true, false)
		await shot("pause")
		await click_menu(pause_menu, "Сохранить")
		check(pause_menu.find_children("*", "Label", true, false).any(func(label): return label.text == "История сохранена."), "Save not acknowledged")
		await click_menu(pause_menu, "Продолжить")
	if not failed:
		print("STORY WALK PASS ", scenario)
		quit()
