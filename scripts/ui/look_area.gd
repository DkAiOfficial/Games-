class_name LookArea
extends Control
## Fallback touch target: any drag that is not on a button / joystick rotates the camera.

var sensitivity := 1.0
var _touches := {}


func _init() -> void:
	mouse_filter = Control.MOUSE_FILTER_IGNORE


func accepts(_p: Vector2) -> bool:
	return true


func touch_down(index: int, _p: Vector2) -> void:
	_touches[index] = true


func touch_drag(_index: int, _p: Vector2, rel: Vector2) -> void:
	InputHub.add_look(rel * sensitivity)


func touch_up(index: int) -> void:
	_touches.erase(index)
