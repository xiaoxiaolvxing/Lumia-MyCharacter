#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""顶栏头像「头部特写」图标生成 + 轮廓图生成。

为什么要重做：
    原版 STS2 的 character_icon_<id>.png 是**头部特写**（88x88，带透明背景，
    约 60~66% 透明），轮廓图 character_icon_<id>_outline.png 是它的**剪影向外膨胀
    2~4px**（纯白 RGB，仅 alpha 变化，面积约为图标 130~140%）。

    我们现有的 character_icon_char_name.png 是 128x128 的**全身小图**且不带 alpha，
    拿它做轮廓会得到一个不透明方块（实测 97.3% 不透明），在多人模式/遗物对话/图鉴里
    会糊成一坨白色。所以必须重做成头部特写。

产物：
    images/charui/character_icon_char_name.png           128x128 RGBA 透明底
    images/charui/character_icon_char_name_outline.png    88x88 纯白剪影

用法（在 tools/artgen 目录下）：
    python gen_icon_head.py --dry-run            # 只打印提示词与尺寸，不调 API
    python gen_icon_head.py --candidates 4       # 出 4 张候选到 art/preview/iconhead/
    python gen_icon_head.py --accept <file>      # 采用指定候选，写盘 + 生成轮廓
    python gen_icon_head.py                      # 无候选时直接生成 1 张并采用

