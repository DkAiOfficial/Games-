extends Node3D
## Phase 1 + 2 test scene builder (runs at startup, everything is generated in code).
## PREFAB SLOTS: assign your own .tscn models in the Inspector of the Main node.
## Empty slot = coloured primitive placeholder.

@export_group("Prefab Slots - Player")
@export var player_human_scene: PackedScene
@export var player_robot_scene: PackedScene
@export_group("Prefab Slots - Future phases (3/4)")
@export var pedestrian_scene: PackedScene
@export var traffic_car_scene: PackedScene
@export var police_car_scene: PackedScene
@export var police_officer_scene: PackedScene
@export var swat_van_scene: PackedScene
@export var drone_scene: PackedScene
@export var heli_scene: PackedScene

@export_group("World")
@export var world_seed := 1337
@export var spawn_point := Vector3(0, 0.1, 0)

const L_WORLD := 1
const L_PLAYER := 2
const L_TARGETS := 4

var player: PlayerController
var camera_rig: ThirdPersonCamera
var form: FormController
var hud: HUD
var _mats := {}
var _rng := RandomNumberGenerator.new()


func _ready() -> void:
	_rng.seed = world_seed
	_build_environment()
	_build_world()
	_build_player()
	_build_test_targets()
	_build_hud()
	print("[MafiaHero] Phase 1 + 2 test scene ready.")
	if "--smoke" in OS.get_cmdline_user_args():
		var t: Node = load("res://tests/smoke_test.gd").new()
		t.name = "SmokeTest"
		add_child(t)


# =====================================================================
# helpers
# =====================================================================
func mat(color: Color, rough := 0.85, metal := 0.0, emission := 0.0) -> StandardMaterial3D:
	var key := "%s_%.2f_%.2f_%.2f" % [color.to_html(), rough, metal, emission]
	if not _mats.has(key):
		var m := StandardMaterial3D.new()
		m.albedo_color = color
		m.roughness = rough
		m.metallic = metal
		if emission > 0.0:
			m.emission_enabled = true
			m.emission = color
			m.emission_energy_multiplier = emission
		_mats[key] = m
	return _mats[key]


func mesh_box(parent: Node3D, size: Vector3, pos: Vector3, m: Material, node_name := "Box") -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	var b := BoxMesh.new()
	b.size = size
	mi.mesh = b
	mi.material_override = m
	mi.position = pos
	mi.name = node_name
	parent.add_child(mi)
	return mi


func mesh_of(parent: Node3D, mesh: Mesh, pos: Vector3, m: Material, node_name := "Part") -> MeshInstance3D:
	var mi := MeshInstance3D.new()
	mi.mesh = mesh
	mi.material_override = m
	mi.position = pos
	mi.name = node_name
	parent.add_child(mi)
	return mi


func static_box(size: Vector3, pos: Vector3, m: Material, node_name := "Static", rot := Vector3.ZERO) -> StaticBody3D:
	var sb := StaticBody3D.new()
	sb.name = node_name
	sb.collision_layer = L_WORLD
	sb.collision_mask = 0
	sb.position = pos
	sb.rotation = rot
	var cs := CollisionShape3D.new()
	var bs := BoxShape3D.new()
	bs.size = size
	cs.shape = bs
	sb.add_child(cs)
	mesh_box(sb, size, Vector3.ZERO, m, "Mesh")
	add_child(sb)
	return sb


func capsule(radius: float, height: float) -> CapsuleMesh:
	var c := CapsuleMesh.new()
	c.radius = radius
	c.height = height
	return c


func sphere(radius: float) -> SphereMesh:
	var s := SphereMesh.new()
	s.radius = radius
	s.height = radius * 2.0
	return s


func cylinder(radius: float, height: float) -> CylinderMesh:
	var c := CylinderMesh.new()
	c.top_radius = radius
	c.bottom_radius = radius
	c.height = height
	return c


