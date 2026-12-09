class_name FreezePower
extends PowerBase
## Ice beam: freezes the best target (and anything within group_radius of it)
## for freeze_duration seconds (10-15 configurable).

@export_range(10.0, 15.0) var freeze_duration := 12.0
@export var max_range := 45.0
@export var cone := 25.0
@export var group_radius := 3.0
@export var beam_color := Color(0.55, 0.9, 1.0)


func _init() -> void:
	action = &"freeze"
	cooldown = 2.5


func _activate() -> bool:
	var origin := muzzle()
	var target := Targeting.find_best(origin, aim_forward(), max_range, cone, exclude_player(), _can_freeze)
	if target == null:
		failed.emit("Freeze: koi target nahi")
		return false
	var hit_point := Targeting.aim_point(target)
	FX.line_flash(origin, hit_point, beam_color, 0.12, 0.35)
	FX.burst(hit_point, beam_color, 20, 5.0, 0.3, 0.5)
	player.face_towards(hit_point - origin)
	var center := target.global_position
	for f in get_tree().get_nodes_in_group("freezable"):
		var fz := f as Freezable
		var body := fz.get_parent() as Node3D
		if body == null or not body.is_visible_in_tree():
			continue
		if body == target or body.global_position.distance_to(center) <= group_radius:
			fz.power_freeze(freeze_duration)
	return true


func _can_freeze(t: Node3D) -> bool:
	var f := t.get_node_or_null("Freezable") as Freezable
	return f != null and f.can_be_power_frozen
