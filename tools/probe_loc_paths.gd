extends SceneTree
const MOD_PCK := "D:/steam/steamapps/common/Slay the Spire 2/mods/MyCharacter/MyCharacter.pck"
func _init() -> void:
	ProjectSettings.load_resource_pack(MOD_PCK, false)
	var d := DirAccess.open("res://localization/zhs")
	if d != null:
		var files: PackedStringArray = d.GetFiles()
		print("VANILLA_DIR_COUNT ", files.size())
		for f in files:
			if f.contains("MYCHARACTER") or f.contains("my_character"):
				print("MOD_FILE_IN_VANILLA_DIR ", f)
	else:
		print("no vanilla dir")
	var d2 := DirAccess.open("res://MyCharacter/localization/zhs")
	if d2 != null:
		for f in d2.GetFiles():
			print("MOD_DIR_FILE ", f)
	quit()
