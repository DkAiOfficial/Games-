class_name MinimapIcon
extends MeshInstance3D
## Flat coloured marker that only the minimap camera renders (render layer 20).

@export var follow: Node3D
@export var rotate_with: Node3D
@export var height := 95.0


static func attach(owner_node: Node3D, color: Color, size := 3.0, arrow := false, rot_source: Node3D = null) -> MinimapIcon:
	var icon := MinimapIcon.new()
	if arrow:
		var pm := PrismMesh.new()
		pm.size = Vector3(size, size * 1.4, 0.2)
		icon.mesh = pm
	else:
		var cm := CylinderMesh.new()
		cm.top_radius = size * 0.5
		cm.bottom_radius = size * 0.5
		cm.height = 0.2
		cm.radial_segments = 16
		icon.mesh = cm
	var m := StandardMaterial3D.new()
	m.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	m.albedo_color = color
	icon.material_override = m
	icon.layers = FX.MINIMAP_LAYER_BIT
	icon.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	icon.follow = owner_node
	icon.rotate_with = rot_source if rot_source else owner_node
	icon.name = "MinimapIcon"
	owner_node.add_child(icon)
	icon.top_level = true
	if arrow:
		icon.set_meta("arrow", true)
	return icon


func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS


func _process(_d: float) -> void:
	if follow == null:
		return
	var p := follow.global_position
	var yaw := rotate_with.global_rotation.y if rotate_with else 0.0
	if has_meta("arrow"):
		# prism points along +Y; lay it flat pointing along the object's forward (-Z)
		global_transform = Transform3D(Basis(Vector3.UP, yaw) * Basis(Vector3.RIGHT, -PI * 0.5), Vector3(p.x, height + 1.0, p.z))
	else:
		global_transform = Transform3D(Basis(Vector3.UP, yaw), Vector3(p.x, height, p.z))
