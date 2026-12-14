# -*- coding: utf-8 -*-
"""Generate fresh transparent combat portrait candidates for Lumia.

Output: tools/artgen/art/combat_enemy_facing_20261211/lumia_combat_candidate_*.png
Requires RELAY_API_KEY in the process environment.
"""
import base64
import io
import json
import os
import sys
import time
import urllib.request

BASE = os.path.dirname(os.path.abspath(__file__))
BASE_URL = "https://guanglianai.pro/v1"
API_KEY = os.environ.get("RELAY_API_KEY")
if not API_KEY:
    raise SystemExit("请通过 RELAY_API_KEY 环境变量提供图像服务密钥。")
MODEL = "gpt-image-2.6-sunburst"
OUT_DIR = os.path.join(BASE, "art", "combat_enemy_facing_20261211")

ANCHOR = (
    "Lumia, petite youthful girl detective, white hair with faint pale-blue inner streaks in a side ponytail, "
    "heterochromia eyes (one bright cyan blue eye, one glowing violet eye), a small crooked dark-indigo "
    "detective cap pinned with a visible paper talisman ribbon, ivory-white short capelet with dark-indigo "
    "lining, white collared shirt, loose red necktie, high-waisted pleated navy skirt, mismatched black and "
    "white gloves, one black thigh-high stocking and one white thigh-high stocking, ornate dark-indigo "
    "lace-up ankle boots, and an antique double-sided brass pocket watch clearly clipped at her waist"
)
PROPS = (
    "All four signature props are mandatory and individually readable: she holds a brass-handled round "
    "magnifying glass with a clear pale-blue lens in one hand, and a small OPEN detective notebook with "
    "visible pages and a few glowing runes in the other hand; the double-faced brass pocket watch remains "
    "clipped to her waist; exactly two small translucent lavender-white ghost wisps with tiny detective hats "
    "float separately, one near each shoulder. Do not omit, merge, hide, or crop any of these props. "
    "Keep the magnifying glass, open notebook, face, and waist watch separated and recognizable at game scale."
)
STYLE = (
    "gothic detective mystery with eastern occult accents, deep indigo and warm gold palette, "
    "polished 2D roguelike character art, clean anime cel shading, crisp lineart"
)
FACING = (
    "Battle staging is fixed: Lumia stands on the LEFT side of the screen; the enemy is on the RIGHT. "
    "This is a strict side-facing character design, not just an eye-direction instruction. Her entire body "
    "must face screen-right: show the right-facing side plane of her face, nose tip pointing to the RIGHT, "
    "visible far eye foreshortened by the side view, shoulders and chest turned to the RIGHT, and hips/feet "
    "set in a right-facing combat idle stance. Her head must not rotate back toward the viewer. Her gaze follows "
    "her nose toward the off-screen enemy on the RIGHT. Camera sees her from her left-front side, looking "
    "toward the right edge, never facing or making eye contact with camera. Keep her full body visible."
)

PROMPTS = [
    (
        "A production-ready static combat idle sprite. Priority is a complete readable character design and "
        "all mandatory signature props, not an empty-handed pose. Full-body petite detective standing in a "
        "calm, balanced, full-body right-facing side-profile stance, roughly 70 degrees turned away from camera. " + FACING + " " + ANCHOR + ". " + PROPS + " " + STYLE + ". "
        "Portrait 2:3 transparent canvas. Single figure occupies about 78 percent of canvas height, with "
        "clear transparent padding above the hat and below both level boot soles. Place the magnifier at one "
        "side of her upper body and hold the open notebook at the other side of her chest, both outside the "
        "face silhouette; keep both arms, hands, legs, and soles unobstructed. The foot soles define an "
        "obvious bottom-center anchor. Refined silhouette and details remain legible at small game scale. "
        "Genuine transparent background with clean semi-antialiased alpha. No scene, floor, cast shadow, "
        "extra characters, text, watermark, crop, or blur."
    ),
    (
        "A production-ready static combat idle sprite. Show the complete signature character design and "
        "every required accessory clearly. Full-body youthful detective standing relaxed, one foot slightly "
        "forward, hips, shoulders, chest, and face all turned to screen-right in a strong side-facing pose. " + FACING + " " + ANCHOR + ". " + PROPS + " " + STYLE + ". "
        "One centered figure on a portrait 2:3 transparent canvas; character height about 78 percent, "
        "generous empty margin above the cap and under the shoes. Hold the round magnifier upright beside "
        "one shoulder, and the small open notebook outward beside the other shoulder so its pages show. "
        "Keep exactly two tiny hat-wearing spirit wisps separated from her silhouette near the shoulders. "
        "Show the waist watch, full legs, and both level boot soles; preserve a bottom-center foot anchor. "
        "Readable separated silhouette, crisp lineart, genuine transparent alpha. No scenery, floor, shadow, "
        "omitted props, extra characters, text, watermark, crop, or blur."
    ),
    (
        "A production-ready static combat idle sprite with all signature character elements present. "
        "Full-body petite detective in a restrained ready stance, clear right-facing side view, nose, chest, "
        "beltline and feet all oriented screen-right, both arms slightly away from her body. " + FACING + " " + ANCHOR + ". " + PROPS + " " + STYLE + ". "
        "Portrait 2:3 transparent canvas, one centered figure occupying about 78 percent of canvas height. "
        "Keep the magnifying glass in one hand at chest height with its circular lens fully visible, and the "
        "open rune notebook in the other hand at waist-to-chest height with both hands clearly supporting it. "
        "Do not let either prop cover her eyes, tie, or waist watch. Exactly two small hat-wearing ghost wisps "
        "float separately near the shoulders. Include the entire hat, skirt, both stockings and complete boots; "
        "level soles establish the bottom-center anchor with transparent padding below. Clean alpha edges, "
        "readable small-scale silhouette. No background, floor, cast shadow, missing props, extra figures, "
        "text, watermark, crop, or blur."
    ),
]

