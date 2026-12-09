class_name FX
extends RefCounted
## Code-only placeholder VFX (no texture assets needed). Replace with real particle scenes later.

const MINIMAP_LAYER_BIT := 1 << 19

static var _soft_tex: GradientTexture2D
static var _mats := {}


static func root() -> Node:
	var tree := Engine.get_main_loop() as SceneTree
	return tree.current_scene if tree and tree.current_scene else (tree.root if tree else null)


static func soft_texture() -> GradientTexture2D:
	if _soft_tex == null:
		var g := Gradient.new()
		g.set_color(0, Color(1, 1, 1, 1))
		g.set_color(1, Color(1, 1, 1, 0))
		_soft_tex = GradientTexture2D.new()
		_soft_tex.gradient = g
		_soft_tex.fill = GradientTexture2D.FILL_RADIAL
		_soft_tex.fill_from = Vector2(0.5, 0.5)
		_soft_tex.fill_to = Vector2(0.5, 0.0)
		_soft_tex.width = 64
		_soft_tex.height = 64
	return _soft_tex


static func particle_material(additive := true) -> StandardMaterial3D:
	var key := "p_add" if additive else "p_alpha"
	if not _mats.has(key):
		var m := StandardMaterial3D.new()
		m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		m.billboard_mode = BaseMaterial3D.BILLBOARD_PARTICLES
		m.vertex_color_use_as_albedo = true
		m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD if additive else BaseMaterial3D.BLEND_MODE_MIX
		m.albedo_texture = soft_texture()
		m.no_depth_test = false
		_mats[key] = m
	return _mats[key]


static func glow_material(color: Color, alpha := 1.0) -> StandardMaterial3D:
	var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.albedo_color = Color(color.r, color.g, color.b, alpha)
	if alpha < 1.0:
		m.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		m.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	m.cull_mode = BaseMaterial3D.CULL_DISABLED
	return m


static func _fade_ramp(color: Color) -> Gradient:
	var g := Gradient.new()
	g.set_color(0, color)
	g.set_color(1, Color(color.r, color.g, color.b, 0.0))
	return g


static func _make_particles(color: Color, amount: int, life: float, size: float, additive := true) -> CPUParticles3D:
	var p := CPUParticles3D.new()
	p.amount = maxi(1, amount)
	p.lifetime = life
	var q := QuadMesh.new()
	q.size = Vector2(size, size)
	q.material = particle_material(additive)
	p.mesh = q
	p.color_ramp = _fade_ramp(color)
	p.emission_shape = CPUParticles3D.EMISSION_SHAPE_SPHERE
	p.emission_sphere_radius = 0.3
	p.direction = Vector3.UP
	p.spread = 180.0
	p.gravity = Vector3.ZERO
	p.scale_amount_min = 0.5
	p.scale_amount_max = 1.2
	return p


## One-shot burst of glowing particles.
static func burst(pos: Vector3, color: Color, amount := 24, speed := 6.0, size := 0.4, life := 0.6, gravity := 0.0, additive := true) -> void:
	var r := root()
	if r == null:
		return
	var p := _make_particles(color, amount, life, size, additive)
	p.one_shot = true
	p.explosiveness = 0.95
	p.initial_velocity_min = speed * 0.4
	p.initial_velocity_max = speed
	p.gravity = Vector3(0, -gravity, 0)
	p.damping_min = 1.0
	p.damping_max = 3.0
	r.add_child(p)
	p.global_position = pos
	p.emitting = true
	_free_later(p, life + 0.6)


static func flash(pos: Vector3, color: Color, size := 1.0, dur := 0.15) -> void:
	var r := root()
	if r == null:
		return
	var mi := MeshInstance3D.new()
	var s := SphereMesh.new()
	s.radius = 0.5
	s.height = 1.0
	s.radial_segments = 16
	s.rings = 8
	mi.mesh = s
	var m := glow_material(color, 0.85)
	mi.material_override = m
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	r.add_child(mi)
	mi.global_position = pos
	mi.scale = Vector3.ONE * size * 0.4
	var t := mi.create_tween().set_parallel(true)
	t.tween_property(mi, "scale", Vector3.ONE * size, dur)
	t.tween_property(m, "albedo_color:a", 0.0, dur)
	t.chain().tween_callback(mi.queue_free)


static func explosion(pos: Vector3, color := Color(1.0, 0.55, 0.15), scale := 1.0) -> void:
	flash(pos, Color(1, 0.85, 0.5), 3.0 * scale, 0.25)
	burst(pos, color, int(40 * scale), 12.0 * scale, 0.9 * scale, 0.8)
	burst(pos, Color(0.25, 0.25, 0.25, 0.8), int(20 * scale), 4.0 * scale, 1.6 * scale, 1.6, -1.5, false)
	burst(pos, Color(1, 0.8, 0.3), int(16 * scale), 16.0 * scale, 0.2, 0.9, 12.0)


