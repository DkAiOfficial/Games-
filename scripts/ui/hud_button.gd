class_name HudButton
extends Control
## Multi-touch round button (driven by HUD touch router, not by mouse).
## mode PRESS: fires InputHub.press(action) on touch down.
## mode HOLD: InputHub.set_hold(action) while held.  BOTH: press + hold.

enum Mode { PRESS, HOLD, BOTH }

var text := ""
var action: StringName
var mode: Mode = Mode.PRESS
var radius := 48.0
var color := Color(0.2, 0.5, 1.0)
var cooldown_source: Object  # anything with get_cooldown_fraction()/get_cooldown_remaining()
var font_size := 15

var pressed := false
var _touch := -1


func _init(p_text := "", p_action: StringName = &"", p_mode: Mode = Mode.PRESS, p_radius := 48.0, p_color := Color(0.2, 0.5, 1.0)) -> void:
	text = p_text
	action = p_action
	mode = p_mode
	radius = p_radius
	color = p_color
	mouse_filter = Control.MOUSE_FILTER_IGNORE
	size = Vector2(radius * 2, radius * 2)


func place(center: Vector2) -> void:
	size = Vector2(radius * 2, radius * 2)
	position = center - size * 0.5


func center() -> Vector2:
	return global_position + size * 0.5


func accepts(p: Vector2) -> bool:
	return is_visible_in_tree() and p.distance_to(center()) <= radius * 1.15


func touch_down(index: int, _p: Vector2) -> void:
	_touch = index
	pressed = true
	if mode != Mode.HOLD:
		InputHub.press(action)
	if mode != Mode.PRESS:
		InputHub.set_hold(action, true)
	queue_redraw()


func touch_drag(_index: int, _p: Vector2, _rel: Vector2) -> void:
	pass


func touch_up(_index: int) -> void:
	_touch = -1
	pressed = false
	if mode != Mode.PRESS:
		InputHub.set_hold(action, false)
	queue_redraw()


func _notification(what: int) -> void:
	if what == NOTIFICATION_VISIBILITY_CHANGED and not is_visible_in_tree() and pressed:
		touch_up(_touch)


func _process(_d: float) -> void:
	if cooldown_source:
		queue_redraw()


func _draw() -> void:
	var c := size * 0.5
	var fill := Color(color.r, color.g, color.b, 0.75 if pressed else 0.38)
	draw_circle(c, radius, fill)
	draw_arc(c, radius - 1.5, 0, TAU, 48, Color(1, 1, 1, 0.75 if pressed else 0.45), 3.0, true)
	var frac := 0.0
	if cooldown_source and cooldown_source.has_method("get_cooldown_fraction"):
		frac = cooldown_source.get_cooldown_fraction()
	var font := ThemeDB.fallback_font
	if frac > 0.001:
		var pts := PackedVector2Array([c])
		var steps := 40
		for i in steps + 1:
			var a := -PI * 0.5 + TAU * frac * float(i) / steps
			pts.append(c + Vector2(cos(a), sin(a)) * (radius - 3))
		if pts.size() >= 3:
			draw_colored_polygon(pts, Color(0, 0, 0, 0.6))
		var rem: float = cooldown_source.get_cooldown_remaining()
		var t := ("%.1f" % rem) if rem < 10.0 else str(int(ceil(rem)))
		draw_string_outline(font, Vector2(0, c.y + 7), t, HORIZONTAL_ALIGNMENT_CENTER, size.x, 20, 4, Color.BLACK)
		draw_string(font, Vector2(0, c.y + 7), t, HORIZONTAL_ALIGNMENT_CENTER, size.x, 20, Color.WHITE)
		return
	var lines := text.split("\n")
	var lh := font_size + 2
	var y0 := c.y - (lines.size() - 1) * lh * 0.5 + font_size * 0.35
	for i in lines.size():
		var y := y0 + i * lh
		draw_string_outline(font, Vector2(0, y), lines[i], HORIZONTAL_ALIGNMENT_CENTER, size.x, font_size, 3, Color(0, 0, 0, 0.8))
		draw_string(font, Vector2(0, y), lines[i], HORIZONTAL_ALIGNMENT_CENTER, size.x, font_size, Color.WHITE)
