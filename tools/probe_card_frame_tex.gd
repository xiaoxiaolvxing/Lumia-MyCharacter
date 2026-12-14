extends SceneTree
## 导出原版红色卡框贴图（AtlasTexture region），用于 HSV 换色预览。

const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_video/card_frame_probe"


func _init() -> void:
	var ok := ProjectSettings.load_resource_pack(PCK, false)
	print("load_resource_pack: ", ok)
	DirAccess.make_dir_recursive_absolute(OUT)
	var base := "res://images/atlases/ui_atlas.sprites/card/"
	var d := DirAccess.open(base)
	if d != null:
		d.list_dir_begin()
		var n := d.get_next()
		while n != "":
			if n.contains("frame") or n.contains("back"):
				print("FILE: ", n)
			n = d.get_next()
	for f in ["card_frame_attack_s.tres", "card_frame_skill_s.tres", "card_frame_power_s.tres",
			"card_frame_ancient_s.tres", "card_frame_quest_s.tres"]:
		var at := load(base + f) as AtlasTexture
		if at == null:
			print("LOAD FAILED: ", f)
			continue
		var src: Texture2D = at.atlas
		if src == null:
			print("NO ATLAS: ", f)
			continue
		var img: Image = src.get_image()
		if img == null:
			print("NO IMAGE: ", f)
			continue
		if img.is_compressed():
			var err := img.decompress()
			print("DECOMPRESS ", f, " err=", err, " format=", img.get_format())
		if img.is_compressed():
			img.convert(Image.FORMAT_RGBA8)
		var r: Rect2 = at.region
		var ri := Rect2i(int(r.position.x), int(r.position.y), int(r.size.x), int(r.size.y))
		var sub: Image = img.get_region(ri)
		var out: String = OUT + "/" + f.replace(".tres", ".png")
		sub.save_png(out)
		print("EXTRACTED ", f, " region=", ri, " atlas=", img.get_size(), " -> ", out)
	quit()
