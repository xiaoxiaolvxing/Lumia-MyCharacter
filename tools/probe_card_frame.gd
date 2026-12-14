extends SceneTree
## 探查原版卡框材质与 HSV shader：导出 shader 源码、材质文本、卡框贴图。

const PCK := "D:/steam/steamapps/common/Slay the Spire 2/SlayTheSpire2.pck"
const OUT := "D:/STS2Mods/_video/card_frame_probe"


func _save_text(name: String, txt: String) -> void:
	var f := FileAccess.open(OUT + "/" + name, FileAccess.WRITE)
	if f != null:
		f.store_string(txt)
		f.close()
	print("SAVED ", name, " (", txt.length(), " chars)")


func _scan(path: String, found: Array) -> void:
	var dir := DirAccess.open(path)
	if dir == null:
		return
	dir.list_dir_begin()
	var n := dir.get_next()
	while n != "":
		if n == "." or n == "..":
			n = dir.get_next()
			continue
		var full := path + "/" + n
		if dir.current_is_dir():
			_scan(full, found)
		elif (n.contains("frame") or n.contains("card_back")) and (n.ends_with(".png") or n.ends_with(".tres")):
			found.append(full)
		n = dir.get_next()


func _init() -> void:
	var ok := ProjectSettings.load_resource_pack(PCK, false)
	print("load_resource_pack: ", ok)
	DirAccess.make_dir_recursive_absolute(OUT)

	var sh := load("res://shaders/hsv.gdshader") as Shader
	if sh != null:
		_save_text("hsv.gdshader", sh.code)
		print("=== HSV SHADER ===\n", sh.code)
	else:
		print("hsv shader load FAILED")

	var matpath := "res://materials/cards/frames/card_frame_red_mat.tres"
	var txt := FileAccess.get_file_as_string(matpath)
	print("=== MAT TEXT (", txt.length(), ") ===")
	if txt.length() > 0:
		_save_text("card_frame_red_mat.tres.txt", txt)
		print(txt.substr(0, 2000))
	var mat := load(matpath) as ShaderMaterial
	if mat != null:
		print("MAT loaded, shader=", mat.shader)
		var params := mat.shader.code if mat.shader != null else ""
		print("SHADER UNIFORMS:\n", params)

	var found: Array = []
	_scan("res://images", found)
	for f in found:
		print("FOUND: ", f)
		if f.ends_with(".png"):
			var t := load(str(f)) as Texture2D
			if t != null:
				var img: Image = t.get_image()
				if img != null:
					var out: String = OUT + "/" + str(f).trim_prefix("res://").replace("/", "__")
					img.save_png(out)
					print("   extracted ", img.get_width(), "x", img.get_height(), " -> ", out)
	quit()
