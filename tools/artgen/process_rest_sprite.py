#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Crop and size the approved rest-site sprite for BaseLib's Sprite2D conversion."""
from __future__ import annotations

from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "art" / "preview" / "rest_site" / "01_notebook_log.png"
OUTPUT = HERE.parent.parent / "MyCharacter" / "images" / "charui" / "lumia_rest_site.png"
TARGET_HEIGHT = 620
ALPHA_THRESHOLD = 16
PADDING = 8


def main() -> None:
    image = Image.open(SOURCE).convert("RGBA")
    alpha = image.getchannel("A")
    bounds = alpha.point(lambda value: 255 if value >= ALPHA_THRESHOLD else 0).getbbox()
    if bounds is None:
        raise ValueError("The edited rest-site sprite is fully transparent")

    left, top, right, bottom = bounds
    bounds = (
        max(0, left - PADDING),
        max(0, top - PADDING),
        min(image.width, right + PADDING),
        min(image.height, bottom + PADDING),
    )
    cropped = image.crop(bounds)
    target_width = round(cropped.width * TARGET_HEIGHT / cropped.height)
    sprite = cropped.resize((target_width, TARGET_HEIGHT), Image.Resampling.LANCZOS)
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    sprite.save(OUTPUT, optimize=True)
    print(f"source_bounds={bounds} source_size={cropped.size}")
    print(f"output={OUTPUT} size={sprite.size} alpha={sprite.getchannel('A').getextrema()}")


if __name__ == "__main__":
    main()
