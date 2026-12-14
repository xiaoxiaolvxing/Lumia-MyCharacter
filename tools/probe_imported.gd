extends SceneTree
const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out"
func _init() -> void:
	ProjectSettings.load_resource_pack(PCK, false)
	for t: String in [
		"res://.godot/imported/silent.atlas-46990217b356d22b4cd3471fdb3c4d7a.spatlas",
		"res://.godot/imported/silent.png-532f26487787523b822e8e427d84a24f.ctex",
		"res://.godot/imported/silent.skel-6b655a4fd5b64cebd28f191d15f9cfc4.spskel",
	]:
		if FileAccess.file_exists(t):
			var f := FileAccess.open(t, FileAccess.READ)
			var buf := f.get_buffer(f.get_length())
			f.close()
			var out := OUT + "/imported/" + t.get_file()
			DirAccess.make_dir_recursive_absolute(out.get_base_dir())
			var w := FileAccess.open(out, FileAccess.WRITE)
			w.store_buffer(buf)
			w.close()
			print("EXTRACTED ", t, " (", buf.size(), " bytes)")
		else:
			print("missing: ", t)
	quit()
