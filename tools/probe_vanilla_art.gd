extends SceneTree
# 抽原版各角色卡图（经 ResourceLoader 正常导入），导出 png 并打印尺寸。
const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out/card_portrait_probe/vanilla"

func _init() -> void:
	print("PROBE START")
	DirAccess.make_dir_recursive_absolute(OUT)
	var ok = ProjectSettings.load_resource_pack(PCK, false)
	print("PACK LOADED: ", ok)
	var pools := ["ironclad", "silent", "defect", "necrobinder", "regent", "fool"]
	for pool in pools:
		print("POOL: ", pool)
		var root: String = "res://images/packed/card_portraits/" + pool
		var dir := DirAccess.open(root)
		if dir == null:
			print("NOPOOL ", pool)
			continue
		dir.list_dir_begin()
		var n := dir.get_next()
		var cnt := 0
		var shown := 0
		while n != "":
			if shown < 4:
				print("  ENTRY ", pool, ": ", n)
				shown += 1
			if n.ends_with(".png.import") and cnt < 2:
				var path: String = root + "/" + n.trim_suffix(".import")
				print("LOADING ", path)
				var tex = load(path)
				print("LOADED ", tex)
				var tex2 = tex as Texture2D
				if tex2 != null:
					var img := tex2.get_image()
					var out: String = OUT + "/" + pool + "_" + n.trim_suffix(".import")
					img.save_png(out)
					print("OK ", pool, "/", n, " size=", tex2.get_size())
					cnt += 1
				else:
					print("LOADFAIL ", path)
			n = dir.get_next()
	quit()
