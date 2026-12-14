# -*- coding: utf-8 -*-
"""去除 lumia_front_9.png 上的金色光点/灵气特效，仅保留人物服饰与物品。
输入图先降采样到 1024 以规避网关 524 超时；edits 端点，high 失败回退 medium。
输出：tools/artgen/art/single/lumia_front_12.png
用法：python.exe gen_front_clean.py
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
SRC = os.path.join(BASE, "art", "single", "lumia_front_9.png")
OUT = os.path.join(BASE, "art", "single", "lumia_front_12.png")

PROMPT = (
    "Remove ALL golden light effects from this image: the glowing magical swirls around the "
    "magnifying glass, the glowing runes and sparkles around the notebook, the golden energy "
    "wisps, light dots, sparkles and aura. Fill those areas with the plain white background. "
    "Keep the girl EXACTLY the same: same pose, same face, same silver side ponytail with blue "
    "streaks, same outfit and colors, same detective cap with paper talisman, same red tie, "
    "same white cape with navy lining, same pleated skirt, same dual-face pocket watch, same "
    "notebook, same magnifying glass, same gloves, stockings, boots, same line art and cel "
    "shading style. Only delete the golden glow effects and sparkles."
)
NEGATIVE = "golden glow, sparkles, light particles, magic swirls, aura, energy wisps, text, watermark"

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
    img = Image.open(SRC).convert("RGB")
    img = img.resize((1024, 1024), Image.LANCZOS)
    bio = io.BytesIO()
    img.save(bio, format="PNG")
    src_bytes = bio.getvalue()

    last_err = None
    for quality in ("high", "high", "medium"):
        try:
            t0 = time.time()
            print(f"edits 生成中 (quality={quality}) ...", flush=True)
            data = post_multipart(
                BASE_URL + "/images/edits",
                {"model": MODEL, "prompt": PROMPT, "negative_prompt": NEGATIVE,
                 "n": "1", "size": "2048x2048", "quality": quality, "seed": "20261229"},
                "image", src_bytes, "input.png",
            )
            item = data["data"][0]
            blob = base64.b64decode(item["b64_json"]) if item.get("b64_json") else urllib.request.urlopen(item["url"], timeout=280).read()
            with open(OUT, "wb") as f:
                f.write(blob)
            print(f"完成 -> {OUT} ({len(blob)//1024} KB, {time.time()-t0:.0f}s)", flush=True)
            return
        except Exception as exc:  # noqa: BLE001
            last_err = exc
            print(f"quality={quality} 失败：{exc}", flush=True)
            time.sleep(20)
    print(f"全部失败：{last_err}", flush=True)
    sys.exit(1)


if __name__ == "__main__":
    main()
