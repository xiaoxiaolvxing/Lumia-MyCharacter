#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""选人界面动态背景素材：环境背景 + 角色立绘（两张分离图层）。

为什么分层：
    原版 char_select_bg_<id>.tscn 的层次是 背景(静态PNG+流动shader) + 粒子光点
    + Spine 角色骨骼动画。我们用 AI 出「背景」「立绘」两张静态图，
    再在 tscn 里叠加原版同款 shader/粒子 + 立绘假呼吸，获得接近原版的动态感。
    分层是动态效果的前提：shader 只作用于背景层，立绘独立浮动。

规格：
    背景 bg     1920x1080 满幅 RGBA（横向，夜色侦探事务所氛围，中央偏右留空给立绘）
    立绘 char   1024x1536 透明底全身像（16 倍数；游戏内等比缩放到画布高约 92%）

用法（在 tools/artgen 目录下）：
    python gen_select_bg.py --dry-run
    python gen_select_bg.py --candidates 2
    python gen_select_bg.py --accept <bg.png> <char.png>
    python gen_select_bg.py
"""

from __future__ import annotations

import argparse
import io
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

import artgen as ag

HERE = Path(__file__).resolve().parent
PREVIEW = HERE / "art" / "preview" / "select_bg"

BG_SIZE = (1920, 1080)
CHAR_SIZE = (1024, 1536)
BG_GEN = "1920x1088"        # 16 倍数（1080 不是），比例 30:17 合规
CHAR_GEN = "1024x1536"

# --------------------------------------------------------------------------- #
# 提示词（外观锚点与 gen_icon_head.py / gen_select_and_marker.py 一致）
# --------------------------------------------------------------------------- #

LOOK = (
    "Lumia (petite lively teen girl detective, white hair with pale-blue inner streaks, "
    "side ponytail, heterochromia eyes one bright cyan and one glowing violet, "
    "crooked detective peaked cap pinned with a paper talisman ribbon, "
    "ivory-white and dark-indigo two-tone short detective capelet, "
    "white shirt with red necktie, dark-indigo pleated skirt, gold pocket-watch chain on chest)"
)

BG_PROMPT = (
    "masterpiece, best quality, anime style visual novel background, no people, no characters, "
    "moody detective agency office interior at night, "
    "tall arched window with moonlight streaming in on the LEFT side, "
    "large antique wall clock, floating dust motes in light beams, "
    "wooden desk with case files and a green banker lamp on the right, "
    "scattered paper talismans with eastern calligraphy, "
    "dark indigo and deep teal color palette with warm gold lamp accents, "
    "gothic detective mystery blended with eastern occult folklore, "
    "painterly cel shading, soft volumetric moonlight, atmospheric fog near the floor, "
    "wide 16:9 composition, empty space in the center-right for a character to stand, "
    "no text, no watermark, no border"
)

BG_NEGATIVE = (
    "people, person, character, human, silhouette, figure, "
    "text, watermark, signature, border, frame, UI, "
    "blurry, lowres, realistic photo, 3d render, oversaturated"
)

CHAR_PROMPT = (
    "masterpiece, best quality, anime style, full body character illustration, "
    "standing pose facing viewer, confident playful smile, "
    "one hand on her hip, the other holding up a glowing magnifying glass, "
    "slight three-quarter view, dynamic lively stance with one foot forward, "
    f"{LOOK}, "
    "isolated on a completely flat pure white background, "
    "clean full silhouette with nothing cropped, head to toe visible, "
    "gothic detective mystery blended with eastern occult folklore, "
    "deep indigo and warm gold contrasting palette, cel shading with painterly depth, "
    "soft rim light, crisp clean lineart, vibrant lighting"
)

CHAR_NEGATIVE = (
    "background elements, scenery, room, furniture, window, "
    "multiple characters, extra limbs, bad hands, extra digits, "
    "cropped head, cropped feet, sitting, "
    "text, watermark, signature, frame, border, "
    "realistic photo, 3d render"
)


# --------------------------------------------------------------------------- #
# 后处理
# --------------------------------------------------------------------------- #

def sentinel_flood_alpha(img: Image.Image) -> Image.Image:
    """泛洪抠近白背景（纯白 isolated 底）。"""
    rgb = img.convert("RGB")
    w, h = rgb.size
    work = rgb.copy()
    sentinel = (255, 0, 255)
    seeds = [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1),
             (w // 2, 0), (w // 2, h - 1), (0, h // 2), (w - 1, h // 2),
             (w // 4, 0), (3 * w // 4, 0)]
    for pt in seeds:
        if work.getpixel(pt) != sentinel:
            ImageDraw.floodfill(work, pt, sentinel, thresh=30)
    px = work.load()
    mask = Image.new("L", (w, h), 255)
    mp = mask.load()
    for y in range(h):
        for x in range(w):
            if px[x, y] == sentinel:
                mp[x, y] = 0
    # 收缩 1px 再羽化，去掉白边
    mask = mask.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(1.0))
    out = img.convert("RGBA")
    out.putalpha(mask)
    return out


def fit_bg(img: Image.Image, size: tuple[int, int]) -> Image.Image:
    """背景：cover 裁切到 1920x1080，保持 RGBA（shader 需要纹理完整）。"""
    img = img.convert("RGBA")
    tw, th = size
    scale = max(tw / img.width, th / img.height)
    nw, nh = max(tw, int(img.width * scale + 0.5)), max(th, int(img.height * scale + 0.5))
    img = img.resize((nw, nh), Image.LANCZOS)
    x = (nw - tw) // 2
    y = (nh - th) // 2
    return img.crop((x, y, x + tw, y + th))


def fit_char(img: Image.Image, size: tuple[int, int]) -> Image.Image:
    """立绘：抠图 → 主体底边对齐、高占 98%。"""
    img = sentinel_flood_alpha(img)
    bbox = img.getchannel("A").getbbox()
    if bbox is None:
        return img.resize(size, Image.LANCZOS)
    body = img.crop(bbox)
    tw, th = size
    scale = min((tw * 0.92) / body.width, (th * 0.98) / body.height)
    nw, nh = max(1, int(body.width * scale)), max(1, int(body.height * scale))
    body = body.resize((nw, nh), Image.LANCZOS)
    canvas = Image.new("RGBA", size, (0, 0, 0, 0))
    canvas.alpha_composite(body, ((tw - nw) // 2, th - nh))
    return canvas


# --------------------------------------------------------------------------- #
# 主流程
# --------------------------------------------------------------------------- #

def _checker(cell: int) -> Image.Image:
    bg = Image.new("RGBA", (cell, cell), (24, 26, 32, 255))
    d = ImageDraw.Draw(bg)
    for yy in range(0, cell, 32):
        for xx in range(0, cell, 32):
            if (xx // 32 + yy // 32) % 2 == 0:
                d.rectangle([xx, yy, xx + 31, yy + 31], fill=(52, 55, 64, 255))
    return bg


def gen_one(prompt: str, negative: str, gen_size: str, fit, out_size, tag: str, n: int) -> list[Path]:
    PREVIEW.mkdir(parents=True, exist_ok=True)
    made = []
    for i in range(n):
        ag.log(f"[{tag} {i + 1}/{n}] 生成…")
        try:
            raw = ag.generate(ag.load_config(), prompt + ", " + negative, None, size=gen_size)
        except Exception as exc:                          # noqa: BLE001
            ag.log(f"    失败: {type(exc).__name__}: {exc}")
            continue
        img = Image.open(io.BytesIO(raw)).convert("RGBA")
        out = fit(img, out_size)
        dst = PREVIEW / f"{tag}_v{i + 1}.png"
        out.save(dst)
        made.append(dst)
        ag.log(f"    -> {dst}")
    return made


def cmd_dry_run() -> int:
    print(f"背景: API {BG_GEN} -> {BG_SIZE}")
    print(f"立绘: API {CHAR_GEN} -> {CHAR_SIZE} 透明底")
    print("\n=== BG PROMPT ===\n" + BG_PROMPT)
    print("\n=== CHAR PROMPT ===\n" + CHAR_PROMPT)
    return 0


def cmd_candidates(n: int) -> int:
    bg = gen_one(BG_PROMPT, BG_NEGATIVE, BG_GEN, fit_bg, BG_SIZE, "bg", n)
    ch = gen_one(CHAR_PROMPT, CHAR_NEGATIVE, CHAR_GEN, fit_char, CHAR_SIZE, "char", n)

    # 合成预览：背景 + 每张立绘叠上去看效果
    PREVIEW.mkdir(parents=True, exist_ok=True)
    if bg:
        base = Image.open(bg[0]).convert("RGBA")
        W, H = 1280, 720
        base_v = base.resize((W, H), Image.LANCZOS)
        for i, p in enumerate(ch):
            comp = base_v.copy()
            ci = Image.open(p).convert("RGBA")
            cs = int(H * 0.92)
            cw = int(ci.width * cs / ci.height)
            ci = ci.resize((cw, cs), Image.LANCZOS)
            comp.alpha_composite(ci, (W - cw - 60, H - cs))
            dst = PREVIEW / f"_composite_v{i + 1}.png"
            comp.save(dst)
            ag.log(f"合成预览 -> {dst}")

    # 立绘抠图质量检查（棋盘底）
    for i, p in enumerate(ch):
        im = Image.open(p).convert("RGBA")
        cell = 360
        bgc = _checker(cell)
        scale = min((cell - 16) / im.width, (cell - 16) / im.height)
        im2 = im.resize((max(1, int(im.width * scale)), max(1, int(im.height * scale))), Image.LANCZOS)
        bgc.alpha_composite(im2, ((cell - im2.width) // 2, (cell - im2.height) // 2))
        dst = PREVIEW / f"_char_check_v{i + 1}.png"
        bgc.save(dst)
    return 0 if (bg and ch) else 1


def cmd_accept(bg_p: str, char_p: str) -> int:
    out_dir = HERE.parent.parent / "MyCharacter" / "images" / "charui" / "select_bg"
    out_dir.mkdir(parents=True, exist_ok=True)
    bg = fit_bg(Image.open(bg_p), BG_SIZE)
    bg.save(out_dir / "select_bg_char_name.png")
    ch = fit_char(Image.open(char_p), CHAR_SIZE)
    ch.save(out_dir / "select_char_char_name.png")
    ag.log(f"背景 + 立绘 -> {out_dir}")

    # 最终合成预览
    W, H = 1280, 720
    comp = bg.resize((W, H), Image.LANCZOS)
    cs = int(H * 0.92)
    cw = int(ch.width * cs / ch.height)
    ch2 = ch.resize((cw, cs), Image.LANCZOS)
    comp.alpha_composite(ch2, (W - cw - 60, H - cs))
    pp = Path(r"D:\STS2Mods\_preview\select_bg_final.png")
    comp.save(pp)
    ag.log(f"预览 -> {pp}")
    return 0


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--candidates", type=int, default=0)
    ap.add_argument("--accept", nargs=2, metavar=("BG", "CHAR"))
    a = ap.parse_args()

    if a.dry_run:
        return cmd_dry_run()
    if a.accept:
        return cmd_accept(a.accept[0], a.accept[1])
    rc = cmd_candidates(1)
    if rc != 0:
        return rc
    return cmd_accept(str(PREVIEW / "bg_v1.png"), str(PREVIEW / "char_v1.png"))


if __name__ == "__main__":
    sys.exit(main())
