class_name HUD
extends CanvasLayer
## Mobile HUD, built in code. Also owns the multi-touch router:
## each new finger is assigned to the first control that accepts it
## (buttons > joystick > look area) and keeps it until release.

var player: PlayerController
var form: FormController
var camera_rig: ThirdPersonCamera
var blast: PowerBase
var freeze: PowerBase
var time_stop: PowerBase

var root_ctrl: Control
var joystick: TouchJoystick
var look_area: LookArea
var buttons := {}
var health_bar: HealthBar
var stars: WantedStars
var form_label: Label
var state_label: Label
var toast_label: Label
var ts_overlay: ColorRect
var ts_label: Label
var minimap_rect: TextureRect
var minimap_vp: SubViewport
var minimap_cam: Camera3D

var _routes := {}   # touch index -> control
var _toast_t := 0.0
var _frame := 0
var _safe := Rect2()


func setup(p: PlayerController, f: FormController, cam: ThirdPersonCamera, powers: Array) -> void:
	player = p
	form = f
	camera_rig = cam
	blast = powers[0]
	freeze = powers[1]
	time_stop = powers[2]
	layer = 10
	_build()
	get_viewport().size_changed.connect(_layout)
	_layout()
	form.form_changed.connect(_on_form_changed)
	form.failed.connect(show_toast)
	for pw in powers:
		pw.failed.connect(show_toast)
	player.state_changed.connect(func(_s): _refresh_state_buttons())
	player.get_node("Health").changed.connect(func(c, m): health_bar.value = c / m)
	TimeManager.time_stop_changed.connect(_on_time_stop)
	GameEvents.toast.connect(show_toast)
	_on_form_changed(form.current)
	_refresh_state_buttons()


func _label(font_size: int, color := Color.WHITE) -> Label:
	var l := Label.new()
	var ls := LabelSettings.new()
	ls.font_size = font_size
	ls.font_color = color
	ls.outline_size = 5
	ls.outline_color = Color(0, 0, 0, 0.85)
	l.label_settings = ls
	l.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return l


func _build() -> void:
	root_ctrl = Control.new()
	root_ctrl.mouse_filter = Control.MOUSE_FILTER_IGNORE
	root_ctrl.set_anchors_preset(Control.PRESET_FULL_RECT)
	add_child(root_ctrl)

	ts_overlay = ColorRect.new()
	ts_overlay.color = Color(0.45, 0.25, 0.9, 0.0)
	ts_overlay.mouse_filter = Control.MOUSE_FILTER_IGNORE
	ts_overlay.visible = false
	root_ctrl.add_child(ts_overlay)

	look_area = LookArea.new()
	root_ctrl.add_child(look_area)

	joystick = TouchJoystick.new()
	root_ctrl.add_child(joystick)

	var cross := Crosshair.new()
	cross.name = "Crosshair"
	root_ctrl.add_child(cross)

	health_bar = HealthBar.new()
	root_ctrl.add_child(health_bar)
	form_label = _label(20, Color(0.75, 0.88, 1.0))
	root_ctrl.add_child(form_label)
	state_label = _label(16, Color(0.9, 0.9, 0.9))
	root_ctrl.add_child(state_label)

	# minimap
	minimap_vp = SubViewport.new()
	minimap_vp.size = Vector2i(256, 256)
	minimap_vp.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	minimap_vp.msaa_3d = Viewport.MSAA_DISABLED
	add_child(minimap_vp)
	minimap_cam = Camera3D.new()
	minimap_cam.projection = Camera3D.PROJECTION_ORTHOGONAL
	minimap_cam.size = 140.0
	minimap_cam.near = 1.0
	minimap_cam.far = 400.0
	minimap_cam.cull_mask = 1 | FX.MINIMAP_LAYER_BIT
	minimap_vp.add_child(minimap_cam)
	var frame := MinimapFrame.new()
	root_ctrl.add_child(frame)
	minimap_rect = TextureRect.new()
	minimap_rect.texture = minimap_vp.get_texture()
	minimap_rect.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	minimap_rect.stretch_mode = TextureRect.STRETCH_SCALE
	minimap_rect.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var sh := Shader.new()
	sh.code = "shader_type canvas_item;\nvoid fragment(){ vec2 d = UV - vec2(0.5); float r = length(d); vec4 c = texture(TEXTURE, UV); c.a *= 1.0 - smoothstep(0.47, 0.5, r); COLOR = c; }"
	var smat := ShaderMaterial.new()
	smat.shader = sh
	minimap_rect.material = smat
	frame.add_child(minimap_rect)
	stars = WantedStars.new()
	root_ctrl.add_child(stars)

	ts_label = _label(34, Color(0.85, 0.75, 1.0))
	ts_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	ts_label.visible = false
	root_ctrl.add_child(ts_label)
	toast_label = _label(22, Color(1, 0.9, 0.5))
	toast_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	toast_label.modulate.a = 0.0
	root_ctrl.add_child(toast_label)

	_add_button("jump", HudButton.new("JUMP", &"jump", HudButton.Mode.BOTH, 62, Color(0.25, 0.55, 1.0)))
	_add_button("blast", HudButton.new("BLAST", &"blast", HudButton.Mode.PRESS, 50, Color(1.0, 0.45, 0.15)))
	_add_button("freeze", HudButton.new("FREEZE", &"freeze", HudButton.Mode.PRESS, 46, Color(0.35, 0.85, 1.0)))
	_add_button("fly", HudButton.new("FLY", &"fly_toggle", HudButton.Mode.PRESS, 40, Color(0.6, 0.6, 1.0)))
	_add_button("boost", HudButton.new("BOOST", &"boost", HudButton.Mode.HOLD, 40, Color(1.0, 0.85, 0.2)))
	_add_button("down", HudButton.new("DOWN", &"fly_down", HudButton.Mode.HOLD, 38, Color(0.5, 0.5, 0.6)))
	_add_button("time_stop", HudButton.new("TIME\nSTOP", &"time_stop", HudButton.Mode.PRESS, 42, Color(0.6, 0.35, 1.0)))
	_add_button("robot", HudButton.new("ROBOT", &"transform", HudButton.Mode.PRESS, 42, Color(0.9, 0.3, 0.3)))
	buttons.blast.cooldown_source = blast
	buttons.freeze.cooldown_source = freeze
	buttons.time_stop.cooldown_source = time_stop
	buttons.robot.cooldown_source = form


