#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate six distinct text-only combat idle candidates."""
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
OUT_DIR = HERE / "art" / "preview" / "combat_idle_six"
CHARACTER_DESCRIPTION = (
    "petite youthful teenage girl detective, long white hair with pale-blue inner streaks in a"
    " high side ponytail, heterochromia eyes (one bright cyan and one violet), crooked dark detective"
    " cap with a paper talisman ribbon, ivory-white and dark-indigo short capelet, white collared"
    " shirt, loose red necktie, navy pleated miniskirt, mismatched black-and-white fingerless gloves,"
    " one dark and one white thigh-high stocking, lace-up boots, antique double-faced brass pocket"
    " watch on her belt, brass magnifying glass and dark detective notebook"
)
STYLE = (
    "polished 2D anime action-RPG character art, refined clean linework, soft cel shading,"
    " gothic detective mood with indigo, ivory and warm gold accents"
)
POSES = [
    ("01_notebook_held_low", "Standing upright in a quiet ready idle, facing three-quarter right. She holds a closed notebook low at her left hip in her left hand; her right hand rests relaxed beside her belt. Calm attentive expression, shoulders down, feet planted close to shoulder width."),
    ("02_magnifier_at_side", "Standing upright in a quiet ready idle, facing three-quarter right. Her right hand naturally grips the straight handle of a brass magnifying glass lowered beside her right thigh, lens clear of her body; left arm rests relaxed at her side. Gentle confident expression, feet planted naturally."),
    ("03_watch_check", "Standing upright in a quiet ready idle, facing three-quarter right. She glances down at the pocket watch attached to her belt, lightly touching its rim with one hand; the other arm hangs relaxed and separate from her torso. Small thoughtful smile, steady feet."),
    ("04_book_against_torso", "Standing upright in a quiet ready idle, facing three-quarter right. She holds a closed detective notebook vertically against her lower torso with both hands placed clearly on opposite outer edges, fingers visible and not crossed. Warm focused smile, elbows relaxed and feet close."),
    ("05_gentle_side_guard", "Standing upright in a quiet ready idle, facing three-quarter right. Her left hand holds a closed notebook against her left hip, while her right hand holds a magnifying glass by its handle down and away from her leg. Subtle defensive awareness, compact balanced stance, no dramatic motion."),
    ("06_spirit_glance", "Standing upright in a quiet ready idle, facing three-quarter right. Both hands are empty and relaxed near her sides; she gently turns her gaze toward one tiny cyan spirit wisp hovering beside her shoulder. Soft amused expression, clear uncluttered silhouette, feet planted naturally."),
]
NEGATIVE = (
    "crossed arms, crossed hands, overlapping hands, fused hand and prop, fingers through object,"
    " tangled fingers, hidden hands, arms merged with torso, cape through limbs, extra fingers,"
    " missing fingers, extra arms, bad anatomy, wide lunge, jumping, running, attack swing,"
    " exaggerated gesture, motion blur, multiple characters, scenery, ground shadow, gradient,"
    " cropped hat, cropped feet, cropped boots, close-up, text, watermark, signature, realistic photo, 3d render"
)


def generate(name: str, pose: str) -> Path:
    destination = OUT_DIR / f"{name}.png"
    prompt = (
        "High-quality full-body anime game character illustration, one character only. "
        f"Character appearance: {CHARACTER_DESCRIPTION}. Pose: {pose} Style: {STYLE}. "
        "Vertical 2:3 portrait, complete figure from top of hat to soles of both boots, centered and "
        "occupying about 78 percent of image height, with clear margin above and below. Natural human "
        "anatomy, clearly separated hands and props, clean readable silhouette at small in-game size. "
        "Solid flat bright green background, evenly lit, no cast shadow."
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
            print(f"Generated {destination} ({len(raw)} bytes)", flush=True)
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
    cell = (384, 576)
    sheet = Image.new("RGBA", (cell[0] * 3, cell[1] * 2), (34, 38, 46, 255))
    draw = ImageDraw.Draw(sheet)
    for index, path in enumerate(paths):
        image = Image.open(path).convert("RGBA")
        image.thumbnail((cell[0] - 20, cell[1] - 48), Image.Resampling.LANCZOS)
        col, row = index % 3, index // 3
        x = col * cell[0] + (cell[0] - image.width) // 2
        y = row * cell[1] + 34 + (cell[1] - 48 - image.height) // 2
        sheet.alpha_composite(image, (x, y))
        draw.text((col * cell[0] + 10, row * cell[1] + 9), path.stem, fill=(242, 244, 247, 255))
    output = OUT_DIR / "contact_sheet.png"
    sheet.save(output)
    return output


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
