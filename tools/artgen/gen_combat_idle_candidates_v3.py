#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate three restrained standing combat-idle candidates from text only."""
from __future__ import annotations

import base64
import json
import sys
import time
import urllib.request
from pathlib import Path

from PIL import Image, ImageDraw

import gen_front_clean as api

HERE = Path(__file__).resolve().parent
OUT_DIR = HERE / "art" / "preview" / "combat_idle_v3"
CHARACTER = json.loads((HERE / "character.json").read_text(encoding="utf-8"))

CHARACTER_DESCRIPTION = (
    "a petite youthful teenage girl detective with long white hair, pale-blue inner streaks and a"
    " high side ponytail, heterochromia eyes (one bright cyan and one violet), a small crooked dark"
    " detective cap with a paper talisman ribbon, a short ivory-white and dark-indigo capelet, white"
    " collared shirt, loose red necktie, navy pleated miniskirt, mismatched black-and-white"
    " fingerless gloves, one dark thigh-high stocking and one white thigh-high stocking, lace-up"
    " detective boots, an antique double-sided brass pocket watch at her waist"
)
STYLE = CHARACTER["style"]

POSES = [
    (
        "01_magnifier_ready",
        "Standing in a compact calm combat-idle pose, three-quarter view facing right. Feet planted"
        " close to shoulder width, knees relaxed, torso upright with a slight natural weight shift."
        " Her right hand holds a brass magnifying glass close to her chest; her left hand holds a"
        " closed notebook at her side. Quiet alert expression, arms kept close to her silhouette.",
    ),
    (
        "02_notebook_guard",
        "Standing in a composed combat-idle pose, three-quarter view facing right. Feet parallel and"
        " close, one knee softly relaxed, shoulders level, body upright. She holds a small open"
        " notebook low in front of her waist with both hands, glancing up with a calm focused smile."
        " A subtle natural sway in the capelet and ponytail; no large gesture.",
    ),
    (
        "03_wisp_watch",
        "Standing in a gentle watchful combat-idle pose, three-quarter view facing right. Stable feet"
        " planted close together, slight contrapposto and relaxed shoulders. One hand lightly touches"
        " the pocket watch at her waist while the other holds a magnifying glass lowered beside her."
        " She calmly glances toward one tiny cyan spirit wisp near her shoulder, with only a faint"
        " amused smile; arms remain close to the body.",
    ),
]

NEGATIVE = (
    "wide stance, lunging, jumping, running, swinging, attacking, spellcasting, exaggerated action,"
    " huge gesture, arms spread wide, extreme foreshortening, multiple characters, scenery, ground"
    " shadow, floor, gradient, cropped hat, cropped feet, cropped boots, close-up, bust portrait,"
    " extra arms, extra fingers, missing fingers, bad anatomy, text, watermark, signature,"
    " realistic photo, 3d render"
)


def generate(name: str, pose: str) -> Path:
    destination = OUT_DIR / f"{name}.png"
    prompt = (
        "Polished 2D anime action-RPG character illustration, one full-body character. "
        f"{CHARACTER_DESCRIPTION}. {pose} Art style: {STYLE}. "
        "Vertical 2:3 portrait. Show the complete figure from the top of her cap to both boot soles, "
        "centered, occupying about 78 percent of image height, with generous clear margin above and "
        "below. Small readable in-game sprite silhouette, clean refined linework. Solid flat pure "
        "chroma green background (#00FF00), evenly lit, no cast shadow."
    )
    payload = {
        "model": api.MODEL,
        "prompt": prompt,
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
    for attempt in range(2):
        try:
            with urllib.request.urlopen(request, timeout=300) as response:
                data = json.loads(response.read().decode("utf-8"))
            item = data["data"][0]
            if item.get("b64_json"):
                raw = base64.b64decode(item["b64_json"])
            else:
                with urllib.request.urlopen(item["url"], timeout=300) as response:
                    raw = response.read()
            destination.write_bytes(raw)
            image = Image.open(destination).convert("RGBA")
            print(f"Generated {destination} size={image.size}", flush=True)
            return destination
        except Exception as exc:  # noqa: BLE001
            detail = ""
            if hasattr(exc, "read"):
                try:
                    detail = exc.read().decode("utf-8", errors="replace")
                except Exception:  # noqa: BLE001
                    pass
            print(f"{name}: attempt {attempt + 1} failed: {type(exc).__name__}: {exc} {detail}", flush=True)
            if attempt == 0:
                time.sleep(10)
    raise RuntimeError(f"Failed to generate {name}")


def make_contact_sheet(paths: list[Path]) -> Path:
    cell = (512, 768)
    sheet = Image.new("RGBA", (cell[0] * len(paths), cell[1]), (36, 40, 48, 255))
    draw = ImageDraw.Draw(sheet)
    for index, path in enumerate(paths):
        image = Image.open(path).convert("RGBA")
        image.thumbnail((cell[0] - 24, cell[1] - 56), Image.Resampling.LANCZOS)
        x = index * cell[0] + (cell[0] - image.width) // 2
        y = 40 + (cell[1] - 56 - image.height) // 2
        sheet.alpha_composite(image, (x, y))
        draw.text((index * cell[0] + 12, 12), path.stem, fill=(235, 238, 242, 255))
    destination = OUT_DIR / "contact_sheet.png"
    sheet.save(destination)
    return destination


def main() -> int:
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    paths = []
    for index, (name, pose) in enumerate(POSES):
        paths.append(generate(name, pose))
        if index < len(POSES) - 1:
            time.sleep(5)
    print(f"Contact sheet: {make_contact_sheet(paths)}", flush=True)
    return 0


if __name__ == "__main__":
    sys.exit(main())
