# -*- coding: utf-8 -*-
"""生成露弥娅多人猜拳手势 4 张（rock/paper/scissors/point）。
规格对齐原版：424x1200 竖版透明背景，手臂自画面底部伸入、指向右上方，
袖口为藏蓝风衣+白衬衫，手戴黑色露指手套。
输出：MyCharacter/images/ui/hands/multiplayer_hand_mycharacter-my_character_*.png
用法：python.exe gen_hands_visuals.py
"""
import base64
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
OUT_DIR = os.path.join(BASE, "..", "..", "MyCharacter", "images", "ui", "hands")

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

GESTURES = {
    "paper": "open palm with all five fingers extended and slightly spread, palm facing the viewer, fingers pointing straight up, hand fully inside the frame with wide margins on both sides",
    "point": "index finger pointing straight up, other fingers loosely curled into a loose fist, thumb relaxed, hand fully inside the frame with wide margins on both sides",
}

ORDER = ["rock", "paper", "scissors", "point"]

HEADERS = {
    "Authorization": f"Bearer {API_KEY}",
    "Content-Type": "application/json",
    "User-Agent": (
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
        "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36"
    ),
    "Accept": "application/json",
}


def gen_one(gesture: str, desc: str, out_path: str) -> bool:
    prompt = f"{SHARED} {desc}. Vertical composition 424x1200."
    body = json.dumps({
        "model": MODEL,
        "prompt": prompt,
        "n": 1,
        "size": "1024x1536",
        "quality": "high",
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
            with open(out_path, "wb") as f:
                f.write(blob)
            print(f"OK {gesture} {out_path} ({len(blob)//1024} KB, {time.time()-t0:.0f}s)", flush=True)
            return True
        except Exception as exc:  # noqa: BLE001
            print(f"{gesture} retry {attempt+1} failed: {exc}", flush=True)
            time.sleep(15)
    return False


def main() -> None:
    os.makedirs(OUT_DIR, exist_ok=True)
    failed = []
    for gesture in ORDER:
        out_path = os.path.join(
            OUT_DIR, f"multiplayer_hand_mycharacter-my_character_{gesture}.png"
        )
        if not gen_one(gesture, GESTURES[gesture], out_path):
            failed.append(gesture)
        time.sleep(10)
    if failed:
        print(f"FAILED: {failed}", flush=True)
        sys.exit(1)
    print("all done", flush=True)


if __name__ == "__main__":
    main()
