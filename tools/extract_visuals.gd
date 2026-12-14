extends SceneTree
## 临时工具：加载游戏 PCK，抽出 creature_visuals 参照场景。
## 用法：Godot --headless --path MyCharacter -s res://tools/extract_visuals.gd

const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out"


func _init() -> void:
	var ok := ProjectSettings.load_resource_pack(PCK, false)
	print("load_resource_pack: ", ok)
	# 列出 creature_visuals 目录内容（PackSource 支持 DirAccess 枚举）
	var dir := DirAccess.open("res://scenes/creature_visuals")
	if dir != null:
		dir.list_dir_begin()
		var name := dir.get_next()
		while name != "":
			if not dir.current_is_dir():
				print("DIR: ", name)
			name = dir.get_next()
	else:
		print("DirAccess failed: ", DirAccess.get_open_error())
	# 抽取 silent 场景及其引用的骨架/贴图清单
	for t: String in [
		"res://scenes/creature_visuals/silent.tscn",
		"res://scenes/creature_visuals/silent.tscn.remap",
		"res://scenes/creature_visuals/silent.scn",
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
			print("EXTRACTED ", t, " (", buf.size(), " bytes) -> ", out)
		else:
			print("missing: ", t)
	quit()
