extends SceneTree
# 从部署的 mod pck 里抽卡图验证新旧落盘。
const MOD_PCK := "D:/steam/steamapps/common/Slay the Spire 2/mods/MyCharacter/MyCharacter.pck"
const OUT := "D:/STS2Mods/_pck_out/deployed_art_check"

func _init() -> void:
	DirAccess.make_dir_recursive_absolute(OUT)
	print("LOAD: ", ProjectSettings.load_resource_pack(MOD_PCK, false))
	var samples := ["cane_strike", "coat_cover", "clue_chain", "magnifier_focus", "footprint_tracing", "exorcist_blow"]
	for s in samples:
		var path: String = "res://MyCharacter/images/card_portraits/big/" + s + ".png"
		var tex = load(path)
		if tex == null:
			print("FAIL ", s)
			continue
		var img = (tex as Texture2D).get_image()
		img.save_png(OUT + "/" + s + ".png")
		print("OK ", s, " size=", tex.get_size())
	quit()
