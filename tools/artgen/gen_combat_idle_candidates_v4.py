#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate three collision-aware standing combat-idle candidates."""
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
OUT_DIR = HERE / "art" / "preview" / "combat_idle_v4"
CHARACTER = json.loads((HERE / "character.json").read_text(encoding="utf-8"))
STYLE = CHARACTER["style"]

CHARACTER_DESCRIPTION = (
    "petite youthful teenage girl detective, long white hair with pale-blue inner streaks in a"
    " high side ponytail, heterochromia eyes (cyan and violet), crooked dark detective cap with a"
    " paper talisman ribbon, ivory-white and dark-indigo short capelet, white collared shirt, loose"
    " red tie, navy pleated miniskirt, mismatched black-and-white fingerless gloves, one dark and"
    " one white thigh-high stocking, lace-up boots, antique double-faced brass pocket watch on belt"
)

POSES = [
    (
        "01_magnifier_hand_separated",
        "A restrained standing combat-idle pose, three-quarter view facing right, feet hip-width"
        " apart and knees relaxed. One hand holds the magnifying glass by its handle at shoulder"
        " height, with five fingers clearly wrapped around the handle; the circular lens is separated"
        " from her body and does not overlap her face, chest, hair or cape. The other hand hangs at her"
        " side holding a closed notebook. Elbows stay slightly away from torso, clear visible gaps"
        " between both arms and the body, sleeves and gloves do not merge. Calm alert expression.",
    ),
    (
        "02_notebook_two_hands_clear",
        "A restrained standing combat-idle pose, three-quarter view facing right, weight gently shifted"
        " to one leg, boots grounded. She holds a small open notebook with both hands at waist height."
        " Both forearms, wrists and hands are distinct and fully visible: the left gloved hand supports"
        " the bottom edge, the right gloved hand holds the outer side; five separated fingers on each"
        " visible hand, no fingers crossing through the book. Arms remain clearly separated from the"
        " torso with a small visible gap. Calm focused expression.",
    ),
    (
        "03_watch_idle_clear_silhouette",
        "A restrained standing combat-idle pose, three-quarter view facing right, feet close to"
        " shoulder-width and knees soft. One hand rests naturally on the belt beside the pocket watch"
        " without covering it; the other hand holds the magnifying glass down beside her outer thigh,"
        " with the handle clearly gripped and the lens not touching her leg or cape. Both arms remain"
        " outside the torso silhouette, cape panels hang behind rather than passing through arms or"
        " legs. Gentle watchful expression.",
    ),
]

NEGATIVE = (
    "intersecting limbs, fused hand and prop, hand through object, fingers merged into book, fingers"
    " fused together, arm merged with torso, sleeve merged with glove, cape through arm, cape through"
    " leg, overlapping props, hidden hands, hidden wrists, extra fingers, missing fingers, extra arms,"
    " bad anatomy, wide stance, lunging, jumping, attack swing, action blur, multiple characters,"
    " scenery, ground shadow, gradient, cropped hat, cropped feet, cropped boots, text, watermark,"
    " signature, realistic photo, 3d render"
)


def generate(name: str, pose: str) -> Path:
    destination = OUT_DIR / f"{name}.png"
    prompt = (
        "Polished 2D anime action-RPG character illustration, one full-body character. "
        f"Character appearance: {CHARACTER_DESCRIPTION}. {pose} Art style: {STYLE}. "
        "Vertical 2:3 portrait, complete figure from cap to both boot soles, centered with clear safe"
        " margins. Clear readable silhouette with visible separations between hair, arms, torso, props"
        " and legs. Anatomically coherent hands visibly gripping their objects. Solid flat pure"
        " chroma green background (#00FF00), even lighting, no cast shadow."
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