static func ice_burst(pos: Vector3) -> void:
	burst(pos, Color(0.6, 0.9, 1.0), 30, 6.0, 0.35, 0.7, 6.0)
	flash(pos, Color(0.6, 0.9, 1.0), 2.0, 0.2)


static func transform_burst(pos: Vector3, color: Color) -> void:
	burst(pos, color, 60, 10.0, 0.5, 0.8)
	flash(pos, color, 4.0, 0.3)
	shockwave(pos, color, 6.0, 0.5)


static func shockwave(pos: Vector3, color: Color, radius := 8.0, dur := 0.6) -> void:
	var r := root()
	if r == null:
		return
	var mi := MeshInstance3D.new()
	var s := SphereMesh.new()
	s.radius = 1.0
	s.height = 2.0
	mi.mesh = s
	var m := glow_material(color, 0.35)
	mi.material_override = m
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	r.add_child(mi)
	mi.global_position = pos
	mi.scale = Vector3.ONE * 0.3
	var t := mi.create_tween().set_parallel(true)
	t.tween_property(mi, "scale", Vector3.ONE * radius, dur).set_ease(Tween.EASE_OUT).set_trans(Tween.TRANS_CUBIC)
	t.tween_property(m, "albedo_color:a", 0.0, dur)
	t.chain().tween_callback(mi.queue_free)


## Beam between two points (fades out).
static func line_flash(a: Vector3, b: Vector3, color: Color, width := 0.15, dur := 0.25) -> void:
	var r := root()
	if r == null or a.distance_to(b) < 0.01:
		return
	var mi := MeshInstance3D.new()
	var c := CylinderMesh.new()
	c.top_radius = width
	c.bottom_radius = width
	c.height = 1.0
	c.radial_segments = 8
	c.rings = 1
	mi.mesh = c
	var m := glow_material(color, 0.9)
	mi.material_override = m
	mi.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	r.add_child(mi)
	var mid := (a + b) * 0.5
	var dir := (b - a)
	var up := Vector3.UP if absf(dir.normalized().dot(Vector3.FORWARD)) > 0.99 else Vector3.FORWARD
	mi.global_transform = Transform3D(Basis.looking_at(dir, up), mid)
	mi.rotate_object_local(Vector3.RIGHT, PI * 0.5)
	mi.scale = Vector3(1, dir.length(), 1)
	var t := mi.create_tween().set_parallel(true)
	t.tween_property(m, "albedo_color:a", 0.0, dur)
	t.tween_property(mi, "scale:x", 0.1, dur)
	t.tween_property(mi, "scale:z", 0.1, dur)
	t.chain().tween_callback(mi.queue_free)


## Looping fire attached to `parent`. Caller frees it.
static func create_fire(parent: Node3D, size := 1.0, offset := Vector3(0, 1, 0)) -> CPUParticles3D:
	var p := _make_particles(Color(1.0, 0.5, 0.1, 0.9), int(26 * size), 0.7, 0.7 * size)
	p.emission_shape = CPUParticles3D.EMISSION_SHAPE_BOX
	p.emission_box_extents = Vector3(0.35, 0.6, 0.35) * size
	p.direction = Vector3.UP
	p.spread = 15.0
	p.initial_velocity_min = 1.0
	p.initial_velocity_max = 2.5
	p.gravity = Vector3(0, 2.5, 0)
	var g := Gradient.new()
	g.offsets = PackedFloat32Array([0.0, 0.4, 1.0])
	g.colors = PackedColorArray([Color(1.0, 0.85, 0.3, 1.0), Color(1.0, 0.35, 0.05, 0.8), Color(0.2, 0.2, 0.2, 0.0)])
	p.color_ramp = g
	parent.add_child(p)
	p.position = offset
	p.emitting = true
	return p


## Persistent screen-space-ish speed trail for projectiles.
static func create_trail(parent: Node3D, color: Color) -> CPUParticles3D:
	var p := _make_particles(color, 30, 0.25, 0.35)
	p.local_coords = false
	p.emission_sphere_radius = 0.1
	p.initial_velocity_min = 0.0
	p.initial_velocity_max = 0.3
	parent.add_child(p)
	p.emitting = true
	return p


static func _free_later(n: Node, seconds: float) -> void:
	var tree := Engine.get_main_loop() as SceneTree
	if tree:
		tree.create_timer(seconds, false).timeout.connect(func(): if is_instance_valid(n): n.queue_free())
