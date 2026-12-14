#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate five restrained, separated-hand combat-idle candidates."""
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
OUT_DIR = HERE / "art" / "preview" / "combat_idle_five"
CHARACTER = json.loads((HERE / "character.json").read_text(encoding="utf-8"))
STYLE = CHARACTER["style"]
DESCRIPTION = (
    "a petite teenage girl detective with long white hair, pale-blue inner streaks and a high side"
    " ponytail, one bright cyan eye and one violet eye, dark detective cap with a paper talisman,"
    " short ivory-white and dark-indigo capelet, white shirt, red necktie, navy pleated miniskirt,"
    " mismatched black and white fingerless gloves, one dark and one white thigh-high stocking,"
    " lace-up boots, antique brass pocket watch at her belt"
)
POSES = [
    ("01_magnifier_near_chest", "She stands upright in a compact relaxed combat-idle pose, three-quarter view facing right, feet comfortably close and planted. Her right hand clearly grips the straight handle of a small brass magnifying glass held near her upper chest; the lens is away from her face and torso. Her left hand hangs naturally at her side holding a closed notebook. Soft alert expression; elbows remain separated from the torso."),
    ("02_glance_at_wisp", "She stands upright in a calm ready idle, three-quarter view facing right, feet close and balanced. Both hands are empty and relaxed at her sides. She gently turns her head and eyes toward one tiny cyan spirit wisp floating near shoulder height. A faint warm smile, small natural weight shift, arms clearly separated from her torso."),
    ("03_touch_pocket_watch", "She stands upright in a quiet combat-idle pose, three-quarter view facing right. Her left hand lightly touches the pocket watch at her belt, with fingers visibly resting on its rim; her right arm hangs relaxed and clear of her body. Calm thoughtful expression, feet planted close, shoulders relaxed."),
    ("04_magnifier_at_outer_side", "She stands upright in a compact watchful idle pose, three-quarter view facing right. Her right arm hangs just outside her body and her gloved hand clearly grips the narrow handle of a brass magnifying glass beside her outer thigh; the lens does not touch her leg, skirt or cape. Her left hand rests lightly at her belt. Calm focused expression, stable close stance."),
    ("05_closed_notebook_at_hip", "She stands upright in a composed battle-idle pose, three-quarter view facing right. Her left hand clearly holds a closed notebook by its lower outer corner beside her left hip; the right hand rests relaxed at the belt beside the pocket watch. Mild confident smile, elbows slightly away from the torso, feet grounded and close together."),
]
NEGATIVE = (
    "crossed arms, crossed hands, overlapping hands, fused hand and prop, fingers through object,"
    " tangled fingers, hidden hands, hidden wrists, arm merged with torso, cape through limbs,"
    " extra fingers, missing fingers, extra arms, bad anatomy, wide stance, lunge, jumping, running,"
    " attack swing, spellcasting, exaggerated action, motion blur, multiple characters, scenery,"
    " ground shadow, gradient, cropped hat, cropped feet, cropped boots, close-up, text, watermark,"
    " signature, realistic photo, 3d render"
)


def generate(name: str, pose: str) -> Path:
    prompt = (
        "High-quality full-body anime game character illustration, one character only. "
        f"Character appearance: {DESCRIPTION}. Pose: {pose} Art style: {STYLE}. "
        "Vertical 2:3 portrait, entire figure from cap to both boot soles, centered and occupying "
        "about 78 percent of image height, generous safe margin above and below. Natural anatomy,"
        " clear readable hands, clear gaps between arms, body and any held prop. Solid bright green"
        " background, evenly lit, no cast shadow."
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
            raw = (base64.b64decode(item["b64_json"]) if item.get("b64_json") else None)
            if raw is None:
                with urllib.request.urlopen(item["url"], timeout=300) as response:
                    raw = response.read()
            destination = OUT_DIR / f"{name}.png"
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
    cell = (360, 540)
    cols = 3
    rows = (len(paths) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * cell[0], rows * cell[1]), (32, 36, 44, 255))
    draw = ImageDraw.Draw(sheet)
    for index, path in enumerate(paths):
        image = Image.open(path).convert("RGBA")
        image.thumbnail((cell[0] - 18, cell[1] - 44), Image.Resampling.LANCZOS)
        col, row = index % cols, index // cols
        x = col * cell[0] + (cell[0] - image.width) // 2
        y = row * cell[1] + 32 + (cell[1] - 44 - image.height) // 2
        sheet.alpha_composite(image, (x, y))
        draw.text((col * cell[0] + 9, row * cell[1] + 8), f"{index + 1}. {path.stem}", fill=(245, 246, 248, 255))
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
