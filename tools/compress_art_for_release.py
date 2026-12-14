"""发布打包前的美术资源压缩（2026-12-14）。

规则（保守等比缩放，只缩"明显超出显示需要"的图）：
- card_portraits/big/*.png：长边 > 720 的按 50% 缩小（游戏显示宽 500）；
- events/*.png：3440 宽的宽幅事件图按 50% 缩小（1720×808 仍高于任何显示窗口）；
- anim/*_sheet.png：动画序列帧表按 50% 缩小（同步修改 anim_spriteframes.tres
  的 region 坐标与 mycharacter.tscn 的 scale，渲染结果逐像素一致）；
- 其余目录（creature_visuals / charui / powers / relics / ui / potions / cards）
  已在规格内或是玩家精确调过 scale 的贴图，一律不动。

原图备份：D:\\STS2Mods\\_backup_MyCharacter_images\\images_original
"""

from pathlib import Path
from PIL import Image

ROOT = Path(r"D:\STS2Mods\MyCharacter\MyCharacter\images")

def resize_in_place(p: Path, factor: float) -> tuple[str, int, int]:
    img = Image.open(p)
    w, h = img.size
    nw, nh = round(w * factor), round(h * factor)
    if nw >= w:
        return ("skip", w, h)
    old = p.stat().st_size
    out = img.resize((nw, nh), Image.LANCZOS)
    # 保留原模式（含透明通道），重新编码并优化
    out.save(p, optimize=True)
    new = p.stat().st_size
    return (f"{w}x{h} -> {nw}x{nh}, {old//1024}KB -> {new//1024}KB", old, new)

def run_folder(folder: Path, factor: float):
    total_old = total_new = 0
    for p in sorted(folder.glob("*.png")):
        if p.name.endswith(".import"):
            continue
        msg, old, new = resize_in_place(p, factor)
        total_old += old
        total_new += new
        print(f"{p.name}: {msg}")
    print(f"== {folder.name}: {total_old//1024//1024}MB -> {total_new//1024//1024}MB")

print("---- card_portraits/big ----")
run_folder(ROOT / "card_portraits" / "big", 0.5)
print("---- events ----")
run_folder(ROOT / "events", 0.5)
print("---- anim ----")
run_folder(ROOT / "anim", 0.5)
print("done")
