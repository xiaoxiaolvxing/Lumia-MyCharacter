extends SceneTree
const MOD_PCK := "D:/steam/steamapps/common/Slay the Spire 2/mods/MyCharacter/MyCharacter.pck"
func _init() -> void:
	print("LOAD: ", ProjectSettings.load_resource_pack(MOD_PCK, false))
	for p: String in ["res://MyCharacter/localization/zhs/events.json", "res://MyCharacter/localization/eng/events.json"]:
		if FileAccess.file_exists(p):
			var f := FileAccess.open(p, FileAccess.READ)
			var data = JSON.parse_string(f.get_as_text())
			var keys: int = (data as Dictionary).size()
			var probe: String = (data as Dictionary).get("MYCHARACTER-NOTARY_TYPO_DOCKET.pages.FIND_TYPOS.description", "缺失")
			print("OK ", p, " keys=", keys, " 抽验=", probe.left(20))
		else:
			print("MISSING ", p)
	quit()
