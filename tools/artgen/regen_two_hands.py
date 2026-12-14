# -*- coding: utf-8 -*-
"""仅重生成 paper 和 point 两张手势。"""
import os
import sys
import base64
import json
import time
import urllib.request

BASE = os.path.dirname(os.path.abspath(__file__))
OUT_DIR = os.path.join(BASE, "..", "..", "MyCharacter", "images", "ui", "hands")
GESTURES = {
    "paper": "open palm with all five fingers extended and slightly spread, palm facing the viewer, fingers pointing straight up, hand fully inside the frame with wide margins on both sides",
    "point": "index finger pointing straight up, other fingers loosely curled into a loose fist, thumb relaxed, hand fully inside the frame with wide margins on both sides",
}
SHARED = (
    "Anime game UI asset: a single slender pale-skinned teenage girl's forearm and hand, "
    "entering the frame from the BOTTOM edge, angled toward the upper right, entire hand fully "
    "visible and centered in the upper half of the tall frame, "
    "navy blue trench coat sleeve with a hint of white shirt cuff at the wrist at the bottom, "
    "wearing a black fingerless glove on the hand, "
    "clean anime cel shading, crisp lineart, vibrant colors, "
    "completely transparent background (alpha channel), "
    "no background elements, no ground, no shadow, isolated sprite, "
    "no text, no watermark"
)
HEADERS = {
    "Authorization": f"Bearer {os.environ.get('RELAY_API_KEY', '')}",
    "Content-Type": "application/json",
    "User-Agent": "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36",
    "Accept": "application/json",
}
BASE_URL = "https://guanglianai.pro/v1"
MODEL = "gpt-image-2.6-sunburst"

if not os.environ.get("RELAY_API_KEY"):
    raise SystemExit("请通过 RELAY_API_KEY 环境变量提供图像服务密钥。")

def gen_one(gesture, desc, out_path):
    prompt = f"{SHARED} {desc}. Vertical composition 424x1200."
    body = json.dumps({
        "model": MODEL, "prompt": prompt, "n": 1,
        "size": "1024x1536", "quality": "high", "background": "transparent",
    }).encode()
    req = urllib.request.Request(BASE_URL + "/images/generations", data=body, headers=HEADERS, method="POST")
    for attempt in range(2):
        try:
            with urllib.request.urlopen(req, timeout=280) as resp:
                data = json.loads(resp.read().decode("utf-8"))
            item = data["data"][0]
            blob = (base64.b64decode(item["b64_json"]) if item.get("b64_json")
                    else urllib.request.urlopen(item["url"], timeout=280).read())
            open(out_path, "wb").write(blob)
            print(f"OK {gesture} ({len(blob)//1024} KB)", flush=True)
            return True
        except Exception as exc:
            print(f"{gesture} retry {attempt+1} failed: {exc}", flush=True)
            time.sleep(15)
    return False

os.makedirs(OUT_DIR, exist_ok=True)
for g in ["paper", "point"]:
    out = os.path.join(OUT_DIR, f"multiplayer_hand_mycharacter-my_character_{g}.png")
    if not gen_one(g, GESTURES[g], out):
        sys.exit(1)
    time.sleep(10)
print("done")
