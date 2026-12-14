extends SceneTree
func _init() -> void:
	print("A: start")
	var packed: PackedScene = load("res://MyCharacter/scenes/creature_visuals/mycharacter.tscn")
	print("B: loaded=", packed != null)
	var inst: Node = packed.instantiate()
	print("C: instantiated")
	var vis: Node = inst.get_node("%Visuals")
	print("D: visuals=", vis, " class=", vis.get_class())
	var asp: AnimatedSprite2D = vis as AnimatedSprite2D
	print("E: cast ok=", asp != null, " autoplay=", asp.autoplay, " anim=", asp.animation)
	print("F: scale=", asp.scale, " pos=", asp.position)
	var sf: SpriteFrames = asp.sprite_frames
	print("G: sf=", sf != null, " anims=", sf.get_animation_names())
	print("H: idle frames=", sf.get_frame_count("idle"), " attack=", sf.get_frame_count("attack"))
	print("I: has Attack=", sf.has_animation("Attack"), " has hit=", sf.has_animation("hit"), " has die=", sf.has_animation("die"))
	var f0: Texture2D = sf.get_frame("idle", 0)
	print("J: f0=", f0, " class=", f0.get_class() if f0 else "null")
	if f0 is AtlasTexture:
		print("K: region=", (f0 as AtlasTexture).region)
	print("L: done")
	quit(0)
