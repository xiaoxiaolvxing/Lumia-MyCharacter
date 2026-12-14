extends SceneTree
## 抽原版卡图的 .import 对照导入参数。
const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out/card_portrait_probe"

func _init() -> void:
	DirAccess.make_dir_recursive_absolute(OUT)
	ProjectSettings.load_resource_pack(PCK, false)
	for t: String in [
		"res://images/packed/card_portraits/ironclad/strike.png.import",
		"res://images/packed/card_portraits/ironclad/strike.png",
	]:
		if FileAccess.file_exists(t):
			var f := FileAccess.open(t, FileAccess.READ)
			var data := f.get_buffer(f.get_length())
			var out := OUT + "/vanilla_" + t.get_file()
			var o := FileAccess.open(out, FileAccess.WRITE)
			o.store_buffer(data); o.close()
			print("EXTRACTED ", t, " ", data.size())
		else:
			print("MISSING ", t)
	quit()
