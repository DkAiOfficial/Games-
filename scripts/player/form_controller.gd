class_name FormController
extends Node
## Superhero <-> Heavy Robot transformation.
## Swaps the visual (PlayerHuman / PlayerRobot slots), resizes the capsule and applies a stats profile.

signal form_changed(form: int)
signal failed(reason: String)

enum Form { SUPERHERO, ROBOT }

const STATS := {
	Form.SUPERHERO: {
		"name": "MAFIA HERO", "height": 2.0, "radius": 0.4, "speed": 1.0, "gravity": 1.0, "jump": 1.0,
		"flight": 1.0, "supersonic": true, "swim": true, "push": 2.0, "resist": 0.0,
		"blast_damage": 1.0, "blast_force": 1.0, "blast_splash": 1.0, "blast_color": Color(0.35, 0.7, 1.0),
		"cam_distance": 1.0, "cam_pivot": 1.6,
	},
	Form.ROBOT: {
		"name": "HEAVY ROBOT", "height": 3.2, "radius": 0.75, "speed": 0.75, "gravity": 1.6, "jump": 0.55,
		"flight": 0.6, "supersonic": false, "swim": false, "push": 12.0, "resist": 0.7,
		"blast_damage": 1.6, "blast_force": 2.0, "blast_splash": 1.6, "blast_color": Color(1.0, 0.45, 0.1),
		"cam_distance": 1.5, "cam_pivot": 2.6,
	},
}

@export var cooldown := 1.5
@export var transition_time := 0.6

var player: PlayerController
var human_visual: Node3D
var robot_visual: Node3D
var collision: CollisionShape3D
var camera_rig: ThirdPersonCamera
var health: Health

var current: int = Form.SUPERHERO
var is_transitioning := false
var _cd_left := 0.0


func _ready() -> void:
	InputHub.action_pressed.connect(_on_action)


func _on_action(a: StringName) -> void:
	if a == &"transform":
		toggle()


func setup() -> void:
	_apply(current)


func stats() -> Dictionary:
	return STATS[current]


func toggle() -> void:
	if is_transitioning or player.input_locked:
		return
	if _cd_left > 0.0:
		failed.emit("Transform cooldown")
		return
	var next := Form.ROBOT if current == Form.SUPERHERO else Form.SUPERHERO
	if next == Form.ROBOT and not _has_headroom():
		failed.emit("Robot ke liye jagah kam hai")
		return
	_transition(next)


func _has_headroom() -> bool:
	var s: Dictionary = STATS[Form.ROBOT]
	var cap := CapsuleShape3D.new()
	cap.radius = s.radius
	cap.height = s.height
	var q := PhysicsShapeQueryParameters3D.new()
	q.shape = cap
	q.transform = Transform3D(Basis(), player.global_position + Vector3.UP * (s.height * 0.5 + 0.05))
	q.collision_mask = 1
	q.exclude = [player.get_rid()]
	return player.get_world_3d().direct_space_state.intersect_shape(q, 1).is_empty()


func _transition(next: int) -> void:
	is_transitioning = true
	player.input_locked = true
	var vr := player.visual_root
	var color: Color = STATS[next].blast_color
	var t := vr.create_tween()
	t.tween_property(vr, "scale", Vector3(0.15, 0.15, 0.15), transition_time * 0.4).set_trans(Tween.TRANS_BACK).set_ease(Tween.EASE_IN)
	t.tween_callback(func():
		_apply(next)
		FX.transform_burst(player.global_position + Vector3.UP * STATS[next].height * 0.5, color)
		if camera_rig:
			camera_rig.add_shake(0.25 if next == Form.ROBOT else 0.1)
	)
	t.tween_property(vr, "scale", Vector3.ONE, transition_time * 0.6).set_trans(Tween.TRANS_ELASTIC).set_ease(Tween.EASE_OUT)
	t.tween_callback(func():
		is_transitioning = false
		player.input_locked = false
		_cd_left = cooldown
	)


func _apply(form: int) -> void:
	current = form
	var s: Dictionary = STATS[form]
	if human_visual:
		human_visual.visible = form == Form.SUPERHERO
	if robot_visual:
		robot_visual.visible = form == Form.ROBOT
	if collision and collision.shape is CapsuleShape3D:
		var cap := collision.shape as CapsuleShape3D
		cap.radius = s.radius
		cap.height = s.height
		collision.position = Vector3(0, s.height * 0.5, 0)
	player.speed_multiplier = s.speed
	player.gravity_multiplier = s.gravity
	player.jump_multiplier = s.jump
	player.flight_speed_multiplier = s.flight
	player.can_supersonic = s.supersonic
	player.can_swim = s.swim
	player.push_power = s.push
	player.chest_height = s.height * 0.65
	if health:
		health.damage_resist = s.resist
	if camera_rig:
		camera_rig.set_form_framing(s.cam_distance, s.cam_pivot)
	form_changed.emit(form)


func _process(delta: float) -> void:
	_cd_left = maxf(0.0, _cd_left - delta)


# --- cooldown source interface (HUD) ---
func get_cooldown_remaining() -> float:
	return _cd_left


func get_cooldown_fraction() -> float:
	return _cd_left / cooldown if cooldown > 0.0 else 0.0
