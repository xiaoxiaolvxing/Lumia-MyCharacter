#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""把候选图按文件名顺序拼成带标签的对比表（临时工具）。"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

src, out = Path(sys.argv[1]), Path(sys.argv[2])
cols = int(sys.argv[3]) if len(sys.argv) > 3 else 3
files = sorted(src.glob("*.png"), key=lambda p: p.name.lower())
if not files:
    sys.exit("没有候选图")

CW, CH, LAB = 430, 327, 26
rows = (len(files) + cols - 1) // cols
sheet = Image.new("RGB", (cols * CW + (cols + 1) * 4, rows * (CH + LAB) + (rows + 1) * 4), (20, 22, 30))
draw = ImageDraw.Draw(sheet)
try:
    font = ImageFont.truetype(r"C:\Windows\Fonts\msyh.ttc", 17)
except Exception:
    font = ImageFont.load_default()

for i, f in enumerate(files):
    c, r = i % cols, i // cols
    x, y = 4 + c * (CW + 4), 4 + r * (CH + LAB + 4)
    sheet.paste(Image.open(f).convert("RGB").resize((CW, CH), Image.LANCZOS), (x, y))
    draw.text((x + 4, y + CH + 3), f.stem, fill=(238, 238, 244), font=font)

sheet.save(out, "PNG")
print(f"{len(files)} 张 -> {out} ({sheet.width}x{sheet.height})")
