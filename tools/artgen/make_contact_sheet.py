#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""把某批卡图拼成一张联络表（contact sheet），方便整批肉眼过一遍。

用法：python make_contact_sheet.py --out art/batch1_sheet.png --only slug1,slug2,...
"""
from __future__ import annotations

import argparse
import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
BIG = HERE.parent.parent / "MyCharacter" / "images" / "card_portraits" / "big"

COLS = 5
CELL_W, CELL_H = 360, 274
LABEL_H = 26
PAD = 8


def load_font(size: int):
    for name in ("msyh.ttc", "arial.ttf", "segoeui.ttf"):
        path = Path(r"C:\Windows\Fonts") / name
        if path.exists():
            try:
                return ImageFont.truetype(str(path), size)
            except Exception:
                continue
    return ImageFont.load_default()


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", required=True)
    ap.add_argument("--only", required=True)
    args = ap.parse_args()

    data = json.loads((HERE / "cards.json").read_text(encoding="utf-8"))
    by_slug = {c["slug"]: c for c in data["cards"]}
    slugs = [s.strip() for s in args.only.split(",") if s.strip()]

    rows = (len(slugs) + COLS - 1) // COLS
    width = COLS * CELL_W + (COLS + 1) * PAD
    height = rows * (CELL_H + LABEL_H) + (rows + 1) * PAD
    sheet = Image.new("RGB", (width, height), (22, 24, 34))
    draw = ImageDraw.Draw(sheet)
    font = load_font(16)

    for i, slug in enumerate(slugs):
        card = by_slug[slug]
        col, row = i % COLS, i // COLS
        x = PAD + col * (CELL_W + PAD)
        y = PAD + row * (CELL_H + LABEL_H + PAD)
        src = BIG / f"{slug}.png"
        if not src.exists():
            draw.text((x + 6, y + 6), f"MISSING {slug}", fill=(255, 90, 90), font=font)
            continue
        sheet.paste(Image.open(src).convert("RGB").resize((CELL_W, CELL_H), Image.LANCZOS), (x, y))
        mark = "★" if card.get("has_character") else " "
        label = f"#{card['number']} {card['title']} {mark}"
        draw.text((x + 4, y + CELL_H + 3), label, fill=(232, 232, 240), font=font)

    out = HERE / args.out
    out.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(out, "PNG", optimize=True)
    print(f"{len(slugs)} 张 -> {out}  ({sheet.width}x{sheet.height})")


if __name__ == "__main__":
    main()
