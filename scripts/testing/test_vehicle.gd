class_name TestVehicle
extends AnimatableBody3D
## Placeholder car / drone. Car: drives back and forth on X. Drone: hovers in a circle with spinning rotors.
## Explodes on death and respawns.

enum Mode { CAR, DRONE }

@export var mode: Mode = Mode.CAR
@export var patrol_distance := 25.0
@export var speed := 8.0
@export var respawn_delay := 8.0

var rotors: Array[Node3D] = []
var _start := Vector3.ZERO
var _t := 0.0
var _dir := 1.0
var _health: Health
var _knock := Vector3.ZERO


func _ready() -> void:
	_start = global_position
	sync_to_physics = false
	_health = Health.find_on(self)
	if _health:
		_health.died.connect(_on_died)


func apply_knockback(v: Vector3) -> void:
	_knock += v * (0.15 if mode == Mode.CAR else 0.5)


func _physics_process(delta: float) -> void:
	if _health and _health.is_dead:
		return
	_t += delta
	match mode:
		Mode.CAR:
			var off := global_position.x - _start.x
			if off > patrol_distance:
				_dir = -1.0
			elif off < -patrol_distance:
				_dir = 1.0
			global_position += Vector3(_dir * speed * delta, 0, 0)
			rotation.y = lerp_angle(rotation.y, PI * 0.5 if _dir < 0 else -PI * 0.5, 0.08)
		Mode.DRONE:
			var p := _start + Vector3(cos(_t * 0.4) * 10.0, sin(_t * 1.7) * 0.8, sin(_t * 0.4) * 10.0)
			global_position = p
			rotation.y = -_t * 0.4
			for r in rotors:
				r.rotate_y(40.0 * delta)
	if _knock.length() > 0.05:
		global_position += _knock * delta
		_knock = _knock.lerp(Vector3.ZERO, clampf(4.0 * delta, 0, 1))


func _on_died(_src: Node) -> void:
	FX.explosion(global_position + Vector3.UP, Color(1, 0.55, 0.15), 1.4)
	visible = false
	collision_layer = 0
	get_tree().create_timer(respawn_delay, false).timeout.connect(_respawn)


func _respawn() -> void:
	global_position = _start
	_knock = Vector3.ZERO
	visible = true
	collision_layer = 0b100
	if _health:
		_health.revive()
