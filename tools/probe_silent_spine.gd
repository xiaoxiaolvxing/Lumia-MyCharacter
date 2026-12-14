extends SceneTree
## 临时工具：探查 silent Spine 骨骼数据结构与贴图依赖。
## 用法：Godot --headless --path <project> -s tools/probe_silent_spine.gd

const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out"


func _init() -> void:
	var ok := ProjectSettings.load_resource_pack(PCK, false)
	print("load_resource_pack: ", ok)
	# 1) 看 animations/characters/silent 目录下有什么
	var dir := DirAccess.open("res://animations/characters/silent")
	if dir != null:
		dir.list_dir_begin()
		var n := dir.get_next()
		while n != "":
			print("ANIM_DIR: ", n)
			n = dir.get_next()
	else:
		print("DirAccess failed: ", DirAccess.get_open_error())
	# 2) 抽出 skel_data.tres 看它引用哪些文件
	for t: String in [
		"res://animations/characters/silent/silent_skel_data.tres",
		"res://animations/characters/silent/silent.atlas",
		"res://animations/characters/silent/silent.atlas.import",
		"res://animations/characters/silent/silent.png.import",
		"res://animations/characters/silent/silent.skel.import",
	]:
		if FileAccess.file_exists(t):
			var f := FileAccess.open(t, FileAccess.READ)
			var buf := f.get_buffer(f.get_length())
			f.close()
			var out := OUT + "/" + t.trim_prefix("res://")
			DirAccess.make_dir_recursive_absolute(out.get_base_dir())
			var w := FileAccess.open(out, FileAccess.WRITE)
			w.store_buffer(buf)
			w.close()
			print("EXTRACTED ", t, " (", buf.size(), " bytes)")
			print("--- content ---")
			print(buf.get_string_from_utf8())
		else:
			print("missing: ", t)
	quit()
