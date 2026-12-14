#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate a second, text-only batch of merchant pose candidates."""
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
OUT_DIR = HERE / "art" / "preview" / "merchant_v2"
CHARACTER = json.loads((HERE / "character.json").read_text(encoding="utf-8"))
ANCHOR = CHARACTER["anchor"]
STYLE = CHARACTER["style"]

POSES = [
    (
        "01_welcoming_stance",
        "A polished full-body merchant idle portrait of Lumia standing upright, facing three-quarter"
        " toward the viewer. She gives a small relaxed welcoming wave with her right hand and holds"
        " her closed detective notebook at her side in the left hand. Warm confident smile, balanced"
        " natural stance, feet comfortably apart, both boots fully visible and grounded. Keep her"
        " silhouette clear and readable at small in-game size.",
    ),
    (
        "02_ledger_review",
        "A polished full-body merchant idle portrait of Lumia standing at ease while reviewing an"
        " open inventory ledger held at chest height. Her brass magnifying glass is held naturally"
        " in the other hand, not glowing strongly. Calm attentive expression, slight relaxed"
        " contrapposto, shoulders level, both legs and boots fully visible and planted. Keep her"
        " silhouette clear and readable at small in-game size.",
    ),
    (
        "03_curious_greeting",
        "A polished full-body merchant idle portrait of Lumia standing in a friendly curious pose,"
        " gently lifting her magnifying glass to inspect a tiny floating cyan spirit wisp beside her."
        " Her notebook is tucked under one arm. A subtle amused smile, relaxed shoulders, one knee"
        " softly bent, both boots fully visible and planted. Keep the effects restrained and her"
        " silhouette clear and readable at small in-game size.",
    ),
]

NEGATIVE = (
    "store interior, shelves, counter, furniture, market stall, background scene, ground shadow,"
    " gradient, close-up, cropped hat, cropped feet, cropped boots, exaggerated action pose,"
    " combat pose, multiple characters, extra arms, extra fingers, missing fingers, bad anatomy,"
    " oversized glowing effects, heavy bloom, text, watermark, signature, realistic photo, 3d render"
)


def generate(name: str, pose: str) -> Path:
    prompt = (
        "High quality polished 2D anime game character sprite, full-body single character. "
        f"{pose} Match this written character design exactly: {ANCHOR}. "
        f"Style: {STYLE}. Vertical 2:3 portrait, figure centered with generous safe margins on every "
        "side and complete head-to-toe visibility. Clean refined linework, coherent hands and outfit "
        "details, controlled lighting, readable silhouette. Transparent alpha background."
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
            destination = OUT_DIR / f"{name}.png"
            destination.write_bytes(raw)
            image = Image.open(destination).convert("RGBA")
            print(
                f"Generated {destination} size={image.size} alpha={image.getchannel('A').getextrema()}",
                flush=True,
            )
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
