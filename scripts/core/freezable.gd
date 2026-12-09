class_name Freezable
extends Node
## Add as a child named "Freezable" to any NPC / vehicle / drone / prop.
## - Freeze Power: pauses the parent for N seconds with an icy tint.
## - Global Time Stop: pauses the parent while TimeManager.is_time_stopped.
## Pausing works by setting the parent's process_mode to DISABLED (stops every AI script,
## AnimationPlayer, particles, NavigationAgent logic below it) and freezing RigidBody3D physics.

signal frozen_changed(is_frozen: bool)

@export var can_be_power_frozen := true
@export var ice_color := Color(0.55, 0.85, 1.0, 0.55)

var power_frozen := false
var time_frozen := false
var power_time_left := 0.0
var is_frozen: bool:
	get:
		return power_frozen or time_frozen

var _target: Node3D
var _applied := false
var _saved_mode := Node.PROCESS_MODE_INHERIT
var _saved_rb_freeze := false
var _saved_lin := Vector3.ZERO
var _saved_ang := Vector3.ZERO
var _ice_meshes: Array[MeshInstance3D] = []
var _ice_prev: Array[Material] = []
var _ice_mat: StandardMaterial3D


func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	_target = get_parent() as Node3D
	add_to_group("freezable")
	TimeManager.time_stop_changed.connect(_on_time_stop)
	if TimeManager.is_time_stopped:
		_on_time_stop(true)


func power_freeze(seconds: float) -> bool:
	if not can_be_power_frozen or _target == null:
		return false
	power_time_left = maxf(power_time_left, seconds)
	if not power_frozen:
		power_frozen = true
		_set_ice(true)
		FX.ice_burst(_center())
	_refresh()
	return true


func unfreeze_power() -> void:
	if not power_frozen:
		return
	power_frozen = false
	power_time_left = 0.0
	_set_ice(false)
	FX.ice_burst(_center())
	_refresh()


func _process(delta: float) -> void:
	if power_frozen and not TimeManager.is_time_stopped:
		power_time_left -= delta
		if power_time_left <= 0.0:
			unfreeze_power()


func _on_time_stop(stopped: bool) -> void:
	time_frozen = stopped
	_refresh()


func _refresh() -> void:
	var want := is_frozen
	if want == _applied or _target == null:
		return
	_applied = want
	var rb := _target as RigidBody3D
	if want:
		_saved_mode = _target.process_mode
		_target.process_mode = Node.PROCESS_MODE_DISABLED
		if rb:
			_saved_rb_freeze = rb.freeze
			_saved_lin = rb.linear_velocity
			_saved_ang = rb.angular_velocity
			rb.freeze_mode = RigidBody3D.FREEZE_MODE_KINEMATIC
			rb.freeze = true
	else:
		_target.process_mode = _saved_mode
		if rb:
			rb.freeze = _saved_rb_freeze
			if not _saved_rb_freeze:
				rb.linear_velocity = _saved_lin
				rb.angular_velocity = _saved_ang
	frozen_changed.emit(want)


func _set_ice(on: bool) -> void:
	if on:
		if _ice_mat == null:
			_ice_mat = StandardMaterial3D.new()
			_ice_mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
			_ice_mat.albedo_color = ice_color
			_ice_mat.emission_enabled = true
			_ice_mat.emission = Color(0.4, 0.75, 1.0)
			_ice_mat.emission_energy_multiplier = 0.6
			_ice_mat.metallic_specular = 1.0
			_ice_mat.roughness = 0.05
			_ice_mat.grow = true
			_ice_mat.grow_amount = 0.04
		_ice_meshes.clear()
		_ice_prev.clear()
		for m in _target.find_children("*", "MeshInstance3D", true, false):
			var mi := m as MeshInstance3D
			if mi.layers & FX.MINIMAP_LAYER_BIT:
				continue # skip minimap icons
			_ice_meshes.append(mi)
			_ice_prev.append(mi.material_overlay)
			mi.material_overlay = _ice_mat
	else:
		for i in _ice_meshes.size():
			if is_instance_valid(_ice_meshes[i]):
				_ice_meshes[i].material_overlay = _ice_prev[i]
		_ice_meshes.clear()
		_ice_prev.clear()


func _center() -> Vector3:
	return _target.global_position + Vector3.UP


## Finds the Freezable on `node` or any of its ancestors.
static func find_on(node: Node) -> Freezable:
	var n := node
	while n != null:
		var f := n.get_node_or_null("Freezable") as Freezable
		if f != null:
			return f
		n = n.get_parent()
	return null


static func is_node_frozen(node: Node) -> bool:
	var f := find_on(node)
	return f != null and f.is_frozen
