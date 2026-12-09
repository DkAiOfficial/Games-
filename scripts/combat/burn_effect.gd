class_name BurnEffect
extends Node
## Damage-over-time with fire particles. Child of the burning body.
## Pauses automatically while the body is frozen (parent process disabled).

var dps := 8.0
var time_left := 4.0
var source: Node
var _fire: CPUParticles3D
var _tick := 0.0


static func apply_to(body: Node3D, damage_per_sec: float, seconds: float, src: Node, color := Color(1, 0.5, 0.1)) -> void:
	if body == null or Health.find_on(body) == null:
		return
	var existing := body.get_node_or_null("BurnEffect") as BurnEffect
	if existing:
		existing.time_left = maxf(existing.time_left, seconds)
		existing.dps = maxf(existing.dps, damage_per_sec)
		return
	var b := BurnEffect.new()
	b.name = "BurnEffect"
	b.dps = damage_per_sec
	b.time_left = seconds
	b.source = src
	body.add_child(b)
	b._fire = FX.create_fire(body, 1.0, Vector3(0, (body.get_meta("aim_offset", Vector3(0, 1, 0)) as Vector3).y, 0))


func _process(delta: float) -> void:
	var body := get_parent() as Node3D
	var h := Health.find_on(body)
	if h == null or h.is_dead or WaterZone.is_point_underwater(body.global_position + Vector3.UP * 0.5):
		_end()
		return
	time_left -= delta
	_tick += delta
	if _tick >= 0.25:
		h.apply_damage(dps * _tick, source)
		_tick = 0.0
	if time_left <= 0.0:
		_end()


func _end() -> void:
	if is_instance_valid(_fire):
		_fire.emitting = false
		_fire.get_tree().create_timer(0.8).timeout.connect(_fire.queue_free)
	queue_free()
