extends SceneTree
const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
func _init() -> void:
	ProjectSettings.load_resource_pack(PCK, false)
	var f := FileAccess.open("res://images/ui/hands/multiplayer_hand_silent_rock.png.import", FileAccess.READ)
	print(f.get_as_text())
	f.close()
	quit()
