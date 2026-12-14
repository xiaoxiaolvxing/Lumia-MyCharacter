extends SceneTree
## 抽取原版 silent 猜拳手势 ctex：先读 .import 拿编译路径，再复制文件。
const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out/imported_hands"


func _init() -> void:
	ProjectSettings.load_resource_pack(PCK, false)
	for key: String in ["rock", "paper", "scissors", "point"]:
		var imp := "res://images/ui/hands/multiplayer_hand_silent_%s.png.import" % key
		var f := FileAccess.open(imp, FileAccess.READ)
		if f == null:
			print("missing import: ", imp)
			continue
		var text := f.get_as_text()
		f.close()
		var compiled := ""
		for line: String in text.split("\n"):
			line = line.strip_edges()
			if line.begins_with("path.bptc=") or line.begins_with("path="):
				compiled = line.split("=", true, 1)[1].strip_edges().trim_prefix("\"").trim_suffix("\"")
		if compiled == "":
			print("no path in: ", imp)
			continue
		print(key, " -> ", compiled)
		if FileAccess.file_exists(compiled):
			var g := FileAccess.open(compiled, FileAccess.READ)
			var buf := g.get_buffer(g.get_length())
			g.close()
			var out := OUT + "/silent_" + key + ".ctex"
			DirAccess.make_dir_recursive_absolute(out.get_base_dir())
			var w := FileAccess.open(out, FileAccess.WRITE)
			w.store_buffer(buf)
			w.close()
			print("  saved ", buf.size(), " bytes")
		else:
			print("  compiled missing")
	quit()