func _add_button(key: String, b: HudButton) -> void:
	buttons[key] = b
	root_ctrl.add_child(b)


func _layout() -> void:
	var vs := get_viewport().get_visible_rect().size
	var W := vs.x
	var H := vs.y
	_safe = _compute_safe(vs)
	var L := _safe.position.x + 18.0
	var R := W - (vs.x - _safe.end.x) - 18.0
	var T := _safe.position.y + 14.0
	var Bm := H - (vs.y - _safe.end.y) - 10.0
	ts_overlay.size = vs
	look_area.size = vs
	joystick.position = Vector2(0, H * 0.3)
	joystick.size = Vector2(W * 0.42, H * 0.7)
	joystick.rest_center = Vector2(L + 150, Bm - 150)
	joystick.queue_redraw()
	(root_ctrl.get_node("Crosshair") as Control).position = vs * 0.5 - Vector2(12, 12)
	health_bar.position = Vector2(L, T)
	form_label.position = Vector2(L, T + 28)
	state_label.position = Vector2(L, T + 56)
	var mm := 190.0
	var frame := minimap_rect.get_parent() as Control
	frame.position = Vector2(R - mm, T)
	frame.size = Vector2(mm, mm)
	minimap_rect.position = Vector2(5, 5)
	minimap_rect.size = Vector2(mm - 10, mm - 10)
	stars.position = Vector2(R - mm + 10, T + mm + 6)
	ts_label.position = Vector2(W * 0.5 - 200, T + 10)
	ts_label.size = Vector2(400, 50)
	toast_label.position = Vector2(W * 0.5 - 300, H * 0.62)
	toast_label.size = Vector2(600, 40)
	buttons.jump.place(Vector2(R - 87, Bm - 87))
	buttons.blast.place(Vector2(R - 227, Bm - 62))
	buttons.freeze.place(Vector2(R - 197, Bm - 197))
	buttons.fly.place(Vector2(R - 72, Bm - 232))
	buttons.boost.place(Vector2(R - 342, Bm - 52))
	buttons.down.place(Vector2(R - 342, Bm - 152))
	buttons.time_stop.place(Vector2(R - 72, Bm - 352))
	buttons.robot.place(Vector2(R - 182, Bm - 327))


func _compute_safe(vs: Vector2) -> Rect2:
	var full := Rect2(Vector2.ZERO, vs)
	if not OS.has_feature("mobile"):
		return full
	var ws := Vector2(DisplayServer.window_get_size())
	var sa := DisplayServer.get_display_safe_area()
	if ws.x <= 0 or sa.size.x <= 0:
		return full
	var k := vs / ws
	return Rect2(Vector2(sa.position) * k, Vector2(sa.size) * k).intersection(full)


# ---------------- touch router ----------------
func _input(event: InputEvent) -> void:
	if event is InputEventScreenTouch:
		var e := event as InputEventScreenTouch
		if e.pressed:
			var ctrl := _pick(e.position)
			if ctrl:
				_routes[e.index] = ctrl
				ctrl.touch_down(e.index, e.position)
		elif _routes.has(e.index):
			_routes[e.index].touch_up(e.index)
			_routes.erase(e.index)
	elif event is InputEventScreenDrag:
		var d := event as InputEventScreenDrag
		if _routes.has(d.index):
			_routes[d.index].touch_drag(d.index, d.position, d.relative)


