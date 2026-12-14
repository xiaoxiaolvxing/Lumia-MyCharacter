# -*- coding: utf-8 -*-
"""生成露弥娅单张全身立绘 v2 —— 去除漂浮幽灵（Tripo 建模用，幽灵在游戏里走粒子特效）。
从 character.json 读原设定 prompt，剔除幽灵相关句子后出 3 张供人选 1。
用法：python.exe gen_single.py [编号...]
输出：tools/artgen/art/single/lumia_single_{4,5,6}.png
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
SIZE = "2048x2048"  # 16 倍数、1:1、方形利于 Tripo 建模

with open(os.path.join(BASE, "character.json"), encoding="utf-8") as f:
    CHAR = json.load(f)

# 剔除幽灵句（prompt 整行剔除；negative 追加压制词）
_WISP_LINE = "two tiny cute translucent floating spirit wisps"
_NEG_ADD = (
    "floating spirits, ghost, wisp, will-o-wisp, spirit orbs, "
    "floating creatures, familiar, small floating companion"
)


def strip_wisps(text: str) -> str:
    lines = [ln for ln in text.splitlines() if _WISP_LINE not in ln]
    out = "\n".join(lines)
    return out.replace(", ,", ",").strip()


PROMPT = strip_wisps(CHAR["prompt"]) + ", " + CHAR["style"]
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
    out_path = os.path.join(out_dir, f"lumia_single_{index}.png")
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
    # 支持命令行指定编号（默认 4,5,6），已存在的文件跳过，便于断点续跑
    todo = [int(a) for a in sys.argv[1:]] or [4, 5, 6]
    seeds = {4: 20261223, 5: 20261224, 6: 20261225}
    failed = []
    for i in todo:
        out_path = os.path.join(BASE, "art", "single", f"lumia_single_{i}.png")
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
            time.sleep(30)  # 降级前多等一会，避开限频
        if not done:
            failed.append(i)
        time.sleep(20)  # 编号间隔
    if failed:
        print(f"失败编号：{failed}", flush=True)
        sys.exit(1)
    print("全部完成", flush=True)
