"""Finalize AI-generated candidates into game-ready assets and install them.

Kinds
    resource  A batch  94px / 256px RGBA icons (used by clue & spirit counters)
    relic     B batch  94px + 256px big + 94px white outline
    power     C batch  64px + 256px big
    potion    D batch  256px + 256px white outline
    portrait  E batch  250x190 card art + 1000x760 big card art
    event     F batch  1000x760 event illustration

Usage
    python finalize_assets.py --mode preview
    python finalize_assets.py --mode install
"""
from __future__ import annotations

import argparse
import json
import os
import sys
from collections import deque

from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
ART = os.path.join(HERE, "art")
RAW = os.path.join(ART, "raw_icons")
PREVIEW = os.path.join(ART, "preview")
BUILD = os.path.join(ART, "build")
MOD_IMAGES = os.path.join(os.path.dirname(os.path.dirname(HERE)), "MyCharacter", "images")

BATCH_KIND = {"A": "resource", "B": "relic", "C": "power", "D": "potion", "E": "portrait", "F": "event"}

SPECS = {
    "resource": {"square": True, "key": True, "small": (128, 128)},
    "relic": {"square": True, "key": True, "small": (94, 94), "big": (256, 256), "outline": (94, 94)},
    "power": {"square": True, "key": True, "small": (64, 64), "big": (256, 256)},
    "potion": {"square": True, "key": True, "small": (256, 256), "big": (256, 256), "outline": (256, 256)},
    "portrait": {"square": False, "key": False, "small": (250, 190), "big": (1000, 760)},
    "event": {"square": False, "key": False, "small": (1000, 760)},
}

BG_TOLERANCE = 26.0
WORK_SIZE = 832


def load_selection() -> dict:
    path = os.path.join(ART, "selection.json")
    if os.path.exists(path):
        with open(path, encoding="utf-8") as handle:
            return json.load(handle)
    return {}


def pool() -> dict[str, tuple[str, list[int]]]:
    """slug -> (kind, available variant numbers)"""
    kinds: dict[str, str] = {}
    for batch, kind in BATCH_KIND.items():
        folder = os.path.join(PREVIEW, batch)
        if not os.path.isdir(folder):
            continue
        for name in os.listdir(folder):
            if name.endswith(".png") and not name.startswith("_"):
                kinds[name.rsplit("_", 1)[0]] = kind

    result: dict[str, tuple[str, list[int]]] = {}
    for name in os.listdir(RAW):
        if not name.endswith(".png"):
            continue
        stem = name[:-4]
        if "_" not in stem:
            continue
        slug, _, index = stem.rpartition("_")
        if not index.isdigit() or slug not in kinds:
            continue
        result.setdefault(slug, (kinds[slug], []))[1].append(int(index))
    return result


def border_color(image: Image.Image) -> tuple[int, int, int]:
    width, height = image.size
    pixels = image.load()
    reds: list[int] = []
    greens: list[int] = []
    blues: list[int] = []
    for x in range(width):
        for y in (0, height - 1):
            reds.append(pixels[x, y][0])
            greens.append(pixels[x, y][1])
            blues.append(pixels[x, y][2])
    for y in range(height):
        for x in (0, width - 1):
            reds.append(pixels[x, y][0])
            greens.append(pixels[x, y][1])
            blues.append(pixels[x, y][2])
    reds.sort()
    greens.sort()
    blues.sort()
    mid = len(reds) // 2
    return reds[mid], greens[mid], blues[mid]


def colour_distance(pixel: tuple[int, int, int, int], bg: tuple[int, int, int]) -> float:
    return max(abs(pixel[0] - bg[0]), abs(pixel[1] - bg[1]), abs(pixel[2] - bg[2]))


def key_background(image: Image.Image, tolerance: float = BG_TOLERANCE) -> Image.Image:
    image = image.convert("RGBA")
    width, height = image.size
    pixels = image.load()
    background = border_color(image)

    mask = bytearray(width * height)
    queue: deque[tuple[int, int]] = deque()

    def visit(x: int, y: int) -> None:
        index = y * width + x
        if mask[index]:
            return
        if colour_distance(pixels[x, y], background) > tolerance:
            return
        mask[index] = 1
        queue.append((x, y))

    for x in range(width):
        visit(x, 0)
        visit(x, height - 1)
    for y in range(height):
        visit(0, y)
        visit(width - 1, y)

    while queue:
        x, y = queue.popleft()
        for nx, ny in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= nx < width and 0 <= ny < height:
                visit(nx, ny)

    soft = tolerance * 1.35
    for y in range(height):
        for x in range(width):
            index = y * width + x
            pixel = pixels[x, y]
            if mask[index]:
                pixels[x, y] = (pixel[0], pixel[1], pixel[2], 0)
                continue
            distance = colour_distance(pixel, background)
            if distance < soft:
                ratio = (distance - tolerance * 0.5) / (soft - tolerance * 0.5)
                ratio = min(1.0, max(0.0, ratio))
                pixels[x, y] = (pixel[0], pixel[1], pixel[2], int(255 * ratio))
    return image