NEGATIVE = (
    "white or opaque background, gradient background, drop shadow, ground shadow, background elements, "
    "scene, cropped figure, cut off feet, cut off hat, close-up, front-facing torso, frontal face, three-quarter front pose, "
    "looking at viewer, direct eye contact, gaze toward camera, head turned back toward viewer, looking left, "
    "looking over shoulder, empty hands, missing magnifying glass, "
    "missing open notebook, missing pocket watch, missing spirit wisps, merged props, hidden face, "
    "lowres, bad anatomy, bad hands, extra digits, blurry, watermark, text, signature, realistic photo, 3d render"
)

HEADERS = {
    "Authorization": f"Bearer {API_KEY}",
    "Content-Type": "application/json",
    "User-Agent": (
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
        "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36"
    ),
    "Accept": "application/json",
}


def gen_one(prompt: str, out_path: str) -> bool:
    body = json.dumps({
        "model": MODEL,
        "prompt": prompt,
        "negative_prompt": NEGATIVE,
        "n": 1,
        "size": "1024x1536",
        "quality": "high",
        "output_format": "png",
        "background": "transparent",
    }).encode()
    req = urllib.request.Request(
        BASE_URL + "/images/generations", data=body, headers=HEADERS, method="POST"
    )
    for attempt in range(2):
        try:
            t0 = time.time()
            with urllib.request.urlopen(req, timeout=280) as resp:
                data = json.loads(resp.read().decode("utf-8"))
            item = data["data"][0]
            blob = (base64.b64decode(item["b64_json"]) if item.get("b64_json")
                    else urllib.request.urlopen(item["url"], timeout=280).read())
            from PIL import Image

            with Image.open(io.BytesIO(blob)) as image:
                if image.format != "PNG" or image.mode not in ("RGBA", "LA"):
                    raise ValueError(f"Expected a transparent PNG, got {image.format} {image.mode}")
                alpha = image.getchannel("A")
                if alpha.getextrema()[0] == 255:
                    raise ValueError("Generated PNG has no transparent pixels")
            with open(out_path, "wb") as f:
                f.write(blob)
            print(f"OK {out_path} ({len(blob)//1024} KB, {time.time()-t0:.0f}s)", flush=True)
            return True
        except Exception as exc:  # noqa: BLE001
            print(f"retry {attempt+1} failed: {exc}", flush=True)
            time.sleep(15)
    return False


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    failed = []
    for i, prompt in enumerate(PROMPTS, 1):
        out_path = os.path.join(OUT_DIR, f"lumia_combat_candidate_{i}.png")
        if os.path.exists(out_path):
            failed.append(i)
            print(f"REFUSED existing output; refusing to overwrite: {out_path}", flush=True)
            continue
        if not gen_one(prompt, out_path):
            failed.append(i)
        time.sleep(10)
    if failed:
        print(f"FAILED: {failed}", flush=True)
        sys.exit(1)
    print("all done", flush=True)


if __name__ == "__main__":
    main()
