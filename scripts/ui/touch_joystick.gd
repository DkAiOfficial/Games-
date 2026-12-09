class_name TouchJoystick
extends Control
## Floating joystick: appears where the thumb touches inside its zone (left side of the screen).

var radius := 80.0
var rest_center := Vector2(170, 550)
var _center := Vector2.ZERO
var _knob := Vector2.ZERO
var _touch := -1


func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE


func accepts(p: Vector2) -> bool:
	return is_visible_in_tree() and get_global_rect().has_point(p)


func touch_down(index: int, p: Vector2) -> void:
	_touch = index
	_center = p - global_position
	_knob = Vector2.ZERO
	_update()


func touch_drag(_index: int, p: Vector2, _rel: Vector2) -> void:
	var d := (p - global_position) - _center
	if d.length() > radius:
		d = d.normalized() * radius
	_knob = d
	_update()


func touch_up(_index: int) -> void:
	_touch = -1
	_knob = Vector2.ZERO
	_update()


func _update() -> void:
	var v := _knob / radius
	InputHub.touch_move = Vector2(v.x, -v.y)
	queue_redraw()


func _draw() -> void:
	var active := _touch >= 0
	var c := _center if active else rest_center - global_position
	draw_circle(c, radius, Color(1, 1, 1, 0.14 if active else 0.08))
	draw_arc(c, radius, 0, TAU, 48, Color(1, 1, 1, 0.45 if active else 0.25), 3.0, true)
	draw_circle(c + _knob, radius * 0.42, Color(1, 1, 1, 0.55 if active else 0.3))
