"""只压缩卡面大图（发布用），排除指定的先古卡。

规则：card_portraits/big/*.png 按 50% 等比缩小（游戏显示宽 500）；
排除 EXCLUDE 中的先古卡，保持原始分辨率。
其余目录一律不动（已从备份恢复原图）。
"""

from pathlib import Path
from PIL import Image

ROOT = Path(r"D:\STS2Mods\MyCharacter\MyCharacter\images\card_portraits\big")
EXCLUDE = {"ancient_edict.png", "reopen_case.png"}

total_old = total_new = 0
for p in sorted(ROOT.glob("*.png")):
    if p.name in EXCLUDE:
        print(f"{p.name}: SKIP (先古卡保持原分辨率)")
        continue
    img = Image.open(p)
    w, h = img.size
    nw, nh = round(w * 0.5), round(h * 0.5)
    if nw >= w:
        print(f"{p.name}: skip (已在规格内 {w}x{h})")
        continue
    old = p.stat().st_size
    out = img.resize((nw, nh), Image.LANCZOS)
    out.save(p, optimize=True)
    new = p.stat().st_size
    total_old += old
    total_new += new
    print(f"{p.name}: {w}x{h} -> {nw}x{nh}, {old//1024}KB -> {new//1024}KB")

print(f"== total: {total_old//1024//1024}MB -> {total_new//1024//1024}MB")