# =====================================================================
# environment + world
# =====================================================================
func _build_environment() -> void:
	var sun := DirectionalLight3D.new()
	sun.name = "Sun"
	sun.rotation_degrees = Vector3(-52, -35, 0)
	sun.light_energy = 1.0
	sun.shadow_enabled = true
	sun.directional_shadow_max_distance = 90.0
	add_child(sun)
	var env := Environment.new()
	env.background_mode = Environment.BG_SKY
	var sky := Sky.new()
	var psm := ProceduralSkyMaterial.new()
	psm.sky_top_color = Color(0.25, 0.45, 0.8)
	psm.sky_horizon_color = Color(0.75, 0.8, 0.88)
	psm.ground_horizon_color = Color(0.6, 0.62, 0.66)
	psm.ground_bottom_color = Color(0.2, 0.2, 0.22)
	sky.sky_material = psm
	env.sky = sky
	env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color = Color(0.55, 0.6, 0.7)
	env.ambient_light_energy = 0.55
	env.reflected_light_source = Environment.REFLECTION_SOURCE_DISABLED
	env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
	env.tonemap_exposure = 0.95
	env.fog_enabled = true
	env.fog_light_color = Color(0.7, 0.76, 0.85)
	env.fog_density = 0.0012
	env.fog_sky_affect = 0.0
	var we := WorldEnvironment.new()
	we.environment = env
	add_child(we)


func _build_world() -> void:
	var ground := mat(Color(0.26, 0.29, 0.25))
	var road := mat(Color(0.12, 0.12, 0.13), 0.9)
	var line := mat(Color(0.9, 0.85, 0.4), 0.6)
	# ground split by a river (x 40..60), river bed at y = -6
	static_box(Vector3(340, 1, 600), Vector3(-130, -0.5, 0), ground, "Ground_West")
	static_box(Vector3(240, 1, 600), Vector3(180, -0.5, 0), ground, "Ground_East")
	static_box(Vector3(20, 1, 600), Vector3(50, -6.5, 0), mat(Color(0.35, 0.3, 0.22)), "RiverBed")
	# water
	var wz := WaterZone.new()
	wz.name = "River_WaterZone"
	wz.size = Vector3(20, 5.5, 600)
	wz.position = Vector3(50, -3.25, 0)
	add_child(wz)
	var wm := StandardMaterial3D.new()
	wm.albedo_color = Color(0.12, 0.35, 0.55, 0.72)
	wm.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	wm.roughness = 0.08
	wm.metallic = 0.3
	var plane := PlaneMesh.new()
	plane.size = Vector2(20, 600)
	var water := mesh_of(self, plane, Vector3(50, -0.5, 0), wm, "Water_Surface")
	water.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	# bridges
	for z in [0.0, -132.0, 132.0]:
		static_box(Vector3(26, 0.6, 9), Vector3(50, 0.0, z), mat(Color(0.5, 0.48, 0.45)), "Bridge")
		for side in [-1.0, 1.0]:
			static_box(Vector3(26, 1.0, 0.3), Vector3(50, 0.8, z + side * 4.3), mat(Color(0.7, 0.7, 0.72)), "Rail")
	# roads every 44 m
	var road_root := Node3D.new()
	road_root.name = "Roads"
	add_child(road_root)
	for i in range(-6, 7):
		var c := i * 44.0 - 22.0
		mesh_box(road_root, Vector3(12, 0.04, 600), Vector3(c, 0.02, 0), road, "RoadNS")
		mesh_box(road_root, Vector3(600, 0.04, 12), Vector3(0, 0.025, c), road, "RoadEW")
		mesh_box(road_root, Vector3(0.25, 0.05, 600), Vector3(c, 0.03, 0), line, "Line")
	# ramps for flight / jump testing
	static_box(Vector3(6, 0.5, 14), Vector3(-24, 1.6, 8), mat(Color(0.8, 0.5, 0.2)), "Ramp", Vector3(deg_to_rad(14), 0, 0))
	static_box(Vector3(8, 6, 8), Vector3(-24, 3, 20), mat(Color(0.55, 0.55, 0.6)), "Platform")
	# buildings
	var palette := [Color(0.48, 0.5, 0.54), Color(0.55, 0.47, 0.4), Color(0.34, 0.38, 0.45),
		Color(0.6, 0.57, 0.5), Color(0.3, 0.31, 0.35), Color(0.5, 0.35, 0.3)]
	var win := mat(Color(0.25, 0.38, 0.52), 0.2, 0.3)
	for gx in range(-6, 7):
		for gz in range(-6, 7):
			var cx := gx * 44.0
			var cz := gz * 44.0
			if absf(cx - 50.0) < 34.0:
				continue # river
			if absf(cx) < 40.0 and cz > -70.0 and cz < 30.0:
				continue # test plaza
			var w := _rng.randf_range(18, 30)
			var d := _rng.randf_range(18, 30)
			var h := _rng.randf_range(10, 52) if absf(cx) + absf(cz) > 100 else _rng.randf_range(8, 22)
			var col: Color = palette[_rng.randi() % palette.size()]
			var b := static_box(Vector3(w, h, d), Vector3(cx, h * 0.5, cz), mat(col), "Building")
			# window bands (visual only)
			var bands := int(h / 4.0)
			for k in range(1, bands):
				mesh_box(b, Vector3(w + 0.1, 1.2, d + 0.1), Vector3(0, -h * 0.5 + k * 4.0, 0), win, "Windows")
			mesh_box(b, Vector3(w * 0.4, 2.5, d * 0.4), Vector3(0, h * 0.5 + 1.25, 0), mat(col.darkened(0.2)), "Roof")


