#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Generate three text-only transparent Lumia rest-pose candidates."""
from __future__ import annotations

import base64
import json
import sys
import time
import urllib.request
from pathlib import Path

from PIL import Image, ImageDraw

import gen_visual as provider

HERE = Path(__file__).resolve().parent
OUT_DIR = HERE / "art" / "preview" / "rest_site"
CHARACTER = json.loads((HERE / "character.json").read_text(encoding="utf-8"))
ANCHOR = CHARACTER["anchor"]
STYLE = CHARACTER["style"]

POSES = [
    (
        "01_notebook_sit",
        "Full-body anime game character illustration of Lumia sitting comfortably on a simple low"
        " wooden bench, calmly reviewing her open detective notebook on her lap. Both boots and"
        " the entire seated figure are visible, with clear silhouette and generous margins. Her"
        " magnifying glass rests safely beside her, two tiny cyan spirit wisps hover nearby."
        " Relaxed, thoughtful expression; quiet rest-site pose, not an action pose.",
    ),
    (
        "02_spirit_rest",
        "Full-body anime game character illustration of Lumia sitting on the ground with her legs"
        " folded to one side, gently interacting with two tiny cute translucent cyan spirit wisps"
        " floating at shoulder height. Her open notebook rests beside her and her brass magnifying"
        " glass is held loosely in one hand. Entire figure and shoes visible, graceful relaxed posture,"
        " clear silhouette, quiet restful mood.",
    ),
    (
        "03_watch_break",
        "Full-body anime game character illustration of Lumia taking a short standing rest, leaning"
        " lightly against an invisible support with one knee relaxed, looking down as she checks her"
        " antique double-sided brass pocket watch. Her magnifying glass hangs at her side and the"
        " notebook is tucked under one arm. Entire figure head to toe visible, gentle tired-but-content"
        " smile, relaxed posture rather than combat stance, clear silhouette.",
    ),
]

NEGATIVE = (
    "scenery, campfire, ground shadow, gradient, cropped head, cropped feet, close-up, action pose,"
    " combat pose, extra arms, extra fingers, missing fingers, bad anatomy, text, watermark,"
    " signature, realistic photo, 3d render"
)


def post(payload: dict) -> dict:
    request = urllib.request.Request(
        provider.BASE_URL + "/images/generations",
        data=json.dumps(payload, ensure_ascii=False).encode("utf-8"),
        headers=provider.HEADERS,
        method="POST",
    )
    with urllib.request.urlopen(request, timeout=300) as response:
        return json.loads(response.read().decode("utf-8"))


def generate(name: str, pose: str) -> Path:
    prompt = (
        "Masterpiece, best quality, full-body 2D anime game character asset, solo character. "
        f"{pose} Character design: {ANCHOR}. Art style: {STYLE}. "
        "Portrait 2:3 composition, whole character comfortably inside the frame."
    )
    payload = {
        "model": provider.MODEL,
        "prompt": prompt,
        "negative_prompt": NEGATIVE,
        "n": 1,
        "size": "1024x1536",
        "quality": "high",
        "output_format": "png",
    }
    for attempt in range(2):
        try:
            data = post(payload)
            item = data["data"][0]
            if item.get("b64_json"):
                raw = base64.b64decode(item["b64_json"])
            else:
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
