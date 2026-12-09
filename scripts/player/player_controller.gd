class_name PlayerController
extends CharacterBody3D
## Third-person hero controller with a 3-state machine: GROUND, SWIM, FLIGHT.
## Movement is camera-relative. Form multipliers (Robot) are set by FormController.

signal state_changed(new_state: int)
signal supersonic_changed(active: bool)

enum State { GROUND, SWIM, FLIGHT }

@export_group("Ground")
@export var walk_speed := 7.0
@export var sprint_multiplier := 1.7
@export var jump_velocity := 8.0
@export var gravity := 24.0
@export var ground_accel := 14.0
@export var air_control := 0.35
@export var turn_speed := 12.0

@export_group("Flight")
@export var flight_speed := 22.0
@export var flight_vertical_speed := 14.0
@export var supersonic_speed := 120.0
@export var flight_accel := 4.0
@export var supersonic_accel := 1.6

@export_group("Swim")
@export var swim_speed := 5.0
@export var swim_boost_multiplier := 1.8
@export var swim_vertical_speed := 4.0
@export var chest_height := 1.3
@export var underwater_walk_factor := 0.55

# --- set by FormController ---
var speed_multiplier := 1.0
var gravity_multiplier := 1.0
var jump_multiplier := 1.0
var flight_speed_multiplier := 1.0
var can_supersonic := true
var can_swim := true
var push_power := 2.0
var input_locked := false

var state: int = State.GROUND
var is_supersonic := false
var camera_rig: Node3D # ThirdPersonCamera
var visual_root: Node3D
var spawn_point := Vector3.ZERO

var _water: WaterZone
var _yaw := 0.0
var _jump_buffer := 0.0


func _ready() -> void:
	InputHub.action_pressed.connect(_on_action)
	spawn_point = global_position
	floor_snap_length = 0.4
	floor_max_angle = deg_to_rad(50)


func _on_action(a: StringName) -> void:
	if input_locked:
		return
	match a:
		&"jump":
			_jump_buffer = 0.15
		&"fly_toggle":
			if state == State.FLIGHT:
				_set_state(State.GROUND)
			else:
				_set_state(State.FLIGHT)
				velocity.y = maxf(velocity.y, 6.0)


func _physics_process(delta: float) -> void:
	_jump_buffer = maxf(0.0, _jump_buffer - delta)
	var mv: Vector2 = Vector2.ZERO if input_locked else InputHub.move
	var cam_basis := _camera_basis()
	_water = WaterZone.zone_at(global_position + Vector3.UP * 0.2)
	_update_state()

	match state:
		State.GROUND:
			_ground_move(delta, mv, cam_basis)
		State.SWIM:
			_swim_move(delta, mv, cam_basis)
		State.FLIGHT:
			_flight_move(delta, mv, cam_basis)

	move_and_slide()
	_push_bodies()
	_update_visual(delta)
	if global_position.y < -60.0:
		respawn()


func _camera_basis() -> Basis:
	if camera_rig and camera_rig.has_method("get_view_basis"):
		return camera_rig.get_view_basis()
	return Basis()


func _update_state() -> void:
	var chest_under := _water != null and global_position.y + chest_height < _water.surface_y
	match state:
		State.GROUND:
			if chest_under and can_swim:
				_set_state(State.SWIM)
		State.SWIM:
			if not can_swim or _water == null:
				_set_state(State.GROUND)
			elif is_on_floor() and global_position.y + chest_height > _water.surface_y + 0.1:
				_set_state(State.GROUND)
		State.FLIGHT:
			# flying into deep water -> swim
			if chest_under and can_swim and global_position.y + chest_height < _water.surface_y - 0.6:
				_set_state(State.SWIM)


func _set_state(s: int) -> void:
	if s == state:
		return
	state = s
	if s != State.FLIGHT:
		_set_supersonic(false)
	state_changed.emit(s)


func _flat_dir(mv: Vector2, b: Basis) -> Vector3:
	var fwd := -b.z
	fwd.y = 0.0
	fwd = fwd.normalized() if fwd.length() > 0.001 else Vector3.FORWARD
	var right := b.x
	right.y = 0.0
	right = right.normalized()
	return fwd * mv.y + right * mv.x


func _ground_move(delta: float, mv: Vector2, b: Basis) -> void:
	var dir := _flat_dir(mv, b)
	var spd := walk_speed * speed_multiplier
	if InputHub.is_held(&"boost") and not input_locked:
		spd *= sprint_multiplier
	var underwater := _water != null and global_position.y + chest_height < _water.surface_y
	if underwater:
		spd *= underwater_walk_factor
	var target := dir * spd
	var accel := ground_accel if is_on_floor() else ground_accel * air_control
	velocity.x = lerpf(velocity.x, target.x, clampf(accel * delta, 0.0, 1.0))
	velocity.z = lerpf(velocity.z, target.z, clampf(accel * delta, 0.0, 1.0))
	if is_on_floor():
		if _jump_buffer > 0.0:
			velocity.y = jump_velocity * jump_multiplier
			_jump_buffer = 0.0
	else:
		var g := gravity * gravity_multiplier * (0.45 if underwater else 1.0)
		velocity.y -= g * delta
		velocity.y = maxf(velocity.y, -60.0)
	if dir.length() > 0.05:
		_face(dir, delta)


