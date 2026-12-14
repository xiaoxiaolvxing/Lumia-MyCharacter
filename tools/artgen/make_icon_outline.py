"""生成 CustomIconOutlineTexturePath（顶栏头像轮廓）。

规格依据（从游戏 PCK 提取的原版实测）：
  - 原版 character_icon_<id>_outline.png = 88x88，RGBA，RGB 全 255（纯白），仅 alpha 变化
  - 轮廓 = 图标剪影向外膨胀 2~4px；100% 的图标不透明区域都落在轮廓内
  - 轮廓面积约为图标面积的 130~140%

我们的 character_icon_char_name.png 是 128x128 且**不带 alpha**（背景是烘焙进去的），
所以必须先抠主体，再膨胀、再填纯白。

用法：
  python make_icon_outline.py            # 生成并写盘
  python make_icon_outline.py --dry-run  # 只打印统计，不写盘
"""
from __future__ import annotations

import os
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SRC = r"D:\STS2Mods\MyCharacter\MyCharacter\images\charui\character_icon_char_name.png"
DST = r"D:\STS2Mods\MyCharacter\MyCharacter\images\charui\character_icon_char_name_outline.png"

OUT_SIZE = 88          # 与原版一致
DILATE_RADIUS = 3      # 原版膨胀 2~4px（88px 空间），取中值
SENTINEL = (255, 0, 255)


def subject_alpha(img: Image.Image) -> np.ndarray:
    """返回 0..1 的主体 alpha。已有 alpha 就直接用；否则从边缘泛洪抠背景。"""
    if img.mode == "RGBA":
        a = np.array(img.getchannel("A")).astype(np.float32) / 255.0
        if (a < 0.02).mean() > 0.05:      # 确实有透明背景
            return a
    rgb = img.convert("RGB")
    w, h = rgb.size
    work = rgb.copy()
    seeds = [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1),
             (w // 2, 0), (w // 2, h - 1), (0, h // 2), (w - 1, h // 2)]
    for pt in seeds:
        if work.getpixel(pt) != SENTINEL:
            ImageDraw.floodfill(work, pt, SENTINEL, thresh=30)
    arr = np.array(work)
    bg = (arr[:, :, 0] == 255) & (arr[:, :, 1] == 0) & (arr[:, :, 2] == 255)
    return (~bg).astype(np.float32)


def main() -> int:
    dry = "--dry-run" in sys.argv
    if not os.path.exists(SRC):
        print(f"ERROR: missing source {SRC}")
        return 1

    img = Image.open(SRC)
    print(f"source: {os.path.basename(SRC)}  {img.mode} {img.size}")

    alpha = subject_alpha(img)
    print(f"  subject coverage: {alpha.mean() * 100:.1f}%  "
          f"(transparent {(alpha < 0.02).mean() * 100:.1f}%)")

    # 主体 alpha 图 -> 单通道
    a_img = Image.fromarray((alpha * 255).astype(np.uint8), "L")
    a_img = a_img.resize((OUT_SIZE, OUT_SIZE), Image.LANCZOS)

    # 膨胀：MaxFilter 在 L 模式上做灰度最大值 = 形态学膨胀
    k = DILATE_RADIUS * 2 + 1
    dil = a_img.filter(ImageFilter.MaxFilter(k))
    # 轻微柔化边缘，避免锯齿
    dil = dil.filter(ImageFilter.GaussianBlur(0.6))

    a_out = np.array(dil).astype(np.float32) / 255.0
    a_out = np.clip((a_out - 0.18) / 0.82, 0.0, 1.0)   # 提高对比，去掉灰雾

    # 纯白 RGB + alpha（与原版一致）
    out = np.zeros((OUT_SIZE, OUT_SIZE, 4), dtype=np.uint8)
    out[:, :, 0] = 255
    out[:, :, 1] = 255
    out[:, :, 2] = 255
    out[:, :, 3] = (a_out * 255).astype(np.uint8)

    res = Image.fromarray(out, "RGBA")
    opaque = (out[:, :, 3] > 8)
    print(f"  outline size {res.size}  opaque {opaque.sum()} "
          f"({opaque.mean() * 100:.1f}%)")

    if dry:
        print("dry-run: not written")
        return 0

    res.save(DST)
    print(f"written -> {DST}")

    # 预览：白底 + 深底各一份
    prev = Image.new("RGBA", (OUT_SIZE * 2 + 16, OUT_SIZE), (0, 0, 0, 0))
    light = Image.new("RGBA", (OUT_SIZE, OUT_SIZE), (245, 245, 248, 255))
    dark = Image.new("RGBA", (OUT_SIZE, OUT_SIZE), (24, 26, 32, 255))
    # 轮廓在浅底上几乎看不见（白剪影），所以深底是主要判据
    light.alpha_composite(res)
    dark.alpha_composite(res)
    prev.paste(light, (0, 0))
    prev.paste(dark, (OUT_SIZE + 16, 0))
    pp = r"D:\STS2Mods\_preview\icon_outline_preview.png"
    prev.resize((prev.width * 3, prev.height * 3), Image.NEAREST).save(pp)
    print(f"preview -> {pp}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
