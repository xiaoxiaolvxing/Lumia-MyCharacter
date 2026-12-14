#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate three text-only transparent combat pose candidates for Lumia."""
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
OUT_DIR = HERE / "art" / "preview" / "combat_v2"
CHARACTER = json.loads((HERE / "character.json").read_text(encoding="utf-8"))
ANCHOR = CHARACTER["anchor"]
STYLE = CHARACTER["style"]

CHARACTER_DESCRIPTION = (
    "a petite youthful teenage girl detective with white hair and pale-blue inner streaks, a high"
    " side ponytail, one bright cyan eye and one violet eye, a small crooked dark detective cap with"
    " a paper talisman ribbon, an ivory-white and dark-indigo short capelet, collared white shirt,"
    " loose red necktie, navy pleated miniskirt, mismatched black-and-white fingerless gloves, one"
    " dark thigh-high stocking and one white thigh-high stocking, lace-up ankle boots, and an antique"
    " double-sided brass pocket watch at her waist"
)

POSES = [
    (
        "01_alert_ready",
        "Full-body action-RPG character illustration of " + CHARACTER_DESCRIPTION + ". She stands"
        " facing three-quarter right with knees softly bent and feet apart in a balanced defensive"
        " stance. She holds a brass magnifying glass forward at chest height and keeps an open rune"
        " notebook ready in her other hand. Focused confident expression; capelet and ponytail lift"
        " slightly. Stable, readable combat-ready pose, complete figure visible from cap to boot soles.",
    ),
    (
        "02_detective_focus",
        "Full-body action-RPG character illustration of " + CHARACTER_DESCRIPTION + ". She turns"
        " slightly side-on toward the right, raising an antique brass magnifying glass to inspect an"
        " unseen threat while holding an open rune notebook close to her torso. Alert serious"
        " expression, one foot forward and the other braced behind, coat tails moving subtly."
        " Dynamic but balanced stance, complete figure visible from cap to boot soles.",
    ),
    (
        "03_cane_strike_recover",
        "Full-body action-RPG character illustration of " + CHARACTER_DESCRIPTION + ". She has just"
        " completed a quick cane strike and holds a low balanced stance angled right, one foot forward."
        " A short dark detective cane is held diagonally across her body in one hand; the other hand"
        " guards an open notebook against her chest. Determined lively expression, capelet settling"
        " after motion. Stable clear pose, complete figure visible from cap to boot soles.",
    ),
]

NEGATIVE = (
    "background, scenery, floor shadow, gradient, multiple characters, cropped head, cropped hat,"
    " cropped legs, cropped boots, close-up, portrait bust, extreme foreshortening, extreme action"
    " blur, unbalanced falling pose, extra arms, extra fingers, missing fingers, bad anatomy,"
    " unreadable silhouette, text, watermark, signature, realistic photo, 3d render"
)


def generate(name: str, pose: str) -> Path:
    destination = OUT_DIR / f"{name}.png"
    if destination.is_file():
        print(f"Keeping existing candidate {destination}", flush=True)
        return destination

    prompt = (
        "High quality polished 2D anime action-RPG character illustration. "
        f"{pose} Vertical 2:3 portrait, centered full figure occupying about 82 percent of frame. "
        "Keep the complete hat and both boot soles inside the canvas with clear margins above and "
        "below. Clean refined linework, readable face and hands, soft rim lighting, vivid indigo, ivory "
        "and warm gold palette. Simple flat green background."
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
            bounds = image.getchannel("A").point(lambda value: 255 if value >= 16 else 0).getbbox()
            print(f"Generated {destination} size={image.size} bbox={bounds}", flush=True)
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