func _swim_move(delta: float, mv: Vector2, b: Basis) -> void:
	var dir := _flat_dir(mv, b)
	var spd := swim_speed * (swim_boost_multiplier if InputHub.is_held(&"boost") else 1.0)
	var target := dir * spd
	var vy := 0.0
	var surface_target := _water.surface_y - chest_height + 0.15
	if InputHub.is_held(&"fly_down"):
		vy = -swim_vertical_speed
	elif InputHub.is_held(&"jump") and global_position.y < surface_target - 0.2:
		vy = swim_vertical_speed
	else:
		vy = clampf((surface_target - global_position.y) * 3.0, -swim_vertical_speed, swim_vertical_speed)
	# jump out of the water when floating at the surface
	if _jump_buffer > 0.0 and global_position.y >= surface_target - 0.3:
		_jump_buffer = 0.0
		_set_state(State.GROUND)
		velocity.y = jump_velocity * 1.1
		return
	velocity = velocity.lerp(Vector3(target.x, vy, target.z), clampf(4.0 * delta, 0.0, 1.0))
	if dir.length() > 0.05:
		_face(dir, delta)


func _flight_move(delta: float, mv: Vector2, b: Basis) -> void:
	var fwd := -b.z
	var dir := (fwd * mv.y + b.x * mv.x)
	var boosting := InputHub.is_held(&"boost") and mv.y > 0.3 and not input_locked
	var supersonic := boosting and can_supersonic
	_set_supersonic(supersonic)
	var spd := flight_speed * flight_speed_multiplier
	var accel := flight_accel
	if supersonic:
		spd = supersonic_speed
		accel = supersonic_accel
	elif boosting:
		spd *= 1.6
	var target := dir * spd
	if not input_locked:
		if InputHub.is_held(&"jump"):
			target.y += flight_vertical_speed * flight_speed_multiplier
		if InputHub.is_held(&"fly_down"):
			target.y -= flight_vertical_speed * flight_speed_multiplier
	velocity = velocity.lerp(target, clampf(accel * delta, 0.0, 1.0))
	if is_on_floor() and velocity.y < 0.1 and mv.length() < 0.1 and not InputHub.is_held(&"jump"):
		pass # hovering just above ground is allowed
	var flat := Vector3(velocity.x, 0, velocity.z)
	if flat.length() > 1.0:
		_face(flat, delta)


func _set_supersonic(on: bool) -> void:
	if on == is_supersonic:
		return
	is_supersonic = on
	if on:
		FX.shockwave(global_position + Vector3.UP, Color(0.8, 0.9, 1.0), 10.0, 0.5)
	supersonic_changed.emit(on)


func _face(dir: Vector3, delta: float) -> void:
	var target_yaw := atan2(-dir.x, -dir.z)
	_yaw = lerp_angle(_yaw, target_yaw, clampf(turn_speed * delta, 0.0, 1.0))


## Instantly face a world direction (used when firing powers).
func face_towards(dir: Vector3) -> void:
	if Vector2(dir.x, dir.z).length() > 0.01:
		_yaw = atan2(-dir.x, -dir.z)


func _update_visual(delta: float) -> void:
	if visual_root == null:
		return
	var pitch := 0.0
	var roll := 0.0
	if state == State.FLIGHT:
		var spd := velocity.length()
		pitch = -clampf(spd / 30.0, 0.0, 1.0) * deg_to_rad(65 if is_supersonic else 35)
	elif state == State.SWIM:
		pitch = -deg_to_rad(60) * clampf(Vector2(velocity.x, velocity.z).length() / swim_speed, 0.0, 1.0)
	var cur := visual_root.rotation
	visual_root.rotation = Vector3(lerp_angle(cur.x, pitch, clampf(6.0 * delta, 0, 1)), _yaw, lerp_angle(cur.z, roll, 0.2))


func _push_bodies() -> void:
	for i in get_slide_collision_count():
		var c := get_slide_collision(i)
		var rb := c.get_collider() as RigidBody3D
		if rb and not rb.freeze:
			var push := -c.get_normal()
			push.y = maxf(push.y, 0.0)
			rb.apply_central_impulse(push * push_power * maxf(1.0, velocity.length() * 0.3))


func get_speed() -> float:
	return velocity.length()


func respawn() -> void:
	global_position = spawn_point
	velocity = Vector3.ZERO
	_set_state(State.GROUND)


func state_name() -> String:
	if state == State.FLIGHT:
		return "SUPERSONIC" if is_supersonic else "FLIGHT"
	return "SWIM" if state == State.SWIM else "GROUND"
