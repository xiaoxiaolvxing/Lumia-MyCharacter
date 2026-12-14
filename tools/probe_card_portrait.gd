extends SceneTree
## 探查原版卡牌 portrait 的窗口尺寸与拉伸模式，并抽取一张原版卡图对照。
## 用法：Godot --headless --path MyCharacter -s res://tools/probe_card_portrait.gd

const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out/card_portrait_probe"


func _init() -> void:
	DirAccess.make_dir_recursive_absolute(OUT)
	var ok := ProjectSettings.load_resource_pack(PCK, false)
	print("load_resource_pack: ", ok)

	var targets: Array[String] = [
		"res://scenes/cards/card.tscn",
		"res://scenes/cards/card.scn",
		"res://scenes/cards/card.tscn.remap",
		"res://images/packed/card_portraits/ironclad/strike.png",
		"res://images/packed/card_portraits/ironclad/defend.png",
	]
	for t: String in targets:
		if FileAccess.file_exists(t):
			var f := FileAccess.open(t, FileAccess.READ)
			var data := f.get_buffer(f.get_length())
			var out := OUT + "/" + t.replace("res://", "").replace("/", "_")
			var o := FileAccess.open(out, FileAccess.WRITE)
			o.store_buffer(data)
			o.close()
			print("EXTRACTED ", t, " -> ", out, " (", data.size(), " bytes)")
		else:
			print("MISSING ", t)
	quit()