func _pick(p: Vector2) -> Control:
	for k in ["jump", "blast", "freeze", "fly", "boost", "down", "time_stop", "robot"]:
		var b: HudButton = buttons[k]
		if b.accepts(p):
			return b
	if joystick.accepts(p):
		return joystick
	return look_area


# ---------------- updates ----------------
func _process(delta: float) -> void:
	_frame += 1
	if player == null:
		return
	state_label.text = "%s   %d km/h" % [player.state_name(), int(player.get_speed() * 3.6)]
	# minimap follows player, rotates with camera
	var p := player.global_position
	minimap_cam.global_transform = Transform3D(Basis.from_euler(Vector3(-PI * 0.5, deg_to_rad(camera_rig.yaw), 0)), Vector3(p.x, 200, p.z))
	if TimeManager.is_time_stopped:
		var r := TimeManager.remaining
		ts_label.text = "TIME STOP  %.1fs" % maxf(r, 0.0)
		var a := 0.16
		if r < 2.0:
			a = 0.08 + 0.1 * absf(sin(r * 10.0))
		ts_overlay.color.a = a
	if _toast_t > 0.0:
		_toast_t -= delta
		toast_label.modulate.a = clampf(_toast_t / 0.4, 0.0, 1.0)


func _on_time_stop(on: bool) -> void:
	ts_overlay.visible = on
	ts_label.visible = on
	ts_overlay.color.a = 0.16


func _on_form_changed(f: int) -> void:
	form_label.text = FormController.STATS[f].name
	buttons.robot.text = "HERO" if f == FormController.Form.ROBOT else "ROBOT"
	buttons.robot.queue_redraw()


func _refresh_state_buttons() -> void:
	var s := player.state
	buttons.down.visible = s != PlayerController.State.GROUND
	buttons.jump.text = "UP" if s == PlayerController.State.FLIGHT else ("SWIM\nUP" if s == PlayerController.State.SWIM else "JUMP")
	buttons.fly.text = "LAND" if s == PlayerController.State.FLIGHT else "FLY"
	buttons.jump.queue_redraw()
	buttons.fly.queue_redraw()


func show_toast(text: String) -> void:
	toast_label.text = text
	_toast_t = 1.8
	toast_label.modulate.a = 1.0


# ---------------- small widgets ----------------
class HealthBar extends Control:
	var value := 1.0:
		set(v):
			value = clampf(v, 0.0, 1.0)
			queue_redraw()

	func _init() -> void:
		mouse_filter = Control.MOUSE_FILTER_IGNORE
		size = Vector2(260, 22)

	func _draw() -> void:
		draw_rect(Rect2(Vector2.ZERO, size), Color(0, 0, 0, 0.55))
		var c := Color(0.2, 0.85, 0.35).lerp(Color(0.95, 0.2, 0.15), 1.0 - value)
		draw_rect(Rect2(Vector2(3, 3), Vector2((size.x - 6) * value, size.y - 6)), c)
		draw_rect(Rect2(Vector2.ZERO, size), Color(1, 1, 1, 0.6), false, 2.0)


class WantedStars extends Control:
	var level := 0

	func _init() -> void:
		mouse_filter = Control.MOUSE_FILTER_IGNORE
		size = Vector2(170, 32)

	func _draw() -> void:
		for i in 5:
			var c := Vector2(16 + i * 34, 16)
			var pts := PackedVector2Array()
			for k in 10:
				var r := 14.0 if k % 2 == 0 else 6.0
				var a := -PI * 0.5 + k * PI / 5.0
				pts.append(c + Vector2(cos(a), sin(a)) * r)
			var on := i < level
			draw_colored_polygon(pts, Color(1, 0.85, 0.2, 0.95) if on else Color(0, 0, 0, 0.45))
			pts.append(pts[0])
			draw_polyline(pts, Color(1, 1, 1, 0.6), 1.5, true)


class Crosshair extends Control:
	func _init() -> void:
		mouse_filter = Control.MOUSE_FILTER_IGNORE
		size = Vector2(24, 24)

	func _draw() -> void:
		var c := size * 0.5
		draw_arc(c, 9, 0, TAU, 24, Color(1, 1, 1, 0.8), 2.0, true)
		draw_circle(c, 2.0, Color(1, 1, 1, 0.9))


class MinimapFrame extends Control:
	func _init() -> void:
		mouse_filter = Control.MOUSE_FILTER_IGNORE

	func _draw() -> void:
		var c := size * 0.5
		draw_circle(c, c.x, Color(0, 0, 0, 0.5))
		draw_arc(c, c.x - 2, 0, TAU, 64, Color(1, 1, 1, 0.7), 3.0, true)
		draw_string(ThemeDB.fallback_font, Vector2(0, 16), "N", HORIZONTAL_ALIGNMENT_CENTER, size.x, 14, Color(1, 1, 1, 0.0))
