#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Create a furniture-free rest-site sprite from the selected text-generated pose."""
from __future__ import annotations

import base64
import io
import json
import sys
from pathlib import Path
from urllib.request import urlopen

from PIL import Image

import gen_front_clean as api

HERE = Path(__file__).resolve().parent
SOURCE = HERE / "art" / "preview" / "rest_site" / "01_notebook_sit.png"
OUTPUT = HERE / "art" / "preview" / "rest_site" / "01_notebook_log.png"
PROMPT = (
    "Edit this exact illustration into an isolated character sprite for a game rest-site. "
    "Preserve Lumia's identity, face, white hair with pale-blue inner streaks, detective cap and "
    "paper talisman, ivory and dark-indigo capelet, white shirt, red tie, navy pleated skirt, "
    "mismatched stockings, boots, pocket watch, magnifying glass, open notebook, and relaxed "
    "seated pose. Keep the full figure from cap to boot soles visible. Remove the entire wooden "
    "bench, all stacked books, the room, arches, floor, papers, scenery, and all background "
    "lighting. The game background already provides a horizontal campfire log directly under her; "
    "keep her hips at the same seated height so she appears to sit on that in-game log, with both "
    "legs naturally hanging in front. Do not draw any replacement furniture, log, campfire, ground, "
    "shadow, or background. Output a true transparent alpha background, with clean antialiased "
    "edges around pale hair, white fabric, cape, and boots."
)


def main() -> int:
    if not SOURCE.is_file():
        raise FileNotFoundError(SOURCE)

    image = Image.open(SOURCE).convert("RGB")
    buffer = io.BytesIO()
    image.save(buffer, format="PNG")
    fields = {
        "model": api.MODEL,
        "prompt": PROMPT,
        "negative_prompt": (
            "bench, stool, furniture, books, room, wall, floor, paper on floor, scenery, "
            "background, opaque background, ground shadow, campfire, logs, cropped head, cropped "
            "boots, extra limbs, bad anatomy, watermark, text"
        ),
        "n": "1",
        "size": "1024x1536",
        "quality": "high",
        "background": "transparent",
        "output_format": "png",
    }
    response = api.post_multipart(
        api.BASE_URL + "/images/edits",
        fields,
        "image",
        buffer.getvalue(),
        SOURCE.name,
        timeout=300,
    )
    item = response["data"][0]
    if item.get("b64_json"):
        data = base64.b64decode(item["b64_json"])
    elif item.get("url"):
        with urlopen(item["url"], timeout=300) as result:
            data = result.read()
    else:
        raise RuntimeError(json.dumps(response, ensure_ascii=False)[:500])
    OUTPUT.write_bytes(data)
    result = Image.open(io.BytesIO(data))
    print(f"Saved {OUTPUT} size={result.size} mode={result.mode}")
    if result.mode == "RGBA":
        print(f"alpha_extrema={result.getchannel('A').getextrema()} bbox={result.getchannel('A').getbbox()}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
