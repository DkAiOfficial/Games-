class_name ThirdPersonCamera
extends Node3D
## Orbit camera rig: yaw on this node, pitch on the SpringArm3D (wall collision built-in).
## Touch drag / arrow keys rotate. FOV widens with speed and during supersonic flight.

@export var target: PlayerController
@export var pivot_height := 1.6
@export var distance := 5.5
@export var shoulder_offset := 0.7
@export var sensitivity := 0.22   # degrees per pixel
@export var min_pitch := -70.0
@export var max_pitch := 55.0
@export var base_fov := 70.0
@export var flight_fov := 80.0
@export var supersonic_fov := 100.0

var yaw := 0.0
var pitch := -12.0
var camera: Camera3D
var arm: SpringArm3D
var _dist_mul := 1.0
var _pivot_target := 1.6
var _pivot := 1.6
var _shake := 0.0


func _ready() -> void:
	top_level = true
	arm = SpringArm3D.new()
	arm.collision_mask = 1
	arm.margin = 0.3
	var s := SphereShape3D.new()
	s.radius = 0.25
	arm.shape = s
	add_child(arm)
	camera = Camera3D.new()
	camera.fov = base_fov
	camera.far = 1500.0
	camera.cull_mask = 0xFFFFF & ~FX.MINIMAP_LAYER_BIT
	camera.current = true
	arm.add_child(camera)
	_pivot_target = pivot_height
	_pivot = pivot_height
	if target:
		arm.add_excluded_object(target.get_rid())
		yaw = rad_to_deg(target.rotation.y)
		global_position = target.global_position + Vector3.UP * _pivot


## Robot form framing: further and higher.
func set_form_framing(distance_mul: float, new_pivot_height: float) -> void:
	_dist_mul = distance_mul
	_pivot_target = new_pivot_height


func add_shake(amount: float) -> void:
	_shake = maxf(_shake, amount)


func get_view_basis() -> Basis:
	return camera.global_basis if camera else global_basis


func _process(delta: float) -> void:
	if target == null:
		return
	var look := InputHub.consume_look()
	yaw -= look.x * sensitivity
	pitch = clampf(pitch - look.y * sensitivity, min_pitch, max_pitch)
	_pivot = lerpf(_pivot, _pivot_target, clampf(5.0 * delta, 0, 1))
	var goal := target.global_position + Vector3.UP * _pivot
	var follow := 30.0 if target.is_supersonic else 18.0
	global_position = global_position.lerp(goal, clampf(follow * delta, 0, 1))
	rotation = Vector3(0, deg_to_rad(yaw), 0)
	arm.rotation = Vector3(deg_to_rad(pitch), 0, 0)
	arm.position.x = lerpf(arm.position.x, shoulder_offset * _dist_mul, clampf(5.0 * delta, 0, 1))
	var speed := target.get_speed()
	var want_len := distance * _dist_mul
	var want_fov := base_fov
	if target.state == PlayerController.State.FLIGHT:
		want_fov = supersonic_fov if target.is_supersonic else lerpf(base_fov, flight_fov, clampf(speed / 30.0, 0, 1))
		want_len *= 1.0 + clampf(speed / 120.0, 0.0, 0.5)
	arm.spring_length = lerpf(arm.spring_length, want_len, clampf(4.0 * delta, 0, 1))
	camera.fov = lerpf(camera.fov, want_fov, clampf(3.0 * delta, 0, 1))
	if target.is_supersonic:
		_shake = maxf(_shake, 0.06)
	if _shake > 0.001:
		camera.h_offset = randf_range(-_shake, _shake)
		camera.v_offset = randf_range(-_shake, _shake)
		_shake = lerpf(_shake, 0.0, clampf(8.0 * delta, 0, 1))
	else:
		camera.h_offset = 0.0
		camera.v_offset = 0.0


## Point under the screen centre (crosshair).
func get_aim_point(max_dist := 300.0, exclude: Array[RID] = []) -> Vector3:
	var from := camera.global_position
	var dir := -camera.global_basis.z
	var q := PhysicsRayQueryParameters3D.create(from, from + dir * max_dist, 0b101, exclude)
	var hit := get_world_3d().direct_space_state.intersect_ray(q)
	return hit.position if not hit.is_empty() else from + dir * max_dist
