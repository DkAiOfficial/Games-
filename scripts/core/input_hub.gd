extends Node
## Autoload "InputHub". Single place that merges touch HUD + keyboard input.
## Keyboard (desktop testing): WASD move, arrows look, Space jump/fly-up, C/Ctrl fly-down,
## Shift boost, F flight toggle, Q blast, E freeze, T time stop, R robot transform.

signal action_pressed(action: StringName)

const ACTIONS := {
	"move_forward": [KEY_W], "move_back": [KEY_S], "move_left": [KEY_A], "move_right": [KEY_D],
	"look_left": [KEY_LEFT], "look_right": [KEY_RIGHT], "look_up": [KEY_UP], "look_down": [KEY_DOWN],
	"jump": [KEY_SPACE], "fly_down": [KEY_C, KEY_CTRL], "boost": [KEY_SHIFT],
	"fly_toggle": [KEY_F], "blast": [KEY_Q], "freeze": [KEY_E],
	"time_stop": [KEY_T], "transform": [KEY_R],
}
const PRESS_ACTIONS: Array[StringName] = [&"jump", &"fly_toggle", &"blast", &"freeze", &"time_stop", &"transform"]

var touch_move := Vector2.ZERO  # set by TouchJoystick (x right, y forward)
var move := Vector2.ZERO        # merged result
var touch_holds := {}           # "jump"/"fly_down"/"boost" -> bool from HUD buttons
var keyboard_look_speed := 140.0
var _look_accum := Vector2.ZERO


func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	for action in ACTIONS:
		if not InputMap.has_action(action):
			InputMap.add_action(action, 0.2)
		for key in ACTIONS[action]:
			var ev := InputEventKey.new()
			ev.physical_keycode = key
			InputMap.action_add_event(action, ev)


func _process(delta: float) -> void:
	var kb := Input.get_vector("move_left", "move_right", "move_back", "move_forward")
	move = touch_move if touch_move.length() > 0.05 else kb
	var kl := Input.get_vector("look_left", "look_right", "look_up", "look_down")
	_look_accum += kl * keyboard_look_speed * delta * 4.0


func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		for a in PRESS_ACTIONS:
			if event.is_action(a):
				action_pressed.emit(a)


## Called by HUD buttons.
func press(action: StringName) -> void:
	action_pressed.emit(action)


func set_hold(action: StringName, held: bool) -> void:
	touch_holds[action] = held


func is_held(action: StringName) -> bool:
	return touch_holds.get(action, false) or Input.is_action_pressed(action)


func add_look(delta_px: Vector2) -> void:
	_look_accum += delta_px


func consume_look() -> Vector2:
	var l := _look_accum
	_look_accum = Vector2.ZERO
	return l
