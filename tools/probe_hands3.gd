extends SceneTree
const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out/imported_hands"
func _init() -> void:
	ProjectSettings.load_resource_pack(PCK, false)
	for key: String in ["rock", "paper", "scissors", "point"]:
		var tex: Texture2D = load("res://images/ui/hands/multiplayer_hand_silent_%s.png" % key)
		if tex == null:
			print("load failed: ", key)
			continue
		var img: Image = tex.get_image()
		var out := OUT + "/silent_" + key + ".png"
		DirAccess.make_dir_recursive_absolute(OUT)
		img.save_png(out)
		print("saved ", key, " ", img.get_size())
	quit()
