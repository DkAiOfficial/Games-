class_name Health
extends Node
## Health component. Add as a child named "Health" to any damageable body.

signal damaged(amount: float, source: Node)
signal died(source: Node)
signal revived
signal changed(current: float, maximum: float)

@export var max_health := 100.0
@export_range(0.0, 0.95) var damage_resist := 0.0
@export var invulnerable := false

var current := 100.0
var is_dead := false


func _ready() -> void:
	current = max_health


func apply_damage(amount: float, source: Node = null) -> float:
	if is_dead or invulnerable or amount <= 0.0:
		return 0.0
	var dealt := amount * (1.0 - damage_resist)
	current = maxf(0.0, current - dealt)
	damaged.emit(dealt, source)
	changed.emit(current, max_health)
	GameEvents.any_damaged.emit(self, dealt, source)
	if current <= 0.0:
		is_dead = true
		died.emit(source)
		GameEvents.any_died.emit(self, source)
	return dealt


func heal(amount: float) -> void:
	if is_dead:
		return
	current = minf(max_health, current + amount)
	changed.emit(current, max_health)


func revive() -> void:
	is_dead = false
	current = max_health
	revived.emit()
	changed.emit(current, max_health)


func fraction() -> float:
	return current / max_health if max_health > 0.0 else 0.0


## Finds the Health component on `node` or any of its ancestors.
static func find_on(node: Node) -> Health:
	var n := node
	while n != null:
		var h := n.get_node_or_null("Health") as Health
		if h != null:
			return h
		n = n.get_parent()
	return null
