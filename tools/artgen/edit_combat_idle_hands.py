#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Repair the two prop-grip intersections on combat-idle candidate 1."""
from __future__ import annotations

import base64
import json
import sys
import time
import urllib.request
from pathlib import Path

from PIL import Image

import gen_front_clean as api

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "art" / "preview" / "combat_idle_v3" / "01_magnifier_ready_handfix.png"
OUTPUT = HERE / "art" / "preview" / "combat_idle_v3" / "01_magnifier_ready_handfix_gloves.png"
PROMPT = (
    "Edit this exact character illustration while preserving its composition, standing pose, face,"
    " hair, hat, outfit, proportions, colors, props, pure green background and 1024x1536 framing."
    " Make only two localized anatomy corrections. First, fix the right hand holding the magnifying"
    " glass: draw a natural anatomically clear five-finger grip around the narrow brass handle below"
    " the lens, with the thumb visibly opposing the fingers; the hand must grasp the handle, remain"
    " separate from the circular lens and not merge into the chest or tie. Keep the handle visibly"
    " continuous between the grip and lens. Second, fix the left hand at the notebook: draw a clear"
    " separate hand with five natural fingers visibly wrapping around the notebook's outer lower edge"
    " from the side, with a distinct wrist emerging from the white cuff; do not merge fingers, book"
    " cover, sleeve or torso. Preserve the current arm positions and notebook placement. Keep both"
    " repaired hands fully readable and correctly layered in front of their held objects. Do not"
    " alter any other part of the image."
)
NEGATIVE = (
    "fused hand, fused fingers, hand through object, fingers through book, disconnected magnifier"
    " handle, extra fingers, missing fingers, extra arms, changed pose, changed face, changed outfit,"
    " changed background, cropped figure, text, watermark"
)


def main() -> int:
    image = Image.open(SOURCE).convert("RGB")
    buffer = __import__("io").BytesIO()
    image.save(buffer, format="PNG")
    fields = {
        "model": api.MODEL,
        "prompt": PROMPT,
        "negative_prompt": NEGATIVE,
        "n": "1",
        "size": "1024x1536",
        "quality": "high",
        "output_format": "png",
    }
    request_args = (
        api.BASE_URL + "/images/edits",
        fields,
        "image",
        buffer.getvalue(),
        SOURCE.name,
    )
    for attempt in range(2):
        try:
            data = api.post_multipart(*request_args, timeout=300)
            item = data["data"][0]
            if item.get("b64_json"):
                result = base64.b64decode(item["b64_json"])
            else:
                with urllib.request.urlopen(item["url"], timeout=300) as response:
                    result = response.read()
            OUTPUT.write_bytes(result)
            edited = Image.open(OUTPUT).convert("RGBA")
            print(f"Saved {OUTPUT} size={edited.size} alpha={edited.getchannel('A').getextrema()}", flush=True)
            return 0
        except Exception as exc:  # noqa: BLE001
            detail = ""
            if hasattr(exc, "read"):
                try:
                    detail = exc.read().decode("utf-8", errors="replace")
                except Exception:  # noqa: BLE001
                    pass
            print(f"Edit attempt {attempt + 1} failed: {type(exc).__name__}: {exc} {detail}", flush=True)
            if attempt == 0:
                time.sleep(120 if getattr(exc, "code", None) == 524 else 15)
    return 1


if __name__ == "__main__":
    sys.exit(main())