环境变量：RELAY_API_KEY（绝不写进任何文件）
"""

from __future__ import annotations

import argparse
import io
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

import artgen as ag

HERE = Path(__file__).resolve().parent
MOD_ROOT = HERE.parent.parent / "MyCharacter"
IMG = MOD_ROOT / "images" / "charui"
PREVIEW = HERE / "art" / "preview" / "iconhead"

ICON_OUT = IMG / "character_icon_char_name.png"
OUTLINE_OUT = IMG / "character_icon_char_name_outline.png"

# 128x128 图标 + 88x88 轮廓（原版实测尺寸）
ICON_SIZE = (128, 128)
OUTLINE_SIZE = (88, 88)
DILATE_RADIUS = 3

# 生成尺寸：16 的倍数、比例 1:1，先大图再缩，保证细节
GEN_SIZE = "1024x1024"

SENTINEL = (255, 0, 255)

# --------------------------------------------------------------------------- #
# 提示词：复用 character.json 的外观锚点，只把构图换成头部特写
# --------------------------------------------------------------------------- #

PROMPT = (
    "masterpiece, best quality, anime style, character portrait icon, "
    "head and shoulders close-up, facing slightly to the viewer's right, "
    "clean bust shot framed tightly around the head, "
    # ---- 外观锚点（与 character.json 的 manual_anchor 一致，不得改动角色特征）----
    "Lumia (petite lively teen girl detective, white hair with pale-blue inner streaks, "
    "side ponytail, heterochromia eyes one bright cyan and one glowing violet, "
    "crooked detective peaked cap pinned with a paper talisman ribbon, "
    "ivory-white and dark-indigo two-tone short detective capelet, "
    "white shirt with red necktie), "
    "mischievous confident smile, winking with the violet eye, "
    # ---- 图标专用：背景必须纯净、便于抠图 ----
    "isolated on a completely flat pure white background, no background elements, "
    "no scenery, no border, no frame, no text, no watermark, "
    # ---- 画风：与 90 张卡图保持一致 ----
    "gothic detective mystery blended with eastern occult folklore, "
    "deep indigo and warm gold contrasting palette, cel shading with painterly depth, "
    "soft rim light, crisp clean lineart, vibrant lighting"
)

NEGATIVE = (
    "full body, wide shot, multiple characters, extra limbs, bad hands, extra digits, "
    "blurry, lowres, watermark, text, signature, UI frame, card border, "
    "realistic photo, 3d render, mature woman, detailed background, gradient background, "
    "colored background, scenery"
)


# --------------------------------------------------------------------------- #
# 抠图与轮廓
# --------------------------------------------------------------------------- #

def subject_alpha(img: Image.Image) -> Image.Image:
    """返回主体 alpha（L 模式）。优先用现成 alpha，否则从边缘泛洪抠近白背景。"""
    if img.mode == "RGBA":
        a = img.getchannel("A")
        hist = a.histogram()
        transparent = sum(hist[:10]) / float(a.width * a.height)
        if transparent > 0.05:
            return a

    rgb = img.convert("RGB")
    w, h = rgb.size
    work = rgb.copy()
    seeds = [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1),
             (w // 2, 0), (w // 2, h - 1), (0, h // 2), (w - 1, h // 2),
             (w // 4, 0), (3 * w // 4, h - 1)]
    for pt in seeds:
        if work.getpixel(pt) != SENTINEL:
            ImageDraw.floodfill(work, pt, SENTINEL, thresh=32)

    px = work.load()
    mask = Image.new("L", (w, h), 255)
    mp = mask.load()
    for y in range(h):
        for x in range(w):
            if px[x, y] == SENTINEL:
                mp[x, y] = 0
    # 边缘羽化，避免锯齿
    return mask.filter(ImageFilter.GaussianBlur(0.8))


def trim_and_pad(img: Image.Image, size: tuple[int, int], margin: float = 0.04) -> Image.Image:
    """按主体 bbox 居中裁切，再等比缩放到 size 内并留边距。"""
    alpha = img.getchannel("A")
    bbox = alpha.getbbox()
    if bbox is None:
        return img.resize(size, Image.LANCZOS)
    body = img.crop(bbox)

    tw, th = size
    avail_w = int(tw * (1 - margin * 2))
    avail_h = int(th * (1 - margin * 2))
    scale = min(avail_w / body.width, avail_h / body.height)
    nw, nh = max(1, int(body.width * scale)), max(1, int(body.height * scale))
    body = body.resize((nw, nh), Image.LANCZOS)

    canvas = Image.new("RGBA", size, (0, 0, 0, 0))
    canvas.alpha_composite(body, ((tw - nw) // 2, (th - nh) // 2))
    return canvas


def make_outline(icon: Image.Image, size: tuple[int, int]) -> Image.Image:
    """从图标 alpha 生成纯白剪影轮廓（膨胀 DILATE_RADIUS）。"""
    a = icon.getchannel("A").resize(size, Image.LANCZOS)
    k = DILATE_RADIUS * 2 + 1
    dil = a.filter(ImageFilter.MaxFilter(k)).filter(ImageFilter.GaussianBlur(0.6))

    out = Image.new("RGBA", size, (255, 255, 255, 0))
    out.putalpha(dil)
    return out


# --------------------------------------------------------------------------- #
# 主流程
# --------------------------------------------------------------------------- #

def cmd_dry_run() -> int:
    print("=== 生成尺寸 ===")
    print(f"  API 出图: {GEN_SIZE}")
    print(f"  图标输出: {ICON_SIZE[0]}x{ICON_SIZE[1]} RGBA")
    print(f"  轮廓输出: {OUTLINE_SIZE[0]}x{OUTLINE_SIZE[1]} 纯白剪影 (膨胀 {DILATE_RADIUS}px)")
    print("\n=== PROMPT ===")
    print(PROMPT)
    print("\n=== NEGATIVE ===")
    print(NEGATIVE)
    print("\n提示：设置环境变量 RELAY_API_KEY 后才能真正出图。")
    return 0


def cmd_candidates(n: int) -> int:
    cfg = ag.load_config()
    PREVIEW.mkdir(parents=True, exist_ok=True)
    made = []
    for i in range(n):
        ag.log(f"[{i + 1}/{n}] 生成头部特写…")
        try:
            raw = ag.generate(cfg, PROMPT + ", " + NEGATIVE, None, size=GEN_SIZE)
        except SystemExit:
            raise
        except Exception as exc:                      # noqa: BLE001
            ag.log(f"    失败: {type(exc).__name__}: {exc}")
            continue
        img = Image.open(io.BytesIO(raw)).convert("RGBA")
        alpha = subject_alpha(img)
        img.putalpha(alpha)
        icon = trim_and_pad(img, ICON_SIZE)
        dst = PREVIEW / f"iconhead_v{i + 1}.png"
        icon.save(dst)
        made.append(dst)
        ag.log(f"    -> {dst}")

    if not made:
        ag.log("没有成功产出任何候选。")
        return 1

    # 拼接预览（棋盘底，便于看透明）
    cols = len(made)
    cell = 256
    sheet = Image.new("RGBA", (cell * cols, cell), (40, 42, 50, 255))
    d = ImageDraw.Draw(sheet)
    for i, p in enumerate(made):
        im = Image.open(p).convert("RGBA").resize((cell, cell), Image.LANCZOS)
        bg = Image.new("RGBA", (cell, cell), (24, 26, 32, 255))
        # 棋盘格
        for yy in range(0, cell, 32):
            for xx in range(0, cell, 32):
                if (xx // 32 + yy // 32) % 2 == 0:
                    d.rectangle([xx, yy, xx + 31, yy + 31], fill=(52, 55, 64, 255))
        bg.alpha_composite(im)
        sheet.paste(bg, (i * cell, 0))
        d.text((i * cell + 6, 6), f"v{i + 1}", fill=(150, 230, 255, 255))
    sp = PREVIEW / "_contact_sheet.png"
    sheet.save(sp)
    ag.log(f"预览: {sp}")
    ag.log("挑选后运行: python gen_icon_head.py --accept <候选文件路径>")
    return 0


def cmd_accept(src: str) -> int:
    p = Path(src)
    if not p.exists():
        ag.log(f"找不到 {p}")
        return 1
    icon = Image.open(p).convert("RGBA")
    icon = trim_and_pad(icon, ICON_SIZE)
    IMG.mkdir(parents=True, exist_ok=True)
    icon.save(ICON_OUT)
    ag.log(f"图标 -> {ICON_OUT}")

    outline = make_outline(icon, OUTLINE_SIZE)
    outline.save(OUTLINE_OUT)
    ag.log(f"轮廓 -> {OUTLINE_OUT}")

    # 校验：轮廓应基本覆盖图标，且透明比例与原版同量级
    oa = outline.getchannel("A")
    opaque = sum(oa.histogram()[9:]) / float(OUTLINE_SIZE[0] * OUTLINE_SIZE[1])
    ia = icon.getchannel("A")
    icon_opaque = sum(ia.histogram()[9:]) / float(ICON_SIZE[0] * ICON_SIZE[1])
    ag.log(f"图标不透明占比 {icon_opaque * 100:.1f}%（原版 33~40% 为正常）")
    ag.log(f"轮廓不透明占比 {opaque * 100:.1f}%（原版约 45~55% 为正常）")

    # 预览
    prev = Image.new("RGBA", (ICON_SIZE[0] * 2 + OUTLINE_SIZE[0] + 32, 128), (30, 32, 38, 255))
    prev.alpha_composite(icon, (0, 0))
    dark = Image.new("RGBA", OUTLINE_SIZE, (24, 26, 32, 255))
    dark.alpha_composite(outline)
    prev.paste(dark, (ICON_SIZE[0] + 16, (128 - OUTLINE_SIZE[1]) // 2))
    light = Image.new("RGBA", OUTLINE_SIZE, (245, 245, 248, 255))
    light.alpha_composite(outline)
    prev.paste(light, (ICON_SIZE[0] + OUTLINE_SIZE[0] + 32, (128 - OUTLINE_SIZE[1]) // 2))
    pp = Path(r"D:\STS2Mods\_preview\icon_head_result.png")
    prev.resize((prev.width * 3, prev.height * 3), Image.NEAREST).save(pp)
    ag.log(f"预览 -> {pp}")
    ag.log("记得删除对应 .import 并重新 publish。")
    return 0


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--candidates", type=int, default=0)
    ap.add_argument("--accept", type=str, default=None)
    a = ap.parse_args()

    if a.dry_run:
        return cmd_dry_run()
    if a.accept:
        return cmd_accept(a.accept)
    if a.candidates:
        return cmd_candidates(a.candidates)

    # 默认：生成 1 张并直接采用
    rc = cmd_candidates(1)
    if rc != 0:
        return rc
    first = PREVIEW / "iconhead_v1.png"
    if first.exists():
        return cmd_accept(str(first))
    return 1


if __name__ == "__main__":
    sys.exit(main())
