#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate a fresh full-body combat-idle candidate from text only."""
from __future__ import annotations

import base64
import json
import sys
import urllib.request
from pathlib import Path

import gen_front_clean as api

HERE = Path(__file__).resolve().parent
OUT_DIR = HERE / "art" / "preview" / "combat_idle_redo"
OUT_FILE = OUT_DIR / "magnifier_notebook_idle.png"

PROMPT = (
    "Polished 2D anime game illustration of one full-body petite teenage girl detective, standing"
    " upright in a calm ready-for-battle idle pose, three-quarter view facing right. White hair with"
    " pale-blue inner streaks in a high side ponytail, one bright cyan eye and one violet eye, a"
    " dark detective cap with paper talisman, short ivory-white and dark-indigo capelet, white"
    " shirt, red tie, navy pleated skirt, mismatched black and white fingerless gloves, one dark and"
    " one white thigh-high stocking, lace-up boots, antique brass pocket watches on her belt. She"
    " naturally holds a brass magnifying glass in her right hand and an open notebook in her left"
    " hand. Relaxed shoulders, feet planted close to shoulder width, gentle weight shift, composed"
    " confident expression. Natural readable anatomy. Vertical 2:3 composition, entire hat and both"
    " boot soles visible with comfortable empty margin above and below. Clean polished anime linework"
    " with soft cel shading, restrained indigo and warm gold accents. Solid flat bright green"
    " background."
)
NEGATIVE = (
    "action swing, lunging, jumping, extreme pose, close-up, cropped hat, cropped legs, cropped boots,"
    " fused hands, tangled fingers, extra fingers, missing fingers, extra arms, bad anatomy, scenery,"
    " shadows, gradient background, text, watermark, realistic photo, 3d render"
)


def main() -> int:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    payload = {
        "model": api.MODEL,
        "prompt": PROMPT,
        "negative_prompt": NEGATIVE,
        "n": 1,
        "size": "1024x1536",
        "quality": "high",
        "output_format": "png",
    }
    request = urllib.request.Request(
        api.BASE_URL + "/images/generations",
        data=json.dumps(payload, ensure_ascii=False).encode("utf-8"),
        headers=api.HEADERS,
        method="POST",
    )
    with urllib.request.urlopen(request, timeout=300) as response:
        data = json.loads(response.read().decode("utf-8"))
    item = data["data"][0]
    if item.get("b64_json"):
        raw = base64.b64decode(item["b64_json"])
    else:
        with urllib.request.urlopen(item["url"], timeout=300) as response:
            raw = response.read()
    OUT_FILE.write_bytes(raw)
    print(f"Generated {OUT_FILE} ({len(raw)} bytes)", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
