class_name EnergyProjectile
extends Node3D
## Fast energy bolt. Sphere-casts every frame (no tunnelling), applies direct damage,
## burn DoT, knockback and splash. Hangs in mid-air during Global Time Stop.

var direction := Vector3.FORWARD
var speed := 90.0
var max_range := 250.0
var damage := 25.0
var burn_dps := 8.0
var burn_seconds := 4.0
var knockback := 10.0
var splash_radius := 2.5
var color := Color(0.35, 0.7, 1.0)
var hit_mask := 0b101  # World + Targets
var exclude: Array[RID] = []
var source: Node

var _travelled := 0.0
var _shape := SphereShape3D.new()
var _mesh: MeshInstance3D


static func spawn(at: Vector3, dir: Vector3) -> EnergyProjectile:
	var p := EnergyProjectile.new()
	p.direction = dir.normalized()
	FX.root().add_child(p)
	p.global_position = at
	return p


func _ready() -> void:
	_shape.radius = 0.25
	_mesh = MeshInstance3D.new()
	var s := SphereMesh.new()
	s.radius = 0.22
	s.height = 0.44
	_mesh.mesh = s
	_mesh.material_override = FX.glow_material(color.lightened(0.4))
	_mesh.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(_mesh)
	var halo := MeshInstance3D.new()
	var hs := SphereMesh.new()
	hs.radius = 0.45
	hs.height = 0.9
	halo.mesh = hs
	halo.material_override = FX.glow_material(color, 0.35)
	halo.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(halo)
	FX.create_trail(self, color)


func _physics_process(delta: float) -> void:
	if TimeManager.is_time_stopped:
		return # frozen in mid-air, resumes when time flows again
	var step := direction * speed * delta
	var space := get_world_3d().direct_space_state
	var q := PhysicsShapeQueryParameters3D.new()
	q.shape = _shape
	q.transform = Transform3D(Basis(), global_position)
	q.motion = step
	q.collision_mask = hit_mask
	q.exclude = exclude
	var res := space.cast_motion(q)
	if res.size() == 2 and res[1] < 1.0:
		var hit_pos := global_position + step * res[1]
		q.transform = Transform3D(Basis(), hit_pos)
		q.motion = Vector3.ZERO
		var info := space.get_rest_info(q)
		var collider: Object = instance_from_id(info.collider_id) if info.has("collider_id") else null
		_explode(hit_pos, collider as Node)
		return
	global_position += step
	_travelled += step.length()
	if _travelled >= max_range:
		queue_free()


func _explode(at: Vector3, direct: Node) -> void:
	var direct_root: Node = null
	if direct:
		var h := Health.find_on(direct)
		direct_root = h.get_parent() if h else direct
		if h:
			h.apply_damage(damage, source)
			if burn_seconds > 0.0 and direct_root is Node3D:
				BurnEffect.apply_to(direct_root, burn_dps, burn_seconds, source, color)
		Impact.knockback(direct, (direction + Vector3.UP * 0.35).normalized() * knockback)
	# splash
	if splash_radius > 0.0:
		var sq := PhysicsShapeQueryParameters3D.new()
		var sph := SphereShape3D.new()
		sph.radius = splash_radius
		sq.shape = sph
		sq.transform = Transform3D(Basis(), at)
		sq.collision_mask = 0b100
		sq.exclude = exclude
		var done := {}
		for r in get_world_3d().direct_space_state.intersect_shape(sq, 16):
			var c := r.collider as Node
			var h2 := Health.find_on(c)
			var key: Node = h2.get_parent() if h2 else c
			if key == direct_root or done.has(key):
				continue
			done[key] = true
			if h2:
				h2.apply_damage(damage * 0.4, source)
			var push := ((key as Node3D).global_position - at) if key is Node3D else direction
			Impact.knockback(c, (push.normalized() + Vector3.UP * 0.5).normalized() * knockback * 0.6)
	FX.explosion(at, color, 0.6)
	queue_free()
