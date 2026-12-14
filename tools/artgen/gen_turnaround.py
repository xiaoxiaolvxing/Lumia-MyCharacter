# /// script
# requires-python = ">=3.10"
# /// #
"""生成露弥娅角色三视图（供 Tripo 图生 3D 用）。
用法：python.exe gen_turnaround.py
输出：tools/artgen/art/turnaround/lumia_turnaround_{1,2,3}.png
"""
import base64
import json
import os
import sys
import time
import urllib.request

BASE_URL = "https://guanglianai.pro/v1"
API_KEY = os.environ.get("RELAY_API_KEY")
if not API_KEY:
    raise SystemExit("请通过 RELAY_API_KEY 环境变量提供图像服务密钥。")
MODEL = "gpt-image-2.6-sunburst"
SIZE = "2048x2048"  # 16 倍数、1:1、方形利于 Tripo 建模

# 严格按 character.json 设定全量拼装（anchor + style + turnaround 构图），
# 附加三视图特有要求：三个标准视角、同一角色、中性站姿（T-pose 变体，便于 Tripo）。
PROMPT = """masterpiece, best quality, anime style, official character reference sheet, \
THREE-VIEW TURNAROUND (front view, side view, back view) of THE SAME character, \
three full-body figures side by side on one clean flat light-gray background, \
all three views share identical height, proportions, colors and outfit details, \
neutral A-pose stance (arms slightly away from body, legs slightly apart), \
strictly consistent across all three views:

CHARACTER (follow EXACTLY, do not omit or alter any item):
- Lumia, petite lively teenage girl detective, youthful, flat chest, 152cm
- white hair with faint pale-blue inner streaks, side ponytail with asymmetric bangs
- heterochromia eyes: left eye bright cyan blue, right eye glowing violet
- small crooked detective peaked cap with a paper talisman ribbon pinned on it
- cropped two-tone detective trench capelet (ivory white outside, dark indigo lining)
- collared white shirt, loose red necktie
- high-waisted pleated navy miniskirt
- thigh-high socks, cute lace-up ankle boots
- mismatched fingerless gloves (black on one hand, white on the other)
- antique double-sided brass pocket watch clipped at her waist
- two tiny cute translucent floating spirit wisps hovering beside her

STYLE: gothic detective mystery blended with eastern occult folklore, \
deep indigo and warm gold contrasting palette, cel shading with painterly depth, \
soft rim light, crisp clean lineart, vibrant colors, official game art quality.

REQUIREMENTS: full body visible head to toe in every view, \
no text, no labels, no watermark, no frame, single flat background, \
even soft lighting with no harsh shadows, \
front view on the left facing the viewer, side view in the middle profile, back view on the right."""

NEGATIVE = (
    "lowres, bad anatomy, bad hands, extra digits, missing fingers, blurry, watermark, "
    "text, labels, signature, UI frame, card border, realistic photo, mature woman, "
    "overly tall, inconsistent outfit between views, different characters"
)

HEADERS = {
    "Authorization": f"Bearer {API_KEY}",
    "Content-Type": "application/json",
    # 站点挂了 Cloudflare，默认 Python UA 会被 1010 拦截，必须伪装浏览器
    "User-Agent": (
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
        "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36"
    ),
    "Accept": "application/json",
}


def post(url: str, payload: dict, timeout: int = 300) -> dict:
    req = urllib.request.Request(
        url, data=json.dumps(payload).encode("utf-8"), headers=HEADERS, method="POST"
    )
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def gen_one(index: int, seed: int, quality: str = "high") -> None:
    out_dir = r"D:\STS2Mods\MyCharacter\tools\artgen\art\turnaround"
    import os

    os.makedirs(out_dir, exist_ok=True)
    out_path = os.path.join(out_dir, f"lumia_turnaround_{index}_b.png")
    payload = {
        "model": MODEL,
        "prompt": PROMPT,
        "negative_prompt": NEGATIVE,
        "n": 1,
        "size": SIZE,
        "quality": quality,
        "output_format": "png",
        "seed": seed,
    }
    t0 = time.time()
    print(f"[{index}] 生成中 (seed={seed}, quality={quality}) ...", flush=True)
    data = post(BASE_URL + "/images/generations", payload)
    item = data["data"][0]
    if item.get("b64_json"):
        blob = base64.b64decode(item["b64_json"])
    else:
        with urllib.request.urlopen(item["url"], timeout=300) as resp:
            blob = resp.read()
    with open(out_path, "wb") as f:
        f.write(blob)
    print(f"[{index}] 完成 -> {out_path} ({len(blob)//1024} KB, {time.time()-t0:.0f}s)", flush=True)


if __name__ == "__main__":
    seeds = [20261213, 20261214, 20261215]
    failed = []
    for i, s in enumerate(seeds, 1):
        # 先 high，两次失败降 medium 保出图
        done = False
        for quality, attempts in (("high", 2), ("medium", 2)):
            for attempt in range(1, attempts + 1):
                try:
                    gen_one(i, s, quality)
                    done = True
                    break
                except Exception as exc:  # noqa: BLE001
                    print(f"[{i}] {quality} 第 {attempt} 次失败：{exc}", flush=True)
                    time.sleep(15 * attempt)
            if done:
                break
        if not done:
            failed.append(i)
    if failed:
        print(f"失败编号：{failed}", flush=True)
        sys.exit(1)
    print("全部完成", flush=True)
