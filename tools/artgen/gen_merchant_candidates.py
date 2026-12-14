#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate three text-only transparent Lumia merchant pose candidates."""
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
OUT_DIR = HERE / "art" / "preview" / "merchant"
CHARACTER = json.loads((HERE / "character.json").read_text(encoding="utf-8"))
ANCHOR = CHARACTER["anchor"]
STYLE = CHARACTER["style"]

POSES = [
    (
        "01_inventory_check",
        "Lumia standing in a relaxed merchant idle pose, carefully checking a small handwritten"
        " inventory ledger held in one hand while the other hand rests naturally at her waist."
        " Friendly focused expression, weight shifted gently to one leg, both boots flat and fully"
        " visible. Full figure centered with generous clear space around the silhouette.",
    ),
    (
        "02_counter_lean",
        "Lumia in a calm shopkeeper idle pose, leaning one elbow lightly on an invisible counter"
        " just outside the frame while holding her open notebook in the other hand. Warm welcoming"
        " smile, relaxed shoulders, one knee slightly bent, both legs and boots fully visible."
        " Full figure centered with generous clear space around the silhouette.",
    ),
    (
        "03_welcome_customer",
        "Lumia greeting a customer in a friendly merchant idle pose, one hand raised in a small"
        " welcoming wave and the other holding her antique brass magnifying glass loosely at her"
        " side. Bright confident smile, relaxed elegant stance, both boots flat and fully visible."
        " Full figure centered with generous clear space around the silhouette.",
    ),
]

NEGATIVE = (
    "shop, store, market, counter, table, furniture, shelves, background, scenery, ground shadow,"
    " gradient, cropped head, cropped feet, close-up, combat pose, action pose, extra arms, extra"
    " fingers, missing fingers, bad anatomy, text, watermark, signature, realistic photo, 3d render"
)


def generate(name: str, pose: str) -> Path:
    prompt = (
        "Masterpiece, best quality, full-body 2D anime game character asset, solo character. "
        f"{pose} Character design: {ANCHOR}. Art style: {STYLE}. "
        "Portrait 2:3 composition, entire figure head-to-toe comfortably inside the frame. "
        "Transparent background with alpha channel."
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
            image = Image.open(destination)
            print(f"Generated {destination} {image.size} {image.mode}", flush=True)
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
