#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Key a pure-green combat portrait and crop it to a transparent sprite."""
from __future__ import annotations

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "art" / "preview" / "combat_v2" / "02_detective_focus.png"
OUTPUT = HERE.parent.parent / "MyCharacter" / "images" / "charui" / "lumia_combat_static.png"
PREVIEW = HERE / "art" / "preview" / "combat_v2" / "02_detective_focus_cyan.png"
LOW_KEY_DISTANCE = 48.0
HIGH_KEY_DISTANCE = 132.0
ALPHA_THRESHOLD = 12
PADDING = 12


def main() -> None:
    source = np.asarray(Image.open(SOURCE).convert("RGB"), dtype=np.float32)
    height, width, _ = source.shape

    patches = np.concatenate(
        [
            source[:24, :24].reshape(-1, 3),
            source[:24, -24:].reshape(-1, 3),
            source[-24:, :24].reshape(-1, 3),
            source[-24:, -24:].reshape(-1, 3),
        ],
        axis=0,
    )
    green = np.median(patches, axis=0)
    distance = np.sqrt(np.sum((source - green) ** 2, axis=2))
    alpha = np.clip(
        (distance - LOW_KEY_DISTANCE) / (HIGH_KEY_DISTANCE - LOW_KEY_DISTANCE) * 255.0,
        0.0,
        255.0,
    )

    keyed = source.copy()
    # Reduce green spill only on partially transparent boundary pixels.
    edge_strength = 1.0 - alpha / 255.0
    green_excess = np.maximum(0.0, keyed[:, :, 1] - np.maximum(keyed[:, :, 0], keyed[:, :, 2]))
    keyed[:, :, 1] -= green_excess * edge_strength * 0.82
    rgba = np.dstack((np.clip(keyed, 0, 255), alpha)).astype(np.uint8)
    rgba[alpha <= 1, :3] = 0

    mask = Image.fromarray(alpha.astype(np.uint8), mode="L")
    bounds = mask.point(lambda value: 255 if value >= ALPHA_THRESHOLD else 0).getbbox()
    if bounds is None:
        raise ValueError("Chroma key removed the entire candidate")

    left, top, right, bottom = bounds
    bounds = (
        max(0, left - PADDING),
        max(0, top - PADDING),
        min(width, right + PADDING),
        min(height, bottom + PADDING),
    )
    sprite = Image.fromarray(rgba, mode="RGBA").crop(bounds)
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    sprite.save(OUTPUT, optimize=True)

    cyan = Image.new("RGBA", sprite.size, (0, 220, 255, 255))
    cyan.alpha_composite(sprite)
    PREVIEW.parent.mkdir(parents=True, exist_ok=True)
    cyan.save(PREVIEW, optimize=True)

    print(f"estimated_green={tuple(round(float(v), 1) for v in green)}")
    print(f"source_bounds={bounds} output_size={sprite.size}")
    print(f"alpha_extrema={sprite.getchannel('A').getextrema()}")
    print(f"sprite={OUTPUT}")
    print(f"edge_preview={PREVIEW}")


if __name__ == "__main__":
    main()
