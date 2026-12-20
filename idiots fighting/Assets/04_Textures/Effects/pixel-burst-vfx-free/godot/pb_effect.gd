@tool
extends AnimatedSprite2D
## Pixel Burst effect (Godot 4). Drop a scene from godot/scenes/ into your level, or spawn it from code
## with the pack helper (see README). One-shot effects free themselves when they end; looping effects
## keep playing until you free them.

## Colour folder under godot/ ("fire", "ice", ...). Empty = the effect's default colours.
@export var palette := "":
	set(value):
		palette = value
		_apply_palette()
## Free this node when a one-shot animation ends. Turn it off to keep the last frame (decals, scorch marks).
@export var free_when_done := true
## Effect id from effects.json. Set by the generated scenes; you do not need to change it.
@export var effect_id := ""

func _ready() -> void:
	texture_filter = CanvasItem.TEXTURE_FILTER_NEAREST
	_apply_palette()
	if Engine.is_editor_hint():
		return
	if not animation_finished.is_connected(_on_finished):
		animation_finished.connect(_on_finished)
	play(&"default")

func _on_finished() -> void:
	if free_when_done:
		queue_free()

func _apply_palette() -> void:
	if effect_id == "" or get_script() == null:
		return
	var base: String = get_script().resource_path.get_base_dir()
	var folder := palette
	if folder == "":
		return
	var path := base + "/" + folder + "/" + effect_id + ".tres"
	if not ResourceLoader.exists(path):
		push_warning("Pixel Burst: no '%s' colours for %s" % [folder, effect_id])
		return
	var was_playing := is_playing()
	sprite_frames = load(path)
	if was_playing or (is_inside_tree() and not Engine.is_editor_hint()):
		play(&"default")