def trim_square(image: Image.Image, margin_ratio: float = 0.06) -> Image.Image:
    alpha = image.getchannel("A")
    bbox = alpha.point(lambda value: 255 if value > 12 else 0).getbbox()
    if bbox is None:
        return image
    left, top, right, bottom = bbox
    side = int(max(right - left, bottom - top) * (1 + margin_ratio * 2))
    centre_x = (left + right) // 2
    centre_y = (top + bottom) // 2
    origin_x = centre_x - side // 2
    origin_y = centre_y - side // 2
    canvas = Image.new("RGBA", (side, side), (0, 0, 0, 0))
    canvas.paste(image, (-origin_x, -origin_y))
    return canvas


def resize(image: Image.Image, size: tuple[int, int]) -> Image.Image:
    if image.size == size:
        return image
    return image.resize(size, Image.LANCZOS)


def silhouette(image: Image.Image, size: tuple[int, int], dilate: int = 1) -> Image.Image:
    alpha = resize(image.getchannel("A"), size)
    mask = alpha.point(lambda value: 255 if value > 96 else 0)
    if dilate:
        mask = mask.filter(ImageFilter.MaxFilter(2 * dilate + 1))
    out = Image.new("RGBA", size, (255, 255, 255, 0))
    out.putalpha(mask)
    return out


def load_source(path: str, square: bool) -> Image.Image:
    image = Image.open(path).convert("RGB")
    if square:
        width, height = image.size
        side = min(width, height)
        left = (width - side) // 2
        top = (height - side) // 2
        image = image.crop((left, top, left + side, top + side))
        image = image.resize((WORK_SIZE, WORK_SIZE), Image.LANCZOS)
    return image


def pick_variant(slug: str, selection: dict, available: list[int]) -> int:
    entry = selection.get(slug)
    variant = None
    if isinstance(entry, int):
        variant = entry
    elif isinstance(entry, dict):
        variant = entry.get("variant")
    if variant is None or variant not in available:
        variant = min(available) if available else 1
    return int(variant)


def paste_over(destination: Image.Image, overlay: Image.Image, xy: tuple[int, int]) -> None:
    """Paste with alpha mask, clipping to the destination bounds."""
    width, height = overlay.size
    left = max(0, xy[0])
    top = max(0, xy[1])
    right = min(destination.width, xy[0] + width)
    bottom = min(destination.height, xy[1] + height)
    if right <= left or bottom <= top:
        return
    crop = overlay.crop((left - xy[0], top - xy[1], right - xy[0], bottom - xy[1]))
    destination.paste(crop, (left, top), crop)


def build_review_sheet(rows: list[dict]) -> str:
    dark = (26, 29, 41, 255)
    light = (214, 204, 184, 255)
    width = 1420
    row_height = 200
    sheet = Image.new("RGBA", (width, row_height * len(rows) + 30), dark)
    draw = ImageDraw.Draw(sheet)
    draw.text((10, 8), "Final assets - LEFT small on dark / small on light - RIGHT big", fill=(232, 222, 192))
    y = 26
    for row in rows:
        x = 10
        small = row["small"].convert("RGBA")
        big = row["big"].convert("RGBA")
        if row["square"]:
            for bg in (dark, light):
                tile = Image.new("RGBA", (140, 140), bg)
                paste_over(tile, resize(small, (124, 124)), (8, 8))
                sheet.paste(tile, (x, y), tile)
                x += 148
            big_tile = Image.new("RGBA", (170, 170), dark)
            paste_over(big_tile, resize(big, (160, 160)), (5, 5))
            sheet.paste(big_tile, (x, y), big_tile)
        else:
            tile = Image.new("RGBA", (210, 170), dark)
            paste_over(tile, resize(small, (200, 152)), (5, 9))
            sheet.paste(tile, (x, y), tile)
            big_tile = Image.new("RGBA", (320, 240), dark)
            paste_over(big_tile, resize(big, (310, 236)), (5, 2))
            sheet.paste(big_tile, (x + 220, y - 40), big_tile)
        draw.text((12, y + row_height - 24), f"{row['kind']:9s} {row['slug']}  (v{row['variant']})",
                  fill=(228, 216, 180))
        y += row_height
    path = os.path.join(BUILD, "_final_review.png")
    sheet.save(path)
    return path


