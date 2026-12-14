extends SceneTree
var fails := 0
func check(cond: bool, msg: String) -> void:
	print(("  PASS  " if cond else "  FAIL  ") + msg)
	if not cond: fails += 1
func _init() -> void:
	var ok: bool = ProjectSettings.load_resource_pack("D:/steam/steamapps/common/Slay the Spire 2/mods/MyCharacter/MyCharacter.pck", false)
	print("load_resource_pack: ", ok)
	var packed: PackedScene = ResourceLoader.load("res://MyCharacter/scenes/creature_visuals/mycharacter.tscn", "", ResourceLoader.CACHE_MODE_REUSE)
	check(packed != null, "scene loads from PCK")
	if packed == null: quit(1); return
	var inst: Node = packed.instantiate()
	for p: String in ["%FormVfx", "%Visuals", "%Bounds", "%CenterPos", "%IntentPos"]:
		check(inst.get_node_or_null(NodePath(p)) != null, p)
	var vis: Node = inst.get_node("%Visuals")
	check(vis is AnimatedSprite2D, "Visuals is AnimatedSprite2D")
	check(vis.get_script() != null, "script attached")
	var asp: AnimatedSprite2D = vis as AnimatedSprite2D
	var sf: SpriteFrames = asp.sprite_frames
	check(sf != null, "sprite_frames from PCK")
	if sf != null:
		for spec: Array in [["idle", 78, true], ["attack", 31, false], ["hit", 34, false], ["die", 37, false]]:
			check(sf.has_animation(spec[0]) and sf.get_frame_count(spec[0]) == spec[1] and sf.get_animation_loop(spec[0]) == spec[2], str(spec[0]))
		check(sf.has_animation("attack") and sf.has_animation("hit") and sf.has_animation("die"), "triggers resolve")
	check(asp.autoplay == "idle", "autoplay idle")
	check(asp.scale == Vector2(0.52, 0.52), "scale")
	print("RESULT: ", "PASS" if fails == 0 else "FAIL(%d)" % fails)
	quit(0 if fails == 0 else 1)