# =====================================================================
# player
# =====================================================================
func _build_player() -> void:
	player = PlayerController.new()
	player.name = "Player"
	player.collision_layer = L_PLAYER
	player.collision_mask = L_WORLD | L_TARGETS
	player.position = spawn_point
	player.add_to_group("player")
	var cs := CollisionShape3D.new()
	cs.name = "Collision"
	var cap := CapsuleShape3D.new()
	cap.radius = 0.4
	cap.height = 2.0
	cs.shape = cap
	cs.position = Vector3(0, 1, 0)
	player.add_child(cs)
	var vr := Node3D.new()
	vr.name = "VisualRoot"
	player.add_child(vr)
	player.visual_root = vr
	var human := _slot_or(player_human_scene, "PlayerHuman", vr, _make_human_placeholder)
	var robot := _slot_or(player_robot_scene, "PlayerRobot", vr, _make_robot_placeholder)
	robot.visible = false
	var hp := Health.new()
	hp.name = "Health"
	hp.max_health = 200.0
	player.add_child(hp)
	add_child(player)

	camera_rig = ThirdPersonCamera.new()
	camera_rig.name = "CameraRig"
	camera_rig.target = player
	add_child(camera_rig)
	player.camera_rig = camera_rig

	form = FormController.new()
	form.name = "FormController"
	form.player = player
	form.human_visual = human
	form.robot_visual = robot
	form.collision = cs
	form.camera_rig = camera_rig
	form.health = hp
	player.add_child(form)
	form.setup()

	var powers := Node.new()
	powers.name = "Powers"
	player.add_child(powers)
	for pw in [EnergyBlastPower.new(), FreezePower.new(), TimeStopPower.new()]:
		pw.player = player
		pw.form = form
		pw.camera_rig = camera_rig
		powers.add_child(pw)
	MinimapIcon.attach(player, Color(0.3, 0.75, 1.0), 10.0, true, vr)


func _slot_or(scene: PackedScene, node_name: String, parent: Node3D, fallback: Callable) -> Node3D:
	var holder := Node3D.new()
	holder.name = node_name
	parent.add_child(holder)
	if scene:
		holder.add_child(scene.instantiate())
	else:
		fallback.call(holder)
	return holder


func _make_human_placeholder(h: Node3D) -> void:
	var suit := mat(Color(0.08, 0.08, 0.11), 0.5)
	var skin := mat(Color(0.85, 0.66, 0.52), 0.7)
	var red := mat(Color(0.78, 0.06, 0.15), 0.6)
	var glow := mat(Color(0.3, 0.75, 1.0), 0.3, 0.0, 2.5)
	mesh_of(h, capsule(0.36, 1.55), Vector3(0, 0.95, 0), suit, "Body")
	mesh_of(h, sphere(0.23), Vector3(0, 1.8, 0), skin, "Head")
	mesh_box(h, Vector3(0.34, 0.08, 0.08), Vector3(0, 1.84, -0.2), glow, "Visor")
	mesh_box(h, Vector3(0.12, 0.42, 0.05), Vector3(0, 1.4, -0.36), red, "Tie")
	var cape := mesh_box(h, Vector3(0.55, 0.95, 0.04), Vector3(0, 1.2, 0.4), red, "Cape")
	cape.rotation_degrees = Vector3(10, 0, 0)
	mesh_box(h, Vector3(0.5, 0.14, 0.5), Vector3(0, 1.0, 0), mat(Color(0.35, 0.25, 0.12), 0.5, 0.3), "Belt")
	mesh_box(h, Vector3(0.74, 0.06, 0.74), Vector3(0, 2.02, 0), suit, "HatBrim")
	mesh_of(h, cylinder(0.22, 0.22), Vector3(0, 2.14, 0), suit, "HatTop")


