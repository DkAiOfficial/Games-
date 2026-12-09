class_name TimeStopPower
extends PowerBase
## Global Time Stop: 10 s. Uses TimeManager (no Engine.time_scale change).

@export var duration := 10.0
@export var wave_color := Color(0.7, 0.5, 1.0)


func _init() -> void:
	action = &"time_stop"
	cooldown = 20.0


func _activate() -> bool:
	if not TimeManager.start_time_stop(duration):
		failed.emit("Time Stop pehle se active hai")
		return false
	FX.shockwave(player.global_position + Vector3.UP, wave_color, 40.0, 0.9)
	if camera_rig:
		camera_rig.add_shake(0.2)
	return true
