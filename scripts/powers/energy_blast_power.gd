class_name EnergyBlastPower
extends PowerBase
## Energy Blast / Burn: raycast aim (aim assist + crosshair) + fast projectile.

@export var damage := 25.0
@export var burn_dps := 8.0
@export var burn_seconds := 4.0
@export var knockback := 10.0
@export var splash_radius := 2.5
@export var projectile_speed := 90.0
@export var max_range := 250.0
@export var assist_range := 60.0
@export var assist_cone := 20.0
## Optional custom projectile scene (root must extend EnergyProjectile). Empty = built-in placeholder.
@export var projectile_scene: PackedScene


func _init() -> void:
	action = &"blast"
	cooldown = 0.3


func _activate() -> bool:
	var origin := muzzle()
	var fwd := aim_forward()
	var target := Targeting.find_best(origin, fwd, assist_range, assist_cone, exclude_player(), _is_alive)
	var aim: Vector3 = Targeting.aim_point(target) if target else camera_rig.get_aim_point(max_range, exclude_player())
	var dir := (aim - origin).normalized()
	if dir.length() < 0.1:
		dir = fwd
	var s: Dictionary = form.stats() if form else FormController.STATS[0]
	var p: EnergyProjectile
	if projectile_scene:
		p = projectile_scene.instantiate() as EnergyProjectile
		FX.root().add_child(p)
		p.global_position = origin
		p.direction = dir
	else:
		p = EnergyProjectile.new()
		p.direction = dir
		p.color = s.blast_color
		FX.root().add_child(p)
		p.global_position = origin
	p.speed = projectile_speed
	p.max_range = max_range
	p.damage = damage * s.blast_damage
	p.burn_dps = burn_dps * s.blast_damage
	p.burn_seconds = burn_seconds
	p.knockback = knockback * s.blast_force
	p.splash_radius = splash_radius * s.blast_splash
	p.exclude = exclude_player()
	p.source = player
	player.face_towards(dir)
	FX.flash(origin, s.blast_color, 0.9, 0.1)
	return true


func _is_alive(t: Node3D) -> bool:
	var h := Health.find_on(t)
	return h == null or not h.is_dead