func _make_robot_placeholder(r: Node3D) -> void:
	var metal := mat(Color(0.42, 0.44, 0.48), 0.35, 0.8)
	var dark := mat(Color(0.18, 0.19, 0.22), 0.5, 0.6)
	var glow := mat(Color(1.0, 0.5, 0.1), 0.3, 0.0, 3.0)
	for sx in [-1.0, 1.0]:
		mesh_box(r, Vector3(0.48, 1.3, 0.55), Vector3(0.38 * sx, 0.65, 0), dark, "Leg")
		mesh_box(r, Vector3(0.38, 1.35, 0.42), Vector3(1.0 * sx, 1.85, 0), metal, "Arm")
		mesh_box(r, Vector3(0.6, 0.35, 0.65), Vector3(0.95 * sx, 2.55, 0), dark, "Shoulder")
	mesh_box(r, Vector3(1.55, 1.25, 0.95), Vector3(0, 1.95, 0), metal, "Torso")
	mesh_box(r, Vector3(0.6, 0.3, 0.1), Vector3(0, 2.05, -0.5), glow, "Core")
	mesh_box(r, Vector3(0.62, 0.52, 0.58), Vector3(0, 2.86, 0), dark, "Head")
	mesh_box(r, Vector3(0.46, 0.1, 0.06), Vector3(0, 2.92, -0.3), glow, "Eyes")


# =====================================================================
# Phase 2 test targets
# =====================================================================
func _target_common(body: Node3D, hp: float, aim: Vector3) -> void:
	var h := Health.new()
	h.name = "Health"
	h.max_health = hp
	body.add_child(h)
	var f := Freezable.new()
	f.name = "Freezable"
	body.add_child(f)
	body.add_to_group("targetable")
	body.set_meta("aim_offset", aim)


