extends SceneTree
## 递归扫 scenes/screens，抽出文件名含 select 的场景。

const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out"


func _scan(path: String) -> void:
	var dir := DirAccess.open(path)
	if dir == null:
		return
	dir.list_dir_begin()
	var n := dir.get_next()
	while n != "":
		if n == "." or n == "..":
			n = dir.get_next()
			continue
		var full := path + "/" + n
		if dir.current_is_dir():
			_scan(full)
		elif n.ends_with(".tscn") and n.contains("select"):
			var f := FileAccess.open(full, FileAccess.READ)
			if f != null:
				var buf := f.get_buffer(f.get_length())
				f.close()
				var out := OUT + "/" + full.trim_prefix("res://")
				DirAccess.make_dir_recursive_absolute(out.get_base_dir())
				var w := FileAccess.open(out, FileAccess.WRITE)
				w.store_buffer(buf)
				w.close()
				print("EXTRACTED ", full, " (", buf.size(), " bytes)")
		n = dir.get_next()


func _init() -> void:
	var ok := ProjectSettings.load_resource_pack(PCK, false)
	print("load_resource_pack: ", ok)
	_scan("res://scenes/screens")
	quit()
