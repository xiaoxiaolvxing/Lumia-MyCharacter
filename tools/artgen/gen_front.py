# -*- coding: utf-8 -*-
"""基于三视图（turnaround_2_b）生成正面全身图。
1) PIL 裁剪三视图左侧正面视图 -> lumia_front_crop.png
2) 图生图（edits 端点，失败回退 generations+image 字段）出 2 张干净正面立绘
   -> lumia_front_7.png / lumia_front_8.png（去幽灵、白底、A-pose）
用法：python.exe gen_front.py
"""
import base64
import io
import json
import mimetypes
import os
import sys
import time
import urllib.request
import uuid

from PIL import Image

BASE = os.path.dirname(os.path.abspath(__file__))
BASE_URL = "https://guanglianai.pro/v1"
API_KEY = os.environ.get("RELAY_API_KEY")
if not API_KEY:
    raise SystemExit("请通过 RELAY_API_KEY 环境变量提供图像服务密钥。")
MODEL = "gpt-image-2.6-sunburst"
REF = os.path.join(BASE, "art", "turnaround", "lumia_turnaround_2_b.png")
OUT_DIR = os.path.join(BASE, "art", "single")

I2I_PROMPT = (
    "Using the character from the provided character turnaround sheet as the exact reference, "
    "draw only her FRONT view as a single full-body standing illustration: standing upright facing "
    "the viewer in a relaxed A-pose (arms slightly away from body, legs straight), feet flat on the "
    "ground, entire body from head to feet visible and centered, plain pure white background. "
    "Keep every outfit detail identical to the reference sheet: dark navy detective cap with gold "
    "emblem and hanging paper talisman, silver-white hair with light blue streaks in a side ponytail, "
    "heterochromia eyes (left ice-blue, right violet), white shirt, red necktie, short white cape with "
    "navy lining and gold trim with gold tassel, dark navy pleated mini skirt with gold star sparkles, "
    "gold pocket watch on chain at the hip, black thigh strap with gold buckle, black thigh-high "
    "stockings, mismatched gloves (black fingerless on right hand, white on left), dark navy lace-up "
    "boots with gold buckles. Clean crisp anime line art with soft cel shading. "
    "No floating spirits, no ghosts, no wisps, no companions, no text, no watermark."
)

HEADERS_JSON = {
    "Authorization": f"Bearer {API_KEY}",
    "Content-Type": "application/json",
    # Cloudflare 拦默认 Python UA（1010），必须伪装浏览器
    "User-Agent": (
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
        "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36"
    ),
    "Accept": "application/json",
}


def crop_front() -> None:
    """三视图 2_b 为左中右排列，裁左侧 1/3 为正面视图。"""
    img = Image.open(REF)
    w, h = img.size
    front = img.crop((0, 0, w // 3, h))
    os.makedirs(OUT_DIR, exist_ok=True)
    out = os.path.join(OUT_DIR, "lumia_front_crop.png")
    front.save(out)
    print(f"裁剪完成 -> {out} ({front.size[0]}x{front.size[1]})", flush=True)


def post_multipart(url: str, fields: dict, file_field: str, file_bytes: bytes,
                   file_name: str, timeout: int = 300) -> dict:
    boundary = "----dsh" + uuid.uuid4().hex
    buf = io.BytesIO()
    for k, v in fields.items():
        buf.write(f"--{boundary}\r\nContent-Disposition: form-data; name=\"{k}\"\r\n\r\n{v}\r\n".encode())
    mime = mimetypes.guess_type(file_name)[0] or "image/png"
    buf.write(
        f"--{boundary}\r\nContent-Disposition: form-data; name=\"{file_field}\"; "
        f"filename=\"{file_name}\"\r\nContent-Type: {mime}\r\n\r\n".encode()
    )
    buf.write(file_bytes)
    buf.write(f"\r\n--{boundary}--\r\n".encode())
    headers = dict(HEADERS_JSON)
    headers["Content-Type"] = f"multipart/form-data; boundary={boundary}"
    req = urllib.request.Request(url, data=buf.getvalue(), headers=headers, method="POST")
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def post_json(url: str, payload: dict, timeout: int = 300) -> dict:
    req = urllib.request.Request(
        url, data=json.dumps(payload).encode("utf-8"), headers=HEADERS_JSON, method="POST"
    )
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def i2i_one(index: int, seed: int) -> None:
    out_path = os.path.join(OUT_DIR, f"lumia_front_{index}.png")
    with open(REF, "rb") as f:
        ref_bytes = f.read()
    data_url = "data:image/png;base64," + base64.b64encode(ref_bytes).decode()
    t0 = time.time()
    print(f"[{index}] 图生图中 (seed={seed}) ...", flush=True)
    try:
        data = post_multipart(
            BASE_URL + "/images/edits",
            {"model": MODEL, "prompt": I2I_PROMPT, "n": "1",
             "size": "2048x2048", "seed": str(seed)},
            "image", ref_bytes, "reference.png",
        )
    except Exception as exc:  # noqa: BLE001
        print(f"[{index}] edits 端点失败（{exc}），回退 generations+image 字段", flush=True)
        data = post_json(BASE_URL + "/images/generations", {
            "model": MODEL, "prompt": I2I_PROMPT, "image": data_url,
            "n": 1, "size": "2048x2048", "seed": seed, "output_format": "png",
        })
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
    crop_front()
    failed = []
    for idx, sd in ((7, 20261226), (8, 20261227)):
        try:
            i2i_one(idx, sd)
        except Exception as exc:  # noqa: BLE001
            print(f"[{idx}] 失败：{exc}", flush=True)
            failed.append(idx)
        time.sleep(20)
    if failed:
        print(f"失败编号：{failed}", flush=True)
        sys.exit(1)
    print("全部完成", flush=True)
