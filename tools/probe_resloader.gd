extends SceneTree
const MOD_PCK := "D:/steam/steamapps/common/Slay the Spire 2/mods/MyCharacter/MyCharacter.pck"
func _init() -> void:
	ProjectSettings.load_resource_pack(MOD_PCK, false)
	for p: String in [
		"res://MyCharacter/localization/zhs/events.json",
		"res://MyCharacter/localization/zhs/characters.json",
		"res://MyCharacter/localization/zhs/static_hover_tips.json",
	]:
		print("FA=", FileAccess.file_exists(p), " RL=", ResourceLoader.exists(p, ""), " ", p)
	quit()
