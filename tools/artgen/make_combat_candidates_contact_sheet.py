#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Build a numbered overview of all generated combat idle candidates."""
from __future__ import annotations

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

HERE = Path(__file__).resolve().parent
ROOT = HERE / "art" / "preview"
OUTPUT = ROOT / "combat_candidates_all.png"
CANDIDATES = [
    ("combat_v2/01_alert_ready.png", "v2-01 alert ready"),
    ("combat_v2/02_detective_focus.png", "v2-02 detective focus"),
    ("combat_v2/03_cane_strike_recover.png", "v2-03 cane recovery"),
    ("combat_idle_v3/01_magnifier_ready.png", "v3-04 magnifier ready"),
    ("combat_idle_v3/01_magnifier_ready_handfix.png", "v3-05 hand-fixed"),
    ("combat_idle_v3/02_notebook_guard.png", "v3-06 notebook guard"),
    ("combat_idle_v3/03_wisp_watch.png", "v3-07 wisp watch"),
    ("combat_idle_v4/01_magnifier_hand_separated.png", "v4-08 separated grip"),
    ("combat_idle_v4/02_notebook_two_hands_clear.png", "v4-09 two-hand notebook"),
    ("combat_idle_v4/03_watch_idle_clear_silhouette.png", "v4-10 watch idle"),
    ("combat_idle_six/01_notebook_held_low.png", "six-11 notebook low"),
    ("combat_idle_six/02_magnifier_at_side.png", "six-12 magnifier side"),
    ("combat_idle_six/03_watch_check.png", "six-13 watch check"),
    ("combat_idle_six/04_book_against_torso.png", "six-14 book at torso"),
    ("combat_idle_six/05_gentle_side_guard.png", "six-15 side guard"),
    ("combat_idle_six/06_spirit_glance.png", "six-16 spirit glance"),
    ("combat_idle_redo/magnifier_notebook_idle.png", "redo-17 magnifier + book"),
]

CELL_W = 320
CELL_H = 510
COLS = 4
HEADER_H = 46
PAD = 10


def main() -> None:
    font = ImageFont.load_default()
    rows = (len(CANDIDATES) + COLS - 1) // COLS
    sheet = Image.new("RGB", (COLS * CELL_W, rows * CELL_H), (29, 33, 40))
    draw = ImageDraw.Draw(sheet)

    for index, (relative, label) in enumerate(CANDIDATES, 1):
        path = ROOT / relative
        if not path.is_file():
            raise FileNotFoundError(path)
        image = Image.open(path).convert("RGBA")
        image.thumbnail((CELL_W - 2 * PAD, CELL_H - HEADER_H - PAD), Image.Resampling.LANCZOS)
        col = (index - 1) % COLS
        row = (index - 1) // COLS
        x0, y0 = col * CELL_W, row * CELL_H
        draw.text((x0 + PAD, y0 + 8), f"{index:02d}  {label}", fill=(245, 246, 248), font=font)
        x = x0 + (CELL_W - image.width) // 2
        y = y0 + HEADER_H + (CELL_H - HEADER_H - image.height) // 2
        tile = Image.new("RGBA", image.size, (0, 255, 0, 255))
        tile.alpha_composite(image)
        sheet.paste(tile.convert("RGB"), (x, y))

    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    sheet.save(OUTPUT, optimize=True)
    print(f"Created {OUTPUT} ({len(CANDIDATES)} candidates, {sheet.size[0]}x{sheet.size[1]})")


if __name__ == "__main__":
    main()
