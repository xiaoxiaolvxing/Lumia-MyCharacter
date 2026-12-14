## 程序化构建 SpriteFrames（四套精灵图集 → 单一 .tres）+ 生成新版 mycharacter.tscn。
## 运行：Godot --headless --path . -s tools/build_anim_spriteframes.gd
extends SceneTree

const FW := 448
const FH := 612
const COLS := 10
const FPS := 12.0

func _init() -> void:
	var specs := [
		{"name": "idle",   "sheet": "res://MyCharacter/images/anim/idle_lumia_sheet.png",   "count": 78, "loop": true,  "fps": 12.0},
		# attack 61 帧 = 源 f0013..f0073 逐帧。挥击瞬间在 f36（帧 22 起）。
		# 帧前摇段（0..21，源 f13..f34 蓄力）用 duration 0.45 ≈ 2.2 倍速快放；
		# 挥击瞬间与收势保持全速（duration 1.0），打击感不变，只缩短出手前等待。
		{"name": "attack", "sheet": "res://MyCharacter/images/anim/attack_lumia_sheet.png", "count": 61, "loop": false, "fps": 48.0,
			"segments": [[0, 21, 0.45]]},
		{"name": "hit",    "sheet": "res://MyCharacter/images/anim/hit_lumia_sheet.png",    "count": 34, "loop": false, "fps": 30.0},
		{"name": "die",    "sheet": "res://MyCharacter/images/anim/die_lumia_sheet.png",    "count": 37, "loop": false, "fps": 36.0},
	]
	var sf := SpriteFrames.new()
	if sf.has_animation("default"):
		sf.remove_animation("default")
	for s: Dictionary in specs:
		var tex: Texture2D = load(s["sheet"])
		if tex == null:
			push_error("missing texture: " + str(s["sheet"]))
			quit(1)
			return
		sf.add_animation(s["name"])
		sf.set_animation_speed(s["name"], s["fps"])
		sf.set_animation_loop(s["name"], s["loop"])
		var count: int = s["count"]
		var total := 0.0
		for i: int in count:
			var at := AtlasTexture.new()
			at.atlas = tex
			var r := i / COLS
			var c := i % COLS
			at.region = Rect2(c * FW, r * FH, FW, FH)
			var dur := 1.0
			if s.has("segments"):
				for seg: Array in s["segments"]:
					if i >= int(seg[0]) and i <= int(seg[1]):
						dur = float(seg[2])
						break
			total += dur
			sf.add_frame(s["name"], at, dur)
		print("anim %s: %d frames, loop=%s, fps=%s, duration=%.2fs" % [s["name"], count, s["loop"], s["fps"], total / float(s["fps"])])

	var err := ResourceSaver.save(sf, "res://MyCharacter/images/anim/anim_spriteframes.tres")
	print("SAVED anim_spriteframes.tres err=", err)
	if err != OK:
		quit(1)
		return

	var tscn := """[gd_scene load_steps=4 format=3]

[ext_resource type="Script" path="res://MyCharacter/scripts/anim_return_to_idle.gd" id="1_script"]
[ext_resource type="SpriteFrames" path="res://MyCharacter/images/anim/anim_spriteframes.tres" id="2_frames"]

[node name="MyCharacterVisuals" type="Node2D"]
metadata/_edit_group_ = true

[node name="FormVfx" type="Control" parent="."]
unique_name_in_owner = true
layout_mode = 3
anchors_preset = 0

[node name="Visuals" type="AnimatedSprite2D" parent="."]
unique_name_in_owner = true
position = Vector2(5, -159.1)
scale = Vector2(0.52, 0.52)
sprite_frames = ExtResource("2_frames")
animation = &"idle"
autoplay = "idle"
script = ExtResource("1_script")

[node name="Bounds" type="Control" parent="."]
unique_name_in_owner = true
layout_mode = 3
anchors_preset = 0
offset_left = -122.0
offset_top = -244.0
offset_right = 122.0
mouse_filter = 2

[node name="CenterPos" type="Marker2D" parent="."]
unique_name_in_owner = true
position = Vector2(0, -146)

[node name="IntentPos" type="Marker2D" parent="."]
unique_name_in_owner = true
position = Vector2(0, -302)
"""
	var f := FileAccess.open("res://MyCharacter/scenes/creature_visuals/mycharacter.tscn", FileAccess.WRITE)
	if f == null:
		push_error("cannot open tscn for write")
		quit(1)
		return
	f.store_string(tscn)
	f.close()
	print("SAVED mycharacter.tscn")
	quit(0)
