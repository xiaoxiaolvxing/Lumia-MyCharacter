extends SceneTree
## M1 动画场景验证：合同节点、AnimationTree 状态机、动画库、BaseLib 发现逻辑模拟。
## 用法：Godot --headless --path . -s tools/verify_anim_scene.gd [--pck <path>]
## 传 --pck 时先 load_resource_pack 再从 PCK 内验证（部署前检查）。

var fail := false

func _init() -> void:
	var args := OS.get_cmdline_user_args()
	var pck_path := ""
	var i := args.find("--pck")
	if i >= 0 and i + 1 < args.size():
		pck_path = args[i + 1]
	if pck_path != "":
		var ok: bool = ProjectSettings.load_resource_pack(pck_path, false)
		print("load_resource_pack(%s): %s" % [pck_path, ok])
		if not ok:
			_fail("cannot load pck")
			quit(1)
			return

	_check_scene()
	if fail:
		print("VERIFY_RESULT: FAIL")
		quit(1)
	else:
		print("VERIFY_RESULT: PASS")
		quit(0)

func _fail(msg: String) -> void:
	fail = true
	print("FAIL: ", msg)

func _check_scene() -> void:
	var scene_path := "res://MyCharacter/scenes/creature_visuals/mycharacter.tscn"
	var packed: PackedScene = ResourceLoader.load(scene_path, "", ResourceLoader.CACHE_MODE_REUSE)
	if packed == null:
		_fail("scene load failed: " + scene_path)
		return
	var inst: Node = packed.instantiate()
	if inst == null:
		_fail("instantiate failed")
		return

	# 1) 五节点合同 + TalkPos
	for unique_path: String in ["%Visuals", "%Bounds", "%IntentPos", "%CenterPos", "%FormVfx", "%TalkPos"]:
		if inst.get_node_or_null(NodePath(unique_path)) == null:
			_fail("missing unique node: " + unique_path)
	var visuals: Sprite2D = inst.get_node("%Visuals")
	if visuals.texture == null:
		_fail("Visuals.texture is null")
	if not visuals.position.is_equal_approx(Vector2(0, -156.1)):
		_fail("Visuals.position changed: %s" % visuals.position)
	if not visuals.scale.is_equal_approx(Vector2(0.21, 0.21)):
		_fail("Visuals.scale changed: %s" % visuals.scale)

	# 2) BaseLib 发现逻辑模拟：根节点直接子级里找 AnimationTree
	var tree: AnimationTree = null
	for child: Node in inst.get_children():
		if child is AnimationTree:
			tree = child
			break
	if tree == null:
		_fail("no direct-child AnimationTree (BaseLib FindNode would miss)")
	else:
		# 3) TreeRoot 必须是 AnimationNodeStateMachine（BaseLib 硬性要求）
		if not (tree.tree_root is AnimationNodeStateMachine):
			_fail("tree_root is not AnimationNodeStateMachine: %s" % tree.tree_root)
		else:
			var asm: AnimationNodeStateMachine = tree.tree_root
			print("ASM node list: ", asm.get_node_list())
			# 4) 动画库：BaseLib HasAnimation 必须命中触发名
			for anim_name: String in ["idle", "attack", "cast", "hit", "die", "revive", "powerup"]:
				if not tree.has_animation(anim_name):
					_fail("AnimationTree missing animation: " + anim_name)
			# 5) 关键转场存在（travel 需要路径连通）
			for pair: Array in [["Start", "idle"], ["idle", "attack"], ["idle", "cast"],
				["idle", "hit"], ["idle", "die"], ["idle", "powerup"], ["idle", "revive"],
				["attack", "idle"], ["cast", "idle"], ["hit", "idle"], ["powerup", "idle"],
				["revive", "idle"], ["die", "revive"]]:
				if not asm.has_transition(StringName(pair[0]), StringName(pair[1])):
					_fail("missing transition %s -> %s" % [pair[0], pair[1]])
		if not tree.active:
			_fail("AnimationTree.active is false (idle 不会自启)")
		# 6) playback 可取（BaseLib travel 用 parameters/playback）
		if tree.get("parameters/playback") == null:
			_fail("parameters/playback unavailable")

	# 7) 各动画基本属性：die 非循环、idle 循环、时长
	if tree != null:
		var idle_anim: Animation = tree.get_animation("idle")
		if idle_anim != null and idle_anim.loop_mode == Animation.LOOP_NONE:
			_fail("idle must loop")
		var die_anim: Animation = tree.get_animation("die")
		if die_anim != null and die_anim.loop_mode != Animation.LOOP_NONE:
			_fail("die must NOT loop")
		if die_anim != null and absf(die_anim.length - 1.0) > 0.01:
			_fail("die length expected 1.0s, got %f" % die_anim.length)
		for anim_name: String in ["idle", "attack", "cast", "hit", "die", "revive", "powerup"]:
			var a: Animation = tree.get_animation(anim_name)
			if a != null and a.get_track_count() == 0:
				_fail("animation %s has no tracks" % anim_name)
	inst.free()
