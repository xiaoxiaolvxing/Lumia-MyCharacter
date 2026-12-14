extends SceneTree
## M1 战斗动画场景生成器：为 mycharacter.tscn 加 AnimationTree 状态机（程序化轻量动效）+ %TalkPos。
## 用法：Godot --headless --path . -s tools/build_anim_scene.gd
## 依据 docs/ANIM_PLAN.md：BaseLib CustomAnimationPatch 按 AnimationTree(状态机)->AnimationPlayer->AnimatedSprite2D
## 优先级发现动画源，按名 travel（Hit->hit/hurt 等，Dead->die 等）。
## 动画作用于 %Visuals（Sprite2D, position=(0,-156.1), scale=0.21），脚底锚点不动，不改五节点合同。

const SCENE_OUT := "res://MyCharacter/scenes/creature_visuals/mycharacter.tscn"
const TEXTURE := "res://MyCharacter/images/creature_visuals/lumia_combat_side_right.png"

const BASE_POS := Vector2(0, -156.1)   # 保持靴底锚点
const BASE_SCALE := Vector2(0.21, 0.21)
const WHITE := Color(1, 1, 1, 1)

var fail := false

func _init() -> void:
	var root := Node2D.new()
	root.name = "MyCharacterVisuals"
	root.set_meta("_edit_group_", true)

	var tex: Texture2D = load(TEXTURE)
	if tex == null:
		push_error("texture load failed: " + TEXTURE)
		fail = true
		quit(1)
		return

	# --- 合同节点（五个 unique name 保持不变） ---
	var form_vfx := Control.new()
	form_vfx.name = "FormVfx"
	form_vfx.unique_name_in_owner = true
	root.add_child(form_vfx)

	var visuals := Sprite2D.new()
	visuals.name = "Visuals"
	visuals.unique_name_in_owner = true
	visuals.position = BASE_POS
	visuals.scale = BASE_SCALE
	visuals.texture = tex
	root.add_child(visuals)

	var bounds := Control.new()
	bounds.name = "Bounds"
	bounds.unique_name_in_owner = true
	bounds.mouse_filter = Control.MOUSE_FILTER_IGNORE
	bounds.offset_left = -122.0
	bounds.offset_top = -244.0
	bounds.offset_right = 122.0
	bounds.offset_bottom = 0.0
	root.add_child(bounds)

	var center_pos := Marker2D.new()
	center_pos.name = "CenterPos"
	center_pos.unique_name_in_owner = true
	center_pos.position = Vector2(0, -146)
	root.add_child(center_pos)

	var intent_pos := Marker2D.new()
	intent_pos.name = "IntentPos"
	intent_pos.unique_name_in_owner = true
	intent_pos.position = Vector2(0, -302)
	root.add_child(intent_pos)

	# --- 新增：对话/思考气泡锚点（可选节点，游戏缺省有回退） ---
	var talk_pos := Marker2D.new()
	talk_pos.name = "TalkPos"
	talk_pos.unique_name_in_owner = true
	talk_pos.position = Vector2(0, -320)
	root.add_child(talk_pos)

	# --- 新增：动画库 + 状态机 ---
	var lib := AnimationLibrary.new()
	for anim_name: String in ["idle", "attack", "cast", "hit", "die", "revive", "powerup"]:
		var a := _build_anim(anim_name)
		if a == null:
			quit(1)
			return
		lib.add_animation(anim_name, a)

	var asm := AnimationNodeStateMachine.new()
	for state_name: String in ["idle", "attack", "cast", "hit", "die", "revive", "powerup"]:
		var na := AnimationNodeAnimation.new()
		na.animation = state_name
		asm.add_node(state_name, na, Vector2(120.0 * asm.get_node_list().size(), 0))

	var start_idle := AnimationNodeStateMachineTransition.new()
	start_idle.advance_mode = AnimationNodeStateMachineTransition.ADVANCE_MODE_AUTO
	start_idle.xfade_time = 0.0
	asm.add_transition("Start", "idle", start_idle)

	for action: String in ["attack", "cast", "hit", "powerup", "revive"]:
		var go := AnimationNodeStateMachineTransition.new()
		go.advance_mode = AnimationNodeStateMachineTransition.ADVANCE_MODE_ENABLED
		go.xfade_time = 0.0
		asm.add_transition("idle", action, go)
		var back := AnimationNodeStateMachineTransition.new()
		back.advance_mode = AnimationNodeStateMachineTransition.ADVANCE_MODE_AUTO
		back.xfade_time = 0.0
		asm.add_transition(action, "idle", back)

	# die 播完保持最后一帧（不自动回 idle）；复活可从 die 直接过渡
	var to_die := AnimationNodeStateMachineTransition.new()
	to_die.advance_mode = AnimationNodeStateMachineTransition.ADVANCE_MODE_ENABLED
	to_die.xfade_time = 0.0
	asm.add_transition("idle", "die", to_die)
	var die_revive := AnimationNodeStateMachineTransition.new()
	die_revive.advance_mode = AnimationNodeStateMachineTransition.ADVANCE_MODE_ENABLED
	die_revive.xfade_time = 0.0
	asm.add_transition("die", "revive", die_revive)

	var tree := AnimationTree.new()
	tree.name = "AnimTree"
	tree.root_node = NodePath("..")
	tree.tree_root = asm
	tree.add_animation_library("", lib)
	tree.active = true
	root.add_child(tree)

	# owner 供打包
	for child: Node in root.get_children():
		child.owner = root

	var psc := PackedScene.new()
	var pack_err := psc.pack(root)
	if pack_err != OK:
		push_error("pack failed: %d" % pack_err)
		quit(1)
		return
	var save_err := ResourceSaver.save(psc, SCENE_OUT)
	if save_err != OK:
		push_error("save failed: %d" % save_err)
		quit(1)
		return
	print("SAVED ", SCENE_OUT)
	print("ASM nodes: ", asm.get_node_list(), " transitions: ", asm.get_transition_count())
	quit(0 if not fail else 1)

