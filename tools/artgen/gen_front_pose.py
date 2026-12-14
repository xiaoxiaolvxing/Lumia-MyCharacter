# -*- coding: utf-8 -*-
"""基于 lumia_front_12.png（无光效正面图）生成空手标准绑骨姿势：
13号 = A-pose（双臂45°下垂，推荐），14号 = T-pose（双臂水平）。
去掉放大镜与笔记本，保留腰带怀表/中国结等挂件。输出到 art/single/。
用法：python.exe gen_front_pose.py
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
SRC = os.path.join(BASE, "art", "single", "lumia_front_12.png")

KEEP = (
    "Keep everything else exactly the same: same winking smile and face, silver side ponytail "
    "with light blue streaks, dark navy detective cap with hanging paper talisman, white shirt, "
    "red necktie, short white cape with navy lining and gold trim, dark navy pleated skirt, "
    "gold dual-face pocket watch hanging from the belt chain at her hip, navy tassel with "
    "chinese knot charm at the skirt, black fingerless glove on her right hand and white glove "
    "on her left hand, mismatched black and white thigh-high stockings, dark lace-up boots, "
    "plain pure white background, clean anime line art with soft cel shading. "
    "No props in hands, no magnifying glass, no book, no notebook, no golden glow, no sparkles, "
    "no text, no watermark."
)
POSES = {
    13: {
        "seed": "20261230",
        "prompt": (
            "Edit this character illustration: completely remove the magnifying glass from her "
            "right hand and the open notebook from her left hand, leaving both hands empty with "
            "fingers relaxed. Change her pose to a standard A-pose for 3D rigging: both arms "
            "straight and lowered symmetrically at her sides at about 45 degrees away from the "
            "body, palms facing slightly inward toward her thighs, legs straight, standing "
            "upright facing the viewer, full body centered. " + KEEP
        ),
    },
    14: {
        "seed": "20261231",
        "prompt": (
            "Edit this character illustration: completely remove the magnifying glass from her "
            "right hand and the open notebook from her left hand, leaving both hands empty with "
            "fingers relaxed. Change her pose to a standard T-pose for 3D rigging: both arms "
            "stretched straight out horizontally to her sides forming a letter T with the body, "
            "palms facing down, legs straight together, standing upright facing the viewer, "
            "full body centered. " + KEEP
        ),
    },
}

HEADERS = {
    "Authorization": f"Bearer {API_KEY}",
    "Content-Type": "application/json",
    "User-Agent": (
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 "
        "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36"
    ),
    "Accept": "application/json",
}


def post_multipart(url: str, fields: dict, file_field: str, file_bytes: bytes,
                   file_name: str, timeout: int = 280) -> dict:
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
    headers = dict(HEADERS)
    headers["Content-Type"] = f"multipart/form-data; boundary={boundary}"
    req = urllib.request.Request(url, data=buf.getvalue(), headers=headers, method="POST")
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def main() -> None:
    img = Image.open(SRC).convert("RGB").resize((1024, 1024), Image.LANCZOS)
    bio = io.BytesIO()
    img.save(bio, format="PNG")
    src_bytes = bio.getvalue()

    failed = []
    for idx, cfg in POSES.items():
        out_path = os.path.join(BASE, "art", "single", f"lumia_front_{idx}.png")
        done = False
        for quality in ("high", "medium"):
            try:
                t0 = time.time()
                print(f"[{idx}] {quality} 生成中 ...", flush=True)
                data = post_multipart(
                    BASE_URL + "/images/edits",
                    {"model": MODEL, "prompt": cfg["prompt"], "n": "1",
                     "size": "2048x2048", "quality": quality, "seed": cfg["seed"]},
                    "image", src_bytes, "input.png",
                )
                item = data["data"][0]
                blob = (base64.b64decode(item["b64_json"]) if item.get("b64_json")
                        else urllib.request.urlopen(item["url"], timeout=280).read())
                with open(out_path, "wb") as f:
                    f.write(blob)
                print(f"[{idx}] 完成 -> {out_path} ({len(blob)//1024} KB, {time.time()-t0:.0f}s)", flush=True)
                done = True
                break
            except Exception as exc:  # noqa: BLE001
                print(f"[{idx}] {quality} 失败：{exc}", flush=True)
                time.sleep(20)
        if not done:
            failed.append(idx)
        time.sleep(20)
    if failed:
        print(f"失败编号：{failed}", flush=True)
        sys.exit(1)
    print("全部完成", flush=True)


if __name__ == "__main__":
    main()
