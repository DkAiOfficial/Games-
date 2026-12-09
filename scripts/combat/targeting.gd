class_name Targeting
extends RefCounted
## Aim assist: picks the best target in a cone, with line-of-sight.
## Targets = nodes in group "targetable". Optional meta "aim_offset" (Vector3).

const WORLD_MASK := 1


static func aim_point(t: Node3D) -> Vector3:
	return t.global_position + (t.get_meta("aim_offset", Vector3(0, 1.0, 0)) as Vector3)


## `filter` (Callable(Node3D)->bool) may reject candidates (e.g. dead / already frozen).
static func find_best(from: Vector3, forward: Vector3, max_range: float, cone_deg: float, exclude: Array[RID] = [], filter: Callable = Callable()) -> Node3D:
	var tree := Engine.get_main_loop() as SceneTree
	if tree == null:
		return null
	var best: Node3D = null
	var best_score := INF
	var cos_limit := cos(deg_to_rad(cone_deg))
	var space: PhysicsDirectSpaceState3D = null
	for n in tree.get_nodes_in_group("targetable"):
		var t := n as Node3D
		if t == null or not t.is_visible_in_tree():
			continue
		if filter.is_valid() and not filter.call(t):
			continue
		var p := aim_point(t)
		var to := p - from
		var dist := to.length()
		if dist > max_range or dist < 0.5:
			continue
		var c := forward.dot(to / dist)
		if c < cos_limit:
			continue
		if space == null:
			space = t.get_world_3d().direct_space_state
		var q := PhysicsRayQueryParameters3D.create(from, p, WORLD_MASK, exclude)
		var hit := space.intersect_ray(q)
		if not hit.is_empty() and hit.collider != t:
			continue
		# lower is better: angle dominates, distance breaks ties
		var score := (1.0 - c) * 40.0 + dist * 0.02
		if score < best_score:
			best_score = score
			best = t
	return best