## 按名字构建单个 Animation（value 轨道：position / modulate / rotation）
func _build_anim(anim_name: String) -> Animation:
	var a := Animation.new()
	a.resource_name = anim_name
	match anim_name:
		"idle":
			a.length = 2.4
			a.loop_mode = Animation.LOOP_LINEAR
			_add_vec_track(a, "Visuals:position", [0.0, 1.2, 2.4], [BASE_POS, Vector2(0, -158.6), BASE_POS])
			_add_float_track(a, "Visuals:rotation", [0.0, 1.2, 2.4], [0.0, 0.01, 0.0])
		"attack":
			a.length = 0.32
			_add_vec_track(a, "Visuals:position", [0.0, 0.1, 0.16, 0.32],
				[BASE_POS, Vector2(0, -162.1), Vector2(14, -150.1), BASE_POS])
		"cast":
			a.length = 0.5
			_add_vec_track(a, "Visuals:position", [0.0, 0.18, 0.5],
				[BASE_POS, Vector2(0, -164.1), BASE_POS])
			_add_color_track(a, "Visuals:modulate", [0.0, 0.18, 0.5],
				[WHITE, Color(1.25, 1.25, 1.45, 1), WHITE])
		"hit":
			a.length = 0.28
			_add_vec_track(a, "Visuals:position", [0.0, 0.05, 0.11, 0.17, 0.28],
				[BASE_POS, Vector2(-10, -156.1), Vector2(9, -154.1), Vector2(-5, -156.1), BASE_POS])
			_add_color_track(a, "Visuals:modulate", [0.0, 0.05, 0.28],
				[WHITE, Color(1, 0.35, 0.35, 1), WHITE])
		"die":
			a.length = 1.0
			_add_float_track(a, "Visuals:rotation", [0.0, 1.0], [0.0, -1.05])
			_add_vec_track(a, "Visuals:position", [0.0, 0.4, 1.0],
				[BASE_POS, Vector2(0, -150.1), Vector2(-6, -96.1)])
			_add_color_track(a, "Visuals:modulate", [0.0, 0.5, 1.0],
				[WHITE, Color(1, 1, 1, 0.85), Color(0.9, 0.85, 0.9, 0.35)])
		"revive":
			a.length = 0.45
			_add_float_track(a, "Visuals:rotation", [0.0, 0.45], [-1.05, 0.0])
			_add_vec_track(a, "Visuals:position", [0.0, 0.45], [Vector2(-6, -96.1), BASE_POS])
			_add_color_track(a, "Visuals:modulate", [0.0, 0.45],
				[Color(0.9, 0.85, 0.9, 0.35), WHITE])
		"powerup":
			a.length = 0.8
			_add_vec_track(a, "Visuals:position", [0.0, 0.25, 0.55, 0.8],
				[BASE_POS, Vector2(0, -163.1), Vector2(0, -160.1), BASE_POS])
			_add_color_track(a, "Visuals:modulate", [0.0, 0.25, 0.55, 0.8],
				[WHITE, Color(1.15, 1.15, 1.35, 1), Color(1.1, 1.1, 1.3, 1), WHITE])
		_:
			push_error("unknown anim: " + anim_name)
			return null
	return a

func _add_value_track(a: Animation, path: String, times: Array, values: Array, type: int) -> void:
	var t := a.add_track(type)
	a.track_set_path(t, NodePath(path))
	a.track_set_interpolation_type(t, Animation.INTERPOLATION_CUBIC)
	for i: int in times.size():
		a.track_insert_key(t, times[i], values[i])

func _add_vec_track(a: Animation, path: String, times: Array, values: Array) -> void:
	_add_value_track(a, path, times, values, Animation.TYPE_VALUE)

func _add_color_track(a: Animation, path: String, times: Array, values: Array) -> void:
	_add_value_track(a, path, times, values, Animation.TYPE_VALUE)

func _add_float_track(a: Animation, path: String, times: Array, values: Array) -> void:
	_add_value_track(a, path, times, values, Animation.TYPE_VALUE)
