extends Node2D
## Pixel Burst VFX - demo gallery. Open this scene and press F6 (Run Current Scene).
## Left/Right: change colours.  Click: spawn the selected effect.  Up/Down or wheel: scroll.
## 1-9 / Tab: select the effect to spawn.

const PB := preload("../pixel_burst_vfx.gd")
const CELL := 76
var _cols := 8

var _ids: PackedStringArray
var _all_palettes: PackedStringArray = []
var _pal_i := -1
var _sel := 0
var _items: Array = []
var _cam: Camera2D
var _info: Label

func _ready() -> void:
	RenderingServer.set_default_clear_color(Color(0.09, 0.09, 0.12))
	_ids = PB.ids()
	for id in _ids:
		for p in PB.palettes(id):
			if not _all_palettes.has(p):
				_all_palettes.append(p)
	_cam = Camera2D.new()
	var z := 2.0 if CELL <= 100 else 1.0
	_cam.zoom = Vector2(z, z)
	_cam.anchor_mode = Camera2D.ANCHOR_MODE_FIXED_TOP_LEFT
	add_child(_cam)
	_cols = max(1, int(get_viewport_rect().size.x / _cam.zoom.x / CELL))
	var ui := CanvasLayer.new()
	add_child(ui)
	_info = Label.new()
	_info.position = Vector2(12, 8)
	_info.add_theme_color_override("font_outline_color", Color.BLACK)
	_info.add_theme_constant_override("outline_size", 4)
	ui.add_child(_info)
	_build()

func _build() -> void:
	for it in _items:
		if is_instance_valid(it):
			it.queue_free()
	_items.clear()
	var pal := "" if _pal_i < 0 else _all_palettes[_pal_i]
	for n in _ids.size():
		var id: String = _ids[n]
		@warning_ignore("integer_division")
		var row := n / _cols
		var pos := Vector2((n % _cols) * CELL + CELL / 2.0, row * CELL + CELL / 2.0 + 40)
		var use := pal if PB.palettes(id).has(pal) else ""
		if PB.EFFECTS[id]["kind"] == "overlay":
			var sz: Vector2i = PB.EFFECTS[id]["size"]
			var rect := PB.scene(id).instantiate() as TextureRect
			rect.set_anchors_preset(Control.PRESET_TOP_LEFT)
			rect.size = Vector2(CELL - 28, CELL - 28)
			rect.position = pos - rect.size / 2
			if use != "":
				rect.palette = use
			add_child(rect)
			_items.append(rect)
		else:
			var fx := PB.spawn(self, id, pos, use)
			fx.free_when_done = false
			if not fx.sprite_frames.get_animation_loop(&"default"):
				fx.animation_finished.connect(_replay.bind(fx))
			_items.append(fx)
		var lb := Label.new()
		lb.text = id
		lb.add_theme_font_size_override("font_size", int(12 / _cam.zoom.x))
		lb.position = pos + Vector2(-CELL / 2.0 + 4, CELL / 2.0 - 14)
		lb.size = Vector2(CELL - 8, 10)
		lb.clip_text = true
		add_child(lb)
		_items.append(lb)
	_update_info()

func _replay(fx: AnimatedSprite2D) -> void:
	await get_tree().create_timer(0.4).timeout
	if is_instance_valid(fx):
		fx.frame = 0
		fx.play(&"default")

func _update_info() -> void:
	var pal := "default" if _pal_i < 0 else _all_palettes[_pal_i]
	_info.text = "Pixel Burst VFX   colours: %s (Left/Right)   spawn on click: %s (Tab)   scroll: Up/Down" % [pal, _ids[_sel]]

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed:
		match event.keycode:
			KEY_RIGHT:
				_pal_i = (_pal_i + 2) % (_all_palettes.size() + 1) - 1
				_build()
			KEY_LEFT:
				_pal_i = (_pal_i + _all_palettes.size() + 1) % (_all_palettes.size() + 1) - 1
				_build()
			KEY_TAB:
				_sel = (_sel + 1) % _ids.size()
				_update_info()
			KEY_DOWN:
				_cam.position.y += CELL
			KEY_UP:
				_cam.position.y = max(0.0, _cam.position.y - CELL)
	elif event is InputEventMouseButton and event.pressed:
		if event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			_cam.position.y += CELL / 2.0
		elif event.button_index == MOUSE_BUTTON_WHEEL_UP:
			_cam.position.y = max(0.0, _cam.position.y - CELL / 2.0)
		elif event.button_index == MOUSE_BUTTON_LEFT:
			var id: String = _ids[_sel]
			var pal := "" if _pal_i < 0 else _all_palettes[_pal_i]
			if PB.EFFECTS[id]["kind"] == "sprite":
				PB.spawn(self, id, get_global_mouse_position(), pal if PB.palettes(id).has(pal) else "")
