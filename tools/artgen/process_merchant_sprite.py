#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Crop the chosen merchant sprite to its transparent silhouette."""
from __future__ import annotations

from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "art" / "preview" / "merchant_v2" / "02_ledger_review.png"
OUTPUT = HERE.parent.parent / "MyCharacter" / "images" / "charui" / "lumia_merchant.png"
ALPHA_THRESHOLD = 16
PADDING = 8


def main() -> None:
    image = Image.open(SOURCE).convert("RGBA")
    alpha = image.getchannel("A")
    bounds = alpha.point(lambda value: 255 if value >= ALPHA_THRESHOLD else 0).getbbox()
    if bounds is None:
        raise ValueError("Selected merchant image is fully transparent")

    left, top, right, bottom = bounds
    bounds = (
        max(0, left - PADDING),
        max(0, top - PADDING),
        min(image.width, right + PADDING),
        min(image.height, bottom + PADDING),
    )
    sprite = image.crop(bounds)
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    sprite.save(OUTPUT, optimize=True)
    print(f"source_bounds={bounds} source_size={sprite.size}")
    print(f"output={OUTPUT} size={sprite.size} alpha={sprite.getchannel('A').getextrema()}")


if __name__ == "__main__":
    main()
