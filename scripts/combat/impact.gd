class_name Impact
extends RefCounted
## Knockback helper. RigidBody3D -> impulse (mass independent "velocity change"),
## anything with `apply_knockback(Vector3)` -> custom (CharacterBody NPCs).


static func knockback(node: Node, velocity_change: Vector3) -> void:
	if node == null or Freezable.is_node_frozen(node):
		return
	var n := node
	while n != null:
		if n.has_method("apply_knockback"):
			n.apply_knockback(velocity_change)
			return
		if n is RigidBody3D:
			var rb := n as RigidBody3D
			if not rb.freeze:
				rb.apply_central_impulse(velocity_change * rb.mass)
			return
		n = n.get_parent()
