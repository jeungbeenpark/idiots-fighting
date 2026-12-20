class_name PixelBurstVFX
extends RefCounted
## Pixel Burst VFX - one-line spawning for Godot 4.
##
##   PixelBurstVFX.spawn(self, "explosion", global_position)
##   PixelBurstVFX.spawn(get_tree().current_scene, id, where, "palette", angle, flip_h)
##
## Every effect also has a ready scene in godot/scenes/ that you can drag into a level.

const _EFFECT := preload("pb_effect.gd")

## id -> kind ("sprite" or "overlay"), loop, frame size, palettes (the first one is the default).
const EFFECTS := {
	"explosion": {"kind": "sprite", "loop": false, "size": Vector2i(48, 48), "palettes": [""]},
	"hit_spark": {"kind": "sprite", "loop": false, "size": Vector2i(32, 32), "palettes": [""]},
	"slash": {"kind": "sprite", "loop": false, "size": Vector2i(48, 48), "palettes": [""]},
	"fireball": {"kind": "sprite", "loop": true, "size": Vector2i(32, 32), "palettes": [""]},
	"heal_loop": {"kind": "sprite", "loop": true, "size": Vector2i(48, 48), "palettes": [""]},
	"pickup_sparkle": {"kind": "sprite", "loop": false, "size": Vector2i(32, 32), "palettes": [""]},
}

## Folder that holds the pack's godot/ files.
static func dir() -> String:
	var s: Resource = _EFFECT
	return s.resource_path.get_base_dir()

static func ids() -> PackedStringArray:
	return PackedStringArray(EFFECTS.keys())

static func palettes(id: String) -> PackedStringArray:
	return PackedStringArray(EFFECTS[id]["palettes"]) if EFFECTS.has(id) else PackedStringArray()

## The ready scene of an effect (godot/scenes/<id>.tscn).
static func scene(id: String) -> PackedScene:
	return load(dir() + "/scenes/" + id + ".tscn")

## Spawns an effect under `parent` at the global position `at`.
## palette: "" = default colours. angle: radians (effects face right). flip_h: mirror to face left.
## One-shot effects free themselves when they end; looping ones keep playing until you free them.
static func spawn(parent: Node, id: String, at: Vector2, palette := "", angle := 0.0, flip_h := false) -> AnimatedSprite2D:
	if not EFFECTS.has(id) or EFFECTS[id]["kind"] != "sprite":
		push_error("Pixel Burst: unknown sprite effect '%s'" % id)
		return null
	var fx := scene(id).instantiate() as AnimatedSprite2D
	if palette != "":
		fx.palette = palette
	parent.add_child(fx)
	fx.global_position = at
	fx.rotation = angle
	if flip_h:
		fx.scale.x = -fx.scale.x
	return fx
