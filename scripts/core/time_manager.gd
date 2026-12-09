extends Node
## Autoload "TimeManager". Global Time Stop WITHOUT touching Engine.time_scale,
## so the player, camera and HUD keep running normally.
## Every world object listens to `time_stop_changed` (via the Freezable component)
## and pauses itself.

signal time_stop_changed(is_frozen: bool)

var is_time_stopped := false
var remaining := 0.0
var duration := 0.0


func start_time_stop(seconds: float = 10.0) -> bool:
	if is_time_stopped:
		return false
	duration = seconds
	remaining = seconds
	is_time_stopped = true
	time_stop_changed.emit(true)
	return true


func end_time_stop() -> void:
	if not is_time_stopped:
		return
	is_time_stopped = false
	remaining = 0.0
	time_stop_changed.emit(false)


func _process(delta: float) -> void:
	if is_time_stopped:
		remaining -= delta
		if remaining <= 0.0:
			end_time_stop()


## Use this instead of `delta` in any world script that is NOT paused by a Freezable.
func world_delta(delta: float) -> float:
	return 0.0 if is_time_stopped else delta
