extends Node
## Automated smoke test (added by main.gd when started with `-- --smoke`):
##   godot --headless --path . -- --smoke
## Optional screenshots (needs a display):  godot --path . -- --smoke --shots=/tmp/shots

var main: Node
var player: PlayerController
var failures := 0
var shots_dir := ""


func _ready() -> void:
	for a in OS.get_cmdline_user_args():
		if a.begins_with("--shots="):
			shots_dir = a.substr(8)
	_run.call_deferred()


func wait(frames: int) -> void:
	for i in frames:
		await get_tree().physics_frame


func check(cond: bool, label: String) -> void:
	print(("  PASS  " if cond else "  FAIL  ") + label)
	if not cond:
		failures += 1


func shot(name: String) -> void:
	if shots_dir == "":
		return
	await get_tree().process_frame
	await get_tree().process_frame
	var img := get_viewport().get_texture().get_image()
	img.save_png(shots_dir.path_join(name + ".png"))


func _run() -> void:
	await wait(10)
	main = get_parent()
	player = main.player
	var IH = InputHub
	var TM = TimeManager
	print("== Mafia Hero smoke test ==")
	await wait(30)
	check(player.is_on_floor(), "player lands on ground")
	await shot("01_spawn")

	# walk forward
	var z0 := player.global_position.z
	IH.touch_move = Vector2(0, 1)
	await wait(60)
	IH.touch_move = Vector2.ZERO
	check(player.global_position.z < z0 - 3.0, "joystick moves player forward (dz=%.1f)" % (player.global_position.z - z0))

	# jump
	IH.press(&"jump")
	await wait(12)
	check(player.global_position.y > 0.8, "jump (y=%.2f)" % player.global_position.y)
	await wait(60)

	# flight
	IH.press(&"fly_toggle")
	await wait(2)
	check(player.state == PlayerController.State.FLIGHT, "fly toggle -> FLIGHT")
	IH.set_hold(&"jump", true)
	await wait(300)
	IH.set_hold(&"jump", false)
	check(player.global_position.y > 50.0, "fly up (y=%.1f)" % player.global_position.y)
	main.camera_rig.pitch = 0.0
	IH.set_hold(&"boost", true)
	IH.touch_move = Vector2(0, 1)
	await wait(150)
	check(player.is_supersonic, "supersonic boost active")
	check(player.get_speed() > 60.0, "supersonic speed %.0f km/h" % (player.get_speed() * 3.6))
	await shot("02_supersonic")
	IH.set_hold(&"boost", false)
	IH.touch_move = Vector2.ZERO
	IH.press(&"fly_toggle")
	await wait(2)
	check(player.state == PlayerController.State.GROUND, "land toggle -> GROUND")

	# swim: drop into river
	player.global_position = Vector3(50, 2, 20)
	player.velocity = Vector3.ZERO
	await wait(120)
	check(player.state == PlayerController.State.SWIM, "falls in river -> SWIM (y=%.1f)" % player.global_position.y)
	await shot("03_swim")

	# back to plaza
	player.respawn()
	main.camera_rig.yaw = 0.0
	main.camera_rig.pitch = -8.0
	await wait(40)
	await shot("04_plaza")

	# energy blast at dummies / car
	var dummies := []
	for n in main.get_tree().get_nodes_in_group("targetable"):
		dummies.append(n)
	var total_before := 0.0
	for d in dummies:
		total_before += Health.find_on(d).current
	for i in 2:
		IH.press(&"blast")
		await wait(22)
	await wait(10)
	var total_after := 0.0
	for d in dummies:
		total_after += Health.find_on(d).current
	check(total_after < total_before, "energy blast deals damage (-%.0f hp)" % (total_before - total_after))
	var burning := 0
	for d in dummies:
		if d.get_node_or_null("BurnEffect"):
			burning += 1
	check(burning > 0, "burn DoT applied to %d target(s)" % burning)
	await shot("05_blast")
	for i in 3:
		IH.press(&"blast")
		await wait(22)

	# freeze
	await wait(10)
	IH.press(&"freeze")
	await wait(5)
	var frozen := 0
	for f in main.get_tree().get_nodes_in_group("freezable"):
		if f.power_frozen:
			frozen += 1
	check(frozen > 0, "freeze power froze %d target(s)" % frozen)
	await shot("06_freeze")

	# time stop
	var car: Node3D = main.get_node("Phase2_TestTargets/TestCar_Placeholder")
	var drone: Node3D = main.get_node("Phase2_TestTargets/TestDrone_Placeholder")
	IH.press(&"time_stop")
	await wait(3)
	check(TM.is_time_stopped, "time stop active")
	var cp: Vector3 = car.global_position
	var dp: Vector3 = drone.global_position
	var pz := player.global_position.z
	IH.touch_move = Vector2(0, -1)
	IH.press(&"blast")
	await wait(60)
	IH.touch_move = Vector2.ZERO
	check(car.global_position.distance_to(cp) < 0.01, "car frozen during time stop")
	check(drone.global_position.distance_to(dp) < 0.01, "drone frozen during time stop")
	check(absf(player.global_position.z - pz) > 2.0, "player still moves during time stop")
	check(Engine.time_scale == 1.0, "Engine.time_scale untouched")
	var hanging := 0
	for n in main.get_children():
		if n is EnergyProjectile:
			hanging += 1
	check(hanging > 0, "projectile hangs in mid-air (%d)" % hanging)
	await shot("07_timestop")
	TM.end_time_stop()
	await wait(30)
	check(car.global_position.distance_to(cp) > 0.05 or car.get_node("Freezable").is_frozen, "car resumes after time stop")

	# robot transform
	IH.press(&"transform")
	await wait(70)
	check(main.form.current == FormController.Form.ROBOT, "transform -> HEAVY ROBOT")
	var cap := player.get_node("Collision").shape as CapsuleShape3D
	check(is_equal_approx(cap.height, 3.2), "robot capsule height 3.2")
	check(is_equal_approx(player.get_node("Health").damage_resist, 0.7), "robot armor 70%")
	await shot("08_robot")
	# robot sinks in water (no swim)
	player.global_position = Vector3(50, 2, 20)
	player.velocity = Vector3.ZERO
	await wait(150)
	check(player.state == PlayerController.State.GROUND and player.global_position.y < -4.0, "robot walks river bed (y=%.1f)" % player.global_position.y)
	player.respawn()
	await wait(100)
	IH.press(&"transform")
	await wait(70)
	check(main.form.current == FormController.Form.SUPERHERO, "transform back -> HERO")

	print("== %s (%d failure(s)) ==" % ["ALL PASSED" if failures == 0 else "FAILED", failures])
	get_tree().quit(1 if failures > 0 else 0)
