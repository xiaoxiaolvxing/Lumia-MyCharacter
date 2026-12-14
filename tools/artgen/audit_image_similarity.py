from __future__ import annotations

import json
import math
import tempfile
from itertools import combinations
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
MANIFEST = ROOT / "tools" / "artgen" / "cards.json"
IMAGE_DIR = ROOT / "MyCharacter" / "images" / "card_portraits" / "big"


def difference_hash(image: Image.Image) -> int:
    gray = image.convert("L").resize((9, 8), Image.Resampling.LANCZOS)
    pixels = list(gray.getdata())
    result = 0
    for y in range(8):
        for x in range(8):
            result = (result << 1) | int(pixels[y * 9 + x] > pixels[y * 9 + x + 1])
    return result


def main() -> None:
    cards = json.loads(MANIFEST.read_text(encoding="utf-8"))["cards"]
    loaded: list[tuple[dict, Image.Image]] = []
    missing = []
    generic_prompt = []
    for card in cards:
        path = IMAGE_DIR / f"{card['slug']}.png"
        if not path.exists():
            missing.append(card["slug"])
            continue
        prompt_path = ROOT / "tools" / "artgen" / "art" / "raw" / f"{card['slug']}.txt"
        if prompt_path.exists() and "表现《" in prompt_path.read_text(encoding="utf-8"):
            generic_prompt.append(card["slug"])
        loaded.append((card, Image.open(path).convert("RGB")))

    columns = 5
    thumb_w, thumb_h, label_h = 220, 167, 38
    rows = math.ceil(len(loaded) / columns)
    contact = Image.new("RGB", (columns * thumb_w, rows * (thumb_h + label_h)), (24, 25, 31))
    draw = ImageDraw.Draw(contact)
    for index, (card, image) in enumerate(loaded):
        x = (index % columns) * thumb_w
        y = (index // columns) * (thumb_h + label_h)
        thumb = image.copy()
        thumb.thumbnail((thumb_w, thumb_h), Image.Resampling.LANCZOS)
        contact.paste(thumb, (x, y))
        draw.text((x + 3, y + thumb_h + 2), f"{card['slug']} | {card['title']}", fill=(245, 245, 245))

    contact_path = ROOT / "tools" / "artgen" / "art" / "lumia_card_qc.png"
    contact.save(contact_path)

    hashes = [(card["slug"], difference_hash(image)) for card, image in loaded]
    distances = sorted(
        ((left_hash ^ right_hash).bit_count(), left_slug, right_slug)
        for (left_slug, left_hash), (right_slug, right_hash) in combinations(hashes, 2)
    )

    print(f"Loaded {len(loaded)}/{len(cards)} manifest card images")
    print(f"Missing ({len(missing)}): {', '.join(missing)}")
    print(f"Generic placeholder-prompt images ({len(generic_prompt)}): {', '.join(generic_prompt)}")
    print(f"Contact sheet: {contact_path}")
    print("Nearest perceptual-hash pairs (64-bit dHash; smaller means more similar):")
    for distance, left, right in distances[:20]:
        print(f"{distance:2d}  {left}  {right}")
    print(f"Pairs <= 6 bits: {sum(distance <= 6 for distance, _, _ in distances)}")
    print(f"Pairs <= 10 bits: {sum(distance <= 10 for distance, _, _ in distances)}")


if __name__ == "__main__":
    main()
