extends SceneTree
## 抽取原版能量计数器场景。

const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out"


func _init() -> void:
	ProjectSettings.load_resource_pack(PCK, false)
	var dir := DirAccess.open("res://scenes/combat/energy_counters")
	if dir == null:
		print("DirAccess failed: ", DirAccess.get_open_error())
		quit(1)
		return
	dir.list_dir_begin()
	var n := dir.get_next()
	while n != "":
		print("FILE: ", n)
		if n.ends_with(".tscn"):
			var t := "res://scenes/combat/energy_counters/" + n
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
		n = dir.get_next()
	quit()
