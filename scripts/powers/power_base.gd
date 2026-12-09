class_name PowerBase
extends Node
## Base for all super powers: cooldown, input binding, failure toasts.

signal used
signal failed(reason: String)

@export var action: StringName = &""
@export var cooldown := 1.0

var player: PlayerController
var form: FormController
var camera_rig: ThirdPersonCamera
var _cd_left := 0.0


func _ready() -> void:
	InputHub.action_pressed.connect(_on_action)


func _on_action(a: StringName) -> void:
	if a == action:
		try_use()


func try_use() -> void:
	if player == null or player.input_locked or (form and form.is_transitioning):
		return
	if _cd_left > 0.0:
		return
	if _activate():
		_cd_left = cooldown
		used.emit()


## Override. Return true if the power fired (starts cooldown).
func _activate() -> bool:
	return false


func _process(delta: float) -> void:
	_cd_left = maxf(0.0, _cd_left - delta)


func muzzle() -> Vector3:
	var h: float = form.stats().height if form else 2.0
	return player.global_position + Vector3.UP * h * 0.7 + aim_forward() * 0.6


## Camera forward with clamped pitch so a steep camera still aims at street level.
func aim_forward() -> Vector3:
	var f := -camera_rig.get_view_basis().z if camera_rig else Vector3.FORWARD
	f.y = clampf(f.y, -0.35, 0.6)
	return f.normalized()


func exclude_player() -> Array[RID]:
	var arr: Array[RID] = [player.get_rid()]
	return arr


# --- cooldown source interface (HUD) ---
func get_cooldown_remaining() -> float:
	return _cd_left


func get_cooldown_fraction() -> float:
	return _cd_left / cooldown if cooldown > 0.0 else 0.0
