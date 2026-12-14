## 离线验证：模拟 BaseLib CustomAnimationPatch 的发现逻辑，断言新场景合同。
## 运行：Godot --headless --path . -s tools/verify_anim_integration.gd
extends SceneTree

var fails: Array[String] = []

func check(cond: bool, msg: String) -> void:
	if cond:
		print("  PASS  ", msg)
	else:
		fails.append(msg)
		print("  FAIL  ", msg)

func _init() -> void:
	var packed: PackedScene = load("res://MyCharacter/scenes/creature_visuals/mycharacter.tscn")
	check(packed != null, "scene loads")
	if packed == null:
		quit(1); return
	var inst: Node = packed.instantiate()

	# 1) 节点合同（五 unique 节点）
	for p: String in ["%FormVfx", "%Visuals", "%Bounds", "%CenterPos", "%IntentPos"]:
		check(inst.get_node_or_null(NodePath(p)) != null, "unique node " + p)

	# 2) Visuals 是 AnimatedSprite2D + script
	var vis: Node = inst.get_node("%Visuals")
	check(vis is AnimatedSprite2D, "Visuals is AnimatedSprite2D")
	check(vis.get_script() != null, "return-to-idle script attached")
	var asp: AnimatedSprite2D = vis as AnimatedSprite2D

	# 3) SpriteFrames 内容
	check(asp.sprite_frames != null, "sprite_frames assigned")
	if asp.sprite_frames != null:
		var sf: SpriteFrames = asp.sprite_frames
		for spec: Array in [["idle", 78, true], ["attack", 31, false], ["hit", 34, false], ["die", 37, false]]:
			var n: String = spec[0]
			check(sf.has_animation(n), "has animation " + n)
			if sf.has_animation(n):
				check(sf.get_frame_count(n) == spec[1], "%s frame count %d" % [n, spec[1]])
				check(sf.get_animation_speed(n) == 12.0, "%s speed 12fps" % n)
				check(sf.get_animation_loop(n) == spec[2], "%s loop=%s" % [n, spec[2]])
		# 4) BaseLib 触发名映射全覆盖（UseAnimatedSprite2D 逐一尝试）
		for trig: String in ["Attack", "attack", "Cast", "cast", "Hit", "Hurt", "hurt", "Dead", "Die", "dead", "die"]:
			check(sf.has_animation(trig) or sf.has_animation(trig.to_lower()), "trigger '%s' resolvable" % trig)
		# 5) 首帧 AtlasTexture region 正确
		var f0: Texture2D = sf.get_frame("idle", 0)
		check(f0 is AtlasTexture, "idle frame0 is AtlasTexture")
		if f0 is AtlasTexture:
			check((f0 as AtlasTexture).region == Rect2(0, 0, 448, 612), "idle frame0 region ok")
			check((f0 as AtlasTexture).atlas != null, "atlas texture bound")
		var f10: Texture2D = sf.get_frame("die", 10)
		if f10 is AtlasTexture:
			check((f10 as AtlasTexture).region == Rect2(0, 612, 448, 612), "die frame10 region row1")

	# 6) 播放参数
	check(asp.autoplay == "idle", "autoplay=idle")
	check(asp.animation == &"idle", "initial animation idle")
	check(asp.scale == Vector2(0.52, 0.52), "scale 0.52")
	check(asp.position == Vector2(5, -159.1), "position (5,-159.1)")

	# 7) BaseLib FindNode/SearchRecursive 可达性：Visuals 是根的直接子节点
	var is_direct_child: bool = false
	for child: Node in inst.get_children():
		if child == vis:
			is_direct_child = true
	check(is_direct_child, "AnimatedSprite2D reachable (direct child)")
	# 8) 场景内无 AnimationPlayer/AnimationTree（避免误发现）
	var has_ap: bool = false
	var stack: Array[Node] = [inst]
	while stack.size() > 0:
		var cur: Node = stack.pop_back()
		if cur is AnimationPlayer or cur is AnimationTree:
			has_ap = true
		for child: Node in cur.get_children():
			stack.append(child)
	check(not has_ap, "no AnimationPlayer/AnimationTree in scene")

	print("VERIFY_RESULT: %s (%d fails)" % ["PASS" if fails.size() == 0 else "FAIL", fails.size()])
	quit(0 if fails.size() == 0 else 1)