def install_targets(slug: str, kind: str) -> list[tuple[str, str]]:
    """(build-relative source, mod-relative destination) pairs."""
    if kind == "resource":
        return [(f"resource/{slug}.png", f"charui/{slug}.png")]
    if kind == "relic":
        return [(f"relic/{slug}.png", f"relics/{slug}.png"),
                (f"relic/big/{slug}.png", f"relics/big/{slug}.png"),
                (f"relic/outline/{slug}.png", f"relics/{slug}_outline.png")]
    if kind == "power":
        return [(f"power/{slug}.png", f"powers/{slug}.png"),
                (f"power/big/{slug}.png", f"powers/big/{slug}.png")]
    if kind == "potion":
        return [(f"potion/{slug}.png", f"potions/{slug}.png"),
                (f"potion/outline/{slug}.png", f"potions/outline/{slug}.png")]
    if kind == "portrait":
        return [(f"portrait/{slug}.png", f"card_portraits/{slug}.png"),
                (f"portrait/big/{slug}.png", f"card_portraits/big/{slug}.png")]
    if kind == "event":
        name = slug.removeprefix("mycharacter-")
        return [(f"event/{slug}.png", f"events/{name}.png")]
    raise KeyError(kind)


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--mode", choices=("preview", "install"), default="preview")
    parser.add_argument("--slug", action="append", default=None)
    args = parser.parse_args()

    os.makedirs(BUILD, exist_ok=True)
    selection = load_selection()
    everything = pool()
    slugs = args.slug or sorted(everything)

    rows = []
    manifest = {}
    for slug in slugs:
        if slug not in everything:
            print("SKIP no candidates:", slug)
            continue
        kind, available = everything[slug]
        if not available:
            print("SKIP no raw file:", slug)
            continue
        spec = SPECS[kind]
        entry = selection.get(slug)
        variant = pick_variant(slug, selection, available)
        tolerance = entry.get("tolerance") if isinstance(entry, dict) else None
        source = os.path.join(RAW, f"{slug}_{variant}.png")
        image = load_source(source, spec["square"])
        if spec["key"]:
            image = trim_square(key_background(image, tolerance or BG_TOLERANCE))
        small = resize(image, spec["small"])
        big = resize(image, spec["big"]) if "big" in spec else None

        target = os.path.join(BUILD, kind)
        os.makedirs(target, exist_ok=True)
        small.save(os.path.join(target, f"{slug}.png"))
        if big is not None:
            os.makedirs(os.path.join(target, "big"), exist_ok=True)
            big.save(os.path.join(target, "big", f"{slug}.png"))
        if "outline" in spec:
            outline = silhouette(small, spec["outline"])
            os.makedirs(os.path.join(target, "outline"), exist_ok=True)
            outline.save(os.path.join(target, "outline", f"{slug}.png"))

        manifest[slug] = {"kind": kind, "variant": variant,
                          "source": os.path.relpath(source, HERE)}
        rows.append({"slug": slug, "kind": kind, "variant": variant, "square": spec["square"],
                     "small": small, "big": big or small})

    with open(os.path.join(BUILD, "manifest.json"), "w", encoding="utf-8") as handle:
        json.dump(manifest, handle, indent=1, ensure_ascii=False, sort_keys=True)

    installed = 0
    if args.mode == "install":
        for row in rows:
            for source_rel, destination_rel in install_targets(row["slug"], row["kind"]):
                source = os.path.join(BUILD, source_rel)
                destination = os.path.join(MOD_IMAGES, destination_rel)
                os.makedirs(os.path.dirname(destination), exist_ok=True)
                Image.open(source).save(destination)
                installed += 1
        print("installed files:", installed)

    print("assets:", len(rows))
    print("review sheet:", build_review_sheet(rows))
    return 0


if __name__ == "__main__":
    sys.exit(main())