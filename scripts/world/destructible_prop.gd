class_name DestructibleProp
extends RigidBody3D
## Breakable physics prop (crate, barrel). Explodes into particles and respawns (test mode).

@export var respawn_delay := 8.0
@export var debris_color := Color(0.6, 0.42, 0.25)

var _start: Transform3D
var _health: Health


func _ready() -> void:
	_start = global_transform
	_health = Health.find_on(self)
	if _health:
		_health.died.connect(_on_died)


func _on_died(src: Node) -> void:
	FX.explosion(global_position, Color(1, 0.6, 0.2), 0.8)
	FX.burst(global_position, debris_color, 24, 8.0, 0.35, 1.2, 14.0, false)
	GameEvents.prop_destroyed.emit(self, src)
	visible = false
	freeze = true
	collision_layer = 0
	collision_mask = 0
	get_tree().create_timer(respawn_delay, false).timeout.connect(_respawn)


func _respawn() -> void:
	global_transform = _start
	linear_velocity = Vector3.ZERO
	angular_velocity = Vector3.ZERO
	collision_layer = 0b100
	collision_mask = 0b111
	freeze = false
	visible = true
	if _health:
		_health.revive()
