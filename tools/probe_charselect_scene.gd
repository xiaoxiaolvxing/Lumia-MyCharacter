extends SceneTree
## 探查原版选人界面场景：列出 char_select 目录 + 抽出场景文件。

const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out"


func _init() -> void:
	var ok := ProjectSettings.load_resource_pack(PCK, false)
	print("load_resource_pack: ", ok)
	var dir := DirAccess.open("res://scenes/screens/char_select")
	if dir == null:
		print("DirAccess failed: ", DirAccess.get_open_error())
		return
	dir.list_dir_begin()
	var n := dir.get_next()
	while n != "":
		print("FILE: ", n)
		n = dir.get_next()
	# 抽出所有 tscn
	var dir2 := DirAccess.open("res://scenes/screens/char_select")
	dir2.list_dir_begin()
	n = dir2.get_next()
	while n != "":
		if n.ends_with(".tscn"):
			var t := "res://scenes/screens/char_select/" + n
			var f := FileAccess.open(t, FileAccess.READ)
			if f != null:
				var buf := f.get_buffer(f.get_length())
				f.close()
				var out := OUT + "/" + t.trim_prefix("res://")
				DirAccess.make_dir_recursive_absolute(out.get_base_dir())
				var w := FileAccess.open(out, FileAccess.WRITE)
				w.store_buffer(buf)
				w.close()
				print("EXTRACTED ", t, " (", buf.size(), " bytes)")
		n = dir2.get_next()
	quit()
