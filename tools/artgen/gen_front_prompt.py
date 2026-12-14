# -*- coding: utf-8 -*-
"""按角色提示词直接文生图，生成"三视图正面板"式的正面全身立绘（Tripo 单图建模用）。
与 gen_single.py 的区别：prompt 末尾追加站立姿态约束（正面、A-pose、居中、全身），
其余设定（帽子符纸/双面怀表/笔记本/放大镜/中国结）不变，无幽灵。
用法：python.exe gen_front_prompt.py [编号...]
输出：tools/artgen/art/single/lumia_front_{9,10,11}.png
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
SIZE = "2048x2048"

with open(os.path.join(BASE, "character.json"), encoding="utf-8") as f:
    CHAR = json.load(f)

_WISP_LINE = "two tiny cute translucent floating spirit wisps"
_NEG_ADD = (
    "floating spirits, ghost, wisp, will-o-wisp, spirit orbs, "
    "floating creatures, familiar, small floating companion"
)

# 正面视图约束：模仿三视图正面板的姿态与构图
FRONT_SUFFIX = (
    "standing straight facing the viewer in a neutral A-pose, "
    "arms relaxed slightly away from her body, legs together, feet flat on the ground, "
    "full body from head to feet centered in frame, symmetrical front view like a character "
    "sheet reference, looking at the viewer with a confident smile"
)


def strip_wisps(text: str) -> str:
    lines = [ln for ln in text.splitlines() if _WISP_LINE not in ln]
    return "\n".join(lines).replace(", ,", ",").strip()


PROMPT = strip_wisps(CHAR["prompt"]) + ", " + CHAR["style"] + ", " + FRONT_SUFFIX
NEGATIVE = CHAR["negative"] + ", " + _NEG_ADD

HEADERS = {
    "Authorization": f"Bearer {API_KEY}",
    "Content-Type": "application/json",
    # Cloudflare 拦默认 Python UA（1010），必须伪装浏览器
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
    out_dir = os.path.join(BASE, "art", "single")
    os.makedirs(out_dir, exist_ok=True)
    out_path = os.path.join(out_dir, f"lumia_front_{index}.png")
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
    todo = [int(a) for a in sys.argv[1:]] or [9, 10, 11]
    seeds = {9: 20261226, 10: 20261227, 11: 20261228}
    failed = []
    for i in todo:
        out_path = os.path.join(BASE, "art", "single", f"lumia_front_{i}.png")
        if os.path.exists(out_path):
            print(f"[{i}] 已存在，跳过", flush=True)
            continue
        s = seeds[i]
        done = False
        for quality, attempts in (("high", 2), ("medium", 2)):
            for attempt in range(1, attempts + 1):
                try:
                    gen_one(i, s, quality)
                    done = True
                    break
                except Exception as exc:  # noqa: BLE001
                    print(f"[{i}] {quality} 第 {attempt} 次失败：{exc}", flush=True)
                    time.sleep(20 * attempt)
            if done:
                break
            time.sleep(30)
        if not done:
            failed.append(i)
        time.sleep(20)
    if failed:
        print(f"失败编号：{failed}", flush=True)
        sys.exit(1)
    print("全部完成", flush=True)
