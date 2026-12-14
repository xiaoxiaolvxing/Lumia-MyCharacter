# -*- coding: utf-8 -*-
"""猜拳手势规格化：裁边到内容 bbox → 等比缩放适配 424x1200 → 底部对齐居中。
产出 4 张正式 PNG + 1 张 QC 拼图（对照原版 silent）。
用法：python.exe normalize_hands.py
"""
import os

from PIL import Image

BASE = os.path.dirname(os.path.abspath(__file__))
HANDS_DIR = os.path.join(BASE, "..", "..", "MyCharacter", "images", "ui", "hands")
REF_DIR = r"D:\STS2Mods\_pck_out\imported_hands"
CANVAS = (424, 1200)
GESTURES = ["rock", "paper", "scissors", "point"]


def normalize(src: str, dst: str) -> Image.Image:
    im = Image.open(src).convert("RGBA")
    bbox = im.getbbox()  # 基于 alpha 的内容包围盒
    im = im.crop(bbox)
    # 等比缩放：目标高约 1150（原版手臂从底边伸入，顶部留少量余量）
    target_h = 1150
    scale = target_h / im.height
    target_w = max(1, round(im.width * scale))
    im = im.resize((target_w, target_h), Image.LANCZOS)
    # 画布底对齐、水平居中
    canvas = Image.new("RGBA", CANVAS, (0, 0, 0, 0))
    x = (CANVAS[0] - im.width) // 2
    y = CANVAS[1] - im.height
    canvas.alpha_composite(im, (x, y))
    canvas.save(dst)
    print(f"normalized {os.path.basename(dst)}: content {target_w}x{target_h} at ({x},{y})")
    return canvas


def main() -> None:
    normalized = {}
    for g in GESTURES:
        src = os.path.join(HANDS_DIR, f"multiplayer_hand_mycharacter-my_character_{g}.png")
        dst = src  # 原位覆盖
        normalized[g] = normalize(src, dst)
    # QC 拼图：上排原版 silent，下排露弥娅
    ref_row = [Image.open(os.path.join(REF_DIR, f"silent_{g}.png")).convert("RGBA")
               for g in GESTURES]
    w, h = CANVAS
    sheet = Image.new("RGBA", (w * 4 + 50, h * 2 + 30), (40, 44, 60, 255))
    for i, im in enumerate(ref_row):
        sheet.alpha_composite(im, (10 + i * (w + 10), 10))
    for i, g in enumerate(GESTURES):
        sheet.alpha_composite(normalized[g], (10 + i * (w + 10), h + 20))
    qc = os.path.join(BASE, "art", "visuals", "hands_qc.png")
    sheet.save(qc)
    print("QC sheet:", qc)


if __name__ == "__main__":
    main()
