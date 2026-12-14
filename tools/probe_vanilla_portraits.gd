extends SceneTree
## 枚举原版卡图目录并抽取一张原版卡图测量尺寸。
const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_pck_out/card_portrait_probe"

func _init() -> void:
	DirAccess.make_dir_recursive_absolute(OUT)
	ProjectSettings.load_resource_pack(PCK, false)
	var root := "res://images/packed/card_portraits"
	var dir := DirAccess.open(root)
	if dir == null:
		print("cannot open ", root); quit(); return
	dir.list_dir_begin()
	var n := dir.get_next()
	var pools := []
	while n != "":
		if dir.current_is_dir(): pools.append(n)
		n = dir.get_next()
	print("POOLS: ", pools)
	for pool: String in pools:
		var d2 := DirAccess.open(root + "/" + pool)
		if d2 == null: continue
		d2.list_dir_begin()
		var m := d2.get_next()
		var cnt := 0
		while m != "":
			if m.ends_with(".png") and cnt < 2:
				var f := FileAccess.open(root + "/" + pool + "/" + m, FileAccess.READ)
				if f != null:
					var data := f.get_buffer(f.get_length())
					var out := OUT + "/vanilla_" + pool + "_" + m
					var o := FileAccess.open(out, FileAccess.WRITE)
					o.store_buffer(data); o.close()
					print("EXTRACTED ", pool, "/", m, " ", data.size(), " bytes")
					cnt += 1
			m = d2.get_next()
	quit()
