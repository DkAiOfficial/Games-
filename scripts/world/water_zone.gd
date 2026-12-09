class_name WaterZone
extends Node3D
## Box-shaped water volume. `size` is the full box; the surface is the top face.
## Player swims when its chest is under the surface (Heavy Robot sinks and walks the bed).

static var zones: Array[WaterZone] = []

@export var size := Vector3(20, 6, 600)

var surface_y: float:
	get:
		return global_position.y + size.y * 0.5


func _enter_tree() -> void:
	zones.append(self)


func _exit_tree() -> void:
	zones.erase(self)


func contains(p: Vector3) -> bool:
	var l := p - global_position
	var h := size * 0.5
	return absf(l.x) <= h.x and absf(l.z) <= h.z and l.y <= h.y and l.y >= -h.y


static func zone_at(p: Vector3) -> WaterZone:
	for z in zones:
		if z.contains(p):
			return z
	return null


static func is_point_underwater(p: Vector3) -> bool:
	return zone_at(p) != null
