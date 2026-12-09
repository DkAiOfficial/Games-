class_name TestDummy
extends CharacterBody3D
## Placeholder NPC: patrols between two points, takes knockback, falls over when dead, respawns.

@export var patrol_distance := 8.0
@export var speed := 2.0
@export var respawn_delay := 6.0

var _start := Vector3.ZERO
var _dir := 1.0
var _knock := Vector3.ZERO
var _visual: Node3D
var _health: Health


func _ready() -> void:
	_start = global_position
	_visual = get_node_or_null("Visual")
	_health = Health.find_on(self)
	if _health:
		_health.died.connect(_on_died)


func apply_knockback(v: Vector3) -> void:
	_knock += v


func _physics_process(delta: float) -> void:
	if not is_on_floor():
		velocity.y -= 24.0 * delta
	var walk := Vector3.ZERO
	if _health and not _health.is_dead:
		var off := global_position.x - _start.x
		if off > patrol_distance:
			_dir = -1.0
		elif off < -patrol_distance:
			_dir = 1.0
		walk = Vector3(_dir * speed, 0, 0)
		if _visual:
			_visual.rotation.y = lerp_angle(_visual.rotation.y, atan2(-walk.x, -walk.z), 0.15)
	velocity.x = walk.x + _knock.x
	velocity.z = walk.z + _knock.z
	if _knock.y > 0.0:
		velocity.y = _knock.y
		_knock.y = 0.0
	_knock = _knock.lerp(Vector3.ZERO, clampf(3.0 * delta, 0, 1))
	move_and_slide()
	if global_position.y < -40.0:
		_respawn()


func _on_died(_src: Node) -> void:
	if _visual:
		_visual.create_tween().tween_property(_visual, "rotation:x", -PI * 0.5, 0.4)
	FX.burst(global_position + Vector3.UP, Color(1, 0.3, 0.2), 20, 4.0, 0.3, 0.6, 6.0)
	get_tree().create_timer(respawn_delay, false).timeout.connect(_respawn)


func _respawn() -> void:
	global_position = _start
	velocity = Vector3.ZERO
	_knock = Vector3.ZERO
	if _visual:
		_visual.rotation = Vector3.ZERO
	if _health:
		_health.revive()
	FX.burst(global_position + Vector3.UP, Color(0.4, 1, 0.5), 20, 3.0, 0.3, 0.6)