func _build_test_targets() -> void:
	var targets := Node3D.new()
	targets.name = "Phase2_TestTargets"
	add_child(targets)
	# dummies
	for i in 3:
		var d := TestDummy.new()
		d.name = "TestDummy_%d" % i
		d.collision_layer = L_TARGETS
		d.collision_mask = L_WORLD
		d.patrol_distance = 4.0
		d.position = Vector3(-8 + i * 8, 0.1, -18 - (i % 2) * 4)
		var cs := CollisionShape3D.new()
		var cap := CapsuleShape3D.new()
		cap.radius = 0.38
		cap.height = 1.8
		cs.shape = cap
		cs.position = Vector3(0, 0.9, 0)
		d.add_child(cs)
		var v := Node3D.new()
		v.name = "Visual"
		d.add_child(v)
		mesh_of(v, capsule(0.38, 1.8), Vector3(0, 0.9, 0), mat(Color(0.9, 0.45, 0.15)), "Body")
		mesh_box(v, Vector3(0.4, 0.1, 0.1), Vector3(0, 1.55, -0.34), mat(Color(0.1, 0.1, 0.1)), "Eyes")
		_target_common(d, 100.0, Vector3(0, 1.0, 0))
		targets.add_child(d)
		MinimapIcon.attach(d, Color(1, 0.25, 0.2), 5.0)
	# car
	var car := TestVehicle.new()
	car.name = "TestCar_Placeholder"
	car.mode = TestVehicle.Mode.CAR
	car.collision_layer = L_TARGETS
	car.collision_mask = 0
	car.position = Vector3(0, 0, -42)
	var ccs := CollisionShape3D.new()
	var cb := BoxShape3D.new()
	cb.size = Vector3(2.1, 1.6, 4.3)
	ccs.shape = cb
	ccs.position = Vector3(0, 0.8, 0)
	car.add_child(ccs)
	var paint := mat(Color(0.15, 0.35, 0.8), 0.3, 0.5)
	mesh_box(car, Vector3(2.0, 0.7, 4.2), Vector3(0, 0.65, 0), paint, "Body")
	mesh_box(car, Vector3(1.8, 0.6, 2.1), Vector3(0, 1.3, 0.25), mat(Color(0.1, 0.12, 0.15), 0.1, 0.6), "Cabin")
	for wx in [-1.0, 1.0]:
		for wz in [-1.35, 1.35]:
			var wheel := mesh_of(car, cylinder(0.38, 0.3), Vector3(wx, 0.38, wz), mat(Color(0.05, 0.05, 0.05)), "Wheel")
			wheel.rotation_degrees = Vector3(0, 0, 90)
	mesh_box(car, Vector3(1.6, 0.15, 0.05), Vector3(0, 0.75, -2.11), mat(Color(1, 1, 0.8), 0.3, 0.0, 2.0), "Headlights")
	_target_common(car, 150.0, Vector3(0, 1.0, 0))
	targets.add_child(car)
	MinimapIcon.attach(car, Color(1, 0.25, 0.2), 6.0)
	# drone
	var drone := TestVehicle.new()
	drone.name = "TestDrone_Placeholder"
	drone.mode = TestVehicle.Mode.DRONE
	drone.collision_layer = L_TARGETS
	drone.collision_mask = 0
	drone.position = Vector3(16, 9, -30)
	var dcs := CollisionShape3D.new()
	var db := BoxShape3D.new()
	db.size = Vector3(1.8, 0.6, 1.8)
	dcs.shape = db
	drone.add_child(dcs)
	mesh_box(drone, Vector3(0.8, 0.3, 0.8), Vector3.ZERO, mat(Color(0.2, 0.2, 0.22), 0.4, 0.6), "Body")
	mesh_box(drone, Vector3(0.3, 0.08, 0.05), Vector3(0, 0, -0.41), mat(Color(1, 0.1, 0.1), 0.3, 0.0, 3.0), "Eye")
	for rx in [-0.6, 0.6]:
		for rz in [-0.6, 0.6]:
			mesh_box(drone, Vector3(0.08, 0.06, 0.85), Vector3(rx * 0.5, 0.05, rz * 0.5), mat(Color(0.3, 0.3, 0.3)), "Arm").rotation_degrees = Vector3(0, 45 if rx * rz > 0 else -45, 0)
			var rotor := mesh_of(drone, cylinder(0.36, 0.03), Vector3(rx, 0.15, rz), mat(Color(0.7, 0.7, 0.75), 0.3, 0.3), "Rotor")
			mesh_box(rotor, Vector3(0.7, 0.02, 0.08), Vector3.ZERO, mat(Color(0.1, 0.1, 0.1)), "Blade")
			drone.rotors.append(rotor)
	_target_common(drone, 60.0, Vector3.ZERO)
	targets.add_child(drone)
	MinimapIcon.attach(drone, Color(1, 0.25, 0.2), 5.0)
	# crates (pyramid of 6)
	var crate_mat := mat(Color(0.6, 0.42, 0.25))
	var idx := 0
	for row in 3:
		for k in 3 - row:
			var c := DestructibleProp.new()
			c.name = "Crate_%d" % idx
			idx += 1
			c.collision_layer = L_TARGETS
			c.collision_mask = L_WORLD | L_PLAYER | L_TARGETS
			c.mass = 15.0
			c.position = Vector3(-20 + (k - (2 - row) * 0.5) * 1.3, 0.6 + row * 1.2, -10)
			var ks := CollisionShape3D.new()
			var kb := BoxShape3D.new()
			kb.size = Vector3(1.2, 1.2, 1.2)
			ks.shape = kb
			c.add_child(ks)
			mesh_box(c, Vector3(1.2, 1.2, 1.2), Vector3.ZERO, crate_mat, "Mesh")
			mesh_box(c, Vector3(1.24, 0.15, 1.24), Vector3(0, 0.4, 0), mat(Color(0.4, 0.27, 0.15)), "Band")
			_target_common(c, 40.0, Vector3.ZERO)
			targets.add_child(c)
			MinimapIcon.attach(c, Color(1, 0.6, 0.2), 2.5)


func _build_hud() -> void:
	hud = HUD.new()
	hud.name = "HUD"
	add_child(hud)
	var pw := player.get_node("Powers")
	hud.setup(player, form, camera_rig, [pw.get_child(0), pw.get_child(1), pw.get_child(2)])
