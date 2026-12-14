extends AnimatedSprite2D
## 非循环动画（attack/hit）播完后自动回到 idle。
## die 播完后保持最后一帧（死亡残躯），不回 idle。

func _ready() -> void:
	animation_finished.connect(_on_animation_finished)
	animation_changed.connect(_on_animation_changed)
	if sprite_frames != null:
		print("[MyAnim] ready, anims=", sprite_frames.get_animation_names(), " autoplay=", autoplay)

func _on_animation_changed() -> void:
	print("[MyAnim] animation_changed -> ", animation)

func _on_animation_finished() -> void:
	print("[MyAnim] animation_finished: ", animation)
	if sprite_frames == null:
		return
	if animation == &"idle" or animation == &"die":
		return
	if sprite_frames.has_animation(&"idle"):
		play(&"idle")
