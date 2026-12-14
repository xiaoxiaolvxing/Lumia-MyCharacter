extends SceneTree
## 抽原版卡图 atlas tres，看原版 1x 卡图的区域尺寸。
const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out/card_portrait_probe"

func _init() -> void:
	DirAccess.make_dir_recursive_absolute(OUT)
	ProjectSettings.load_resource_pack(PCK, false)
	for t: String in [
		"res://images/atlases/card_atlas.sprites/ironclad/strike.tres",
		"res://images/atlases/card_atlas.sprites/ironclad/defend.tres",
	]:
		if FileAccess.file_exists(t):
			var f := FileAccess.open(t, FileAccess.READ)
			var txt := f.get_as_text()
			print("=== ", t, " ===")
			print(txt.substr(0, 600))
		else:
			print("MISSING ", t)
	quit()
