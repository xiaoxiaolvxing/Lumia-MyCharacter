extends SceneTree
## 找原版能量球资源：递归搜 images 下含 energy 的 png。

const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out"


func _scan(path: String, out_list: Array) -> void:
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
			_scan(full, out_list)
		elif n.contains("energy") and (n.ends_with(".png") or n.ends_with(".tres")):
			out_list.append(full)
		n = dir.get_next()


func _init() -> void:
	var ok := ProjectSettings.load_resource_pack(PCK, false)
	print("load_resource_pack: ", ok)
	var found: Array = []
	_scan("res://images", found)
	for f in found:
		print("FOUND: ", f)
		if f.ends_with(".png"):
			var t := load(f) as Texture2D
			if t != null:
				print("   size: ", t.get_width(), "x", t.get_height())
			var img: Image = t.get_image() if t != null else null
			if img != null:
				var out := OUT + "/" + f.trim_prefix("res://")
				DirAccess.make_dir_recursive_absolute(out.get_base_dir())
				img.save_png(out)
				print("   extracted -> ", out)
	quit()
