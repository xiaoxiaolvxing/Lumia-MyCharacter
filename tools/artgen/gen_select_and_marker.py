#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""选人界面角色图 + 地图位置标记 生成脚本。

规格（原版实测，7 角色）：
    选人框图 char_select_<id>.png            132x196 RGBA（半身像，透明底，底部对齐）
    锁定版   char_select_<id>_locked.png     132x196（彩色版的低饱和压暗版）
    地图标记 map_marker_<id>.png             49x64 RGBA（竖幅徽章，顶部尖角指向上）

产物（写入模组 MyCharacter/images/charui/）：
    char_select_char_name.png                132x196
    char_select_char_name_locked.png         132x196
    map_marker_char_name.png                 49x64

注意：
    - 选人框图**抠图**后底部对齐、宽度占 88%（原版主体占画布 88~92% 宽）。
    - 地图标记是徽章设计，居中放置，高度占 94%。
    - 游戏侧路径：BaseLib CustomCharacterSelectIconPath / CustomMapMarkerPath，
      模组代码已接好（MyCharacter.cs L69-71）。

用法（在 tools/artgen 目录下）：
    python gen_select_and_marker.py --dry-run
    python gen_select_and_marker.py --candidates 2      # 每类出 2 张候选
    python gen_select_and_marker.py --accept <sel.png> <marker.png>
    python gen_select_and_marker.py                     # 默认各 1 张直接采用
"""

from __future__ import annotations

import argparse
import io
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

import artgen as ag

HERE = Path(__file__).resolve().parent
MOD_ROOT = HERE.parent.parent / "MyCharacter"
IMG = MOD_ROOT / "images" / "charui"
PREVIEW = HERE / "art" / "preview" / "select_marker"

SEL_SIZE = (132, 196)
MARKER_SIZE = (56, 72)      # 放大版：配合 Harmony 补丁的显示缩放（原版 49x64）
SEL_GEN = "1024x1536"       # 比例 2:3，16 倍数
MARKER_GEN = "768x1024"     # 比例 3:4 ≈ 49:64，16 倍数

# --------------------------------------------------------------------------- #
# 提示词（外观锚点与 gen_icon_head.py 一致，不得改动角色特征）
# --------------------------------------------------------------------------- #

LOOK = (
    "Lumia (petite lively teen girl detective, white hair with pale-blue inner streaks, "
    "side ponytail, heterochromia eyes one bright cyan and one glowing violet, "
    "crooked detective peaked cap pinned with a paper talisman ribbon, "
    "ivory-white and dark-indigo two-tone short detective capelet, "
    "white shirt with red necktie, mismatched black-and-white fingerless gloves)"
)

# 选人框图：定稿方向 = 正常姿势 + 自然微笑（sel_n2 采纳）。
# 俏皮感靠眼神与微笑传达，不靠夸张肢体。锚点按需取用（怀表不出镜），保留即兴发挥空间。
SEL_PROMPT = (
    "masterpiece, best quality, anime style, character select portrait icon, "
    "extreme close-up bust portrait, face is large and fills the upper half of the frame, "
    "framed from the top of the hat down to the chest, shoulders cropped by the side edges, "
    f"{LOOK}, "
    "calm natural pose, gentle friendly smile, bright clear eyes, "
    "playful charm in the expression, "
    "dark indigo night background with subtle floating gold clock hands and "
    "faint teal spirit wisps, atmospheric but simple background, "
    "gothic detective mystery blended with eastern occult folklore, "
    "deep indigo and warm gold contrasting palette, cel shading with painterly depth, "
    "soft rim light, crisp clean lineart, vibrant lighting"
)

SEL_NEGATIVE = (
    "full body, waist up wide shot, small face, distant view, legs, "
    "multiple characters, extra limbs, bad hands, extra digits, "
    "blurry, lowres, watermark, text, signature, UI frame, card border, "
    "realistic photo, 3d render"
)

MARKER_PROMPT = (
    "masterpiece, best quality, game map marker icon design, single emblem, "
    "a small vertical banner-shaped badge with a pointed top tip pointing upward, "
    "a tiny cute chibi detective girl face with white hair, pale-blue inner streaks "
    "and heterochromia cyan and violet eyes peeking from inside the badge, "
    "wearing her small crooked detective cap with a tiny paper talisman ribbon, "
    "a tiny cute translucent spirit wisp with a simple cute face floats beside the badge, "
    "decorated with a small double-faced gold pocket-watch emblem at the bottom, "
    "one face showing clock hands, the other glowing cyan spirit runes, "
    "flat game asset style, bold silhouette readable at small size, "
    "deep indigo and warm gold and ivory palette matching a detective theme, "
    "crisp clean outline, cel shading, isolated on pure white background"
)

MARKER_NEGATIVE = (
    "complex background, scenery, multiple emblems, text, watermark, blurry, lowres, "
    "realistic photo, 3d render, thin details, tiny unreadable details"
)


# --------------------------------------------------------------------------- #
# 抠图与排版
# --------------------------------------------------------------------------- #

def subject_alpha(img: Image.Image) -> Image.Image:
    """返回主体 alpha（L 模式）。优先现成 alpha，否则泛洪抠白底。"""
    if img.mode == "RGBA":
        a = img.getchannel("A")
        hist = a.histogram()
        if sum(hist[:10]) / float(a.width * a.height) > 0.05:
            return a

    rgb = img.convert("RGB")
    w, h = rgb.size
    work = rgb.copy()
    sentinel = (255, 0, 255)
    seeds = [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1),
             (w // 2, 0), (w // 2, h - 1), (0, h // 2), (w - 1, h // 2)]
    for pt in seeds:
        if work.getpixel(pt) != sentinel:
            ImageDraw.floodfill(work, pt, sentinel, thresh=32)
    px = work.load()
    mask = Image.new("L", (w, h), 255)
    mp = mask.load()
    for y in range(h):
        for x in range(w):
            if px[x, y] == sentinel:
                mp[x, y] = 0
    return mask.filter(ImageFilter.GaussianBlur(0.8))


def fit_sel(img: Image.Image, size: tuple[int, int]) -> Image.Image:
    """选人框图：**不抠图**，满幅裁切（cover）。

    原版实测：char_select_silent/ironclad 都是 100% 不透明方图，
    游戏里靠 char_select_button_mask.png（132x196 L8 蒙版）裁出圆角外形。
    我们若抠图留透明角，框内会露底，所以保留 AI 生成的氛围背景。
    """
    img = img.convert("RGBA")
    tw, th = size
    # cover 填充：等比放大到盖满画布再居中裁切
    scale = max(tw / img.width, th / img.height)
    nw, nh = max(tw, int(img.width * scale + 0.5)), max(th, int(img.height * scale + 0.5))
    img = img.resize((nw, nh), Image.LANCZOS)
    x = (nw - tw) // 2
    y = (nh - th) // 2
    out = img.crop((x, y, x + tw, y + th))
    out.putalpha(255)
    return out


def fit_marker(img: Image.Image, size: tuple[int, int]) -> Image.Image:
    """地图标记：抠图 → 徽章居中、高占 94%、宽占 92%。"""
    img.putalpha(subject_alpha(img))
    bbox = img.getchannel("A").getbbox()
    body = img.crop(bbox)

    tw, th = size
    scale = min((tw * 0.92) / body.width, (th * 0.94) / body.height)
    nw, nh = max(1, int(body.width * scale)), max(1, int(body.height * scale))
    body = body.resize((nw, nh), Image.LANCZOS)

    canvas = Image.new("RGBA", size, (0, 0, 0, 0))
    canvas.alpha_composite(body, ((tw - nw) // 2, (th - nh) // 2))
    return canvas


def make_locked(color: Image.Image) -> Image.Image:
    """锁定版：去饱和 + 压暗，保留原 alpha（原版 locked 就是暗色版）。"""
    g = ImageEnhance.Color(color).enhance(0.15)
    g = ImageEnhance.Brightness(g).enhance(0.55)
    out = g.copy()
    out.putalpha(color.getchannel("A"))
    return out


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


def gen_category(prompt: str, negative: str, gen_size: str,
                 fit, out_size: tuple[int, int], tag: str, n: int) -> list[Path]:
    """生成 n 张候选，返回产出路径列表。"""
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


def contact_sheet(paths: list[Path], cell: int, tag: str) -> Path | None:
    if not paths:
        return None
    sheet = Image.new("RGBA", (cell * len(paths) + 8, cell + 8), (40, 42, 50, 255))
    for i, p in enumerate(paths):
        im = Image.open(p).convert("RGBA")
        scale = min((cell - 16) / im.width, (cell - 16) / im.height)
        im = im.resize((max(1, int(im.width * scale)), max(1, int(im.height * scale))), Image.LANCZOS)
        bg = _checker(cell)
        bg.alpha_composite(im, ((cell - im.width) // 2, (cell - im.height) // 2))
        sheet.alpha_composite(bg, (i * cell + 4, 4))
    sp = PREVIEW / f"_{tag}_contact.png"
    sheet.save(sp)
    ag.log(f"预览: {sp}")
    return sp


def cmd_dry_run() -> int:
    print(f"选人框图: API {SEL_GEN} -> {SEL_SIZE}")
    print(f"地图标记: API {MARKER_GEN} -> {MARKER_SIZE}")
    print("\n=== SEL PROMPT ===\n" + SEL_PROMPT)
    print("\n=== MARKER PROMPT ===\n" + MARKER_PROMPT)
    return 0


def cmd_candidates(n: int) -> int:
    sel = gen_category(SEL_PROMPT, SEL_NEGATIVE, SEL_GEN, fit_sel, SEL_SIZE, "sel", n)
    contact_sheet(sel, 200, "sel")
    mk = gen_category(MARKER_PROMPT, MARKER_NEGATIVE, MARKER_GEN, fit_marker, MARKER_SIZE, "marker", n)
    contact_sheet(mk, 160, "marker")
    if not sel or not mk:
        return 1
    ag.log("挑选后: python gen_select_and_marker.py --accept <sel.png> <marker.png>")
    return 0


def cmd_accept(sel_p: str, marker_p: str) -> int:
    IMG.mkdir(parents=True, exist_ok=True)

    sel = Image.open(sel_p).convert("RGBA")
    sel = fit_sel(sel, SEL_SIZE)
    sel.save(IMG / "char_select_char_name.png")
    make_locked(sel).save(IMG / "char_select_char_name_locked.png")
    ag.log(f"选人框图 + 锁定版 -> {IMG}")

    mk = Image.open(marker_p).convert("RGBA")
    mk = fit_marker(mk, MARKER_SIZE) if mk.size != MARKER_SIZE else mk
    mk.save(IMG / "map_marker_char_name.png")
    ag.log(f"地图标记 -> {IMG}")

    # 放大预览：选人框(含锁定) + 标记
    S = 4
    prev = Image.new("RGBA", ((SEL_SIZE[0] * 2 + MARKER_SIZE[0]) * S + 64, SEL_SIZE[1] * S + 32),
                     (30, 32, 38, 255))
    x = 16
    for im in (sel, make_locked(sel), mk):
        big = im.resize((im.width * S, im.height * S), Image.NEAREST)
        prev.alpha_composite(big, (x, 16))
        x += big.width + 16
    pp = Path(r"D:\STS2Mods\_preview\select_marker_result.png")
    prev.save(pp)
    ag.log(f"预览 -> {pp}")
    ag.log("记得清理 .import 并重新 publish。")
    return 0


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--candidates", type=int, default=0)
    ap.add_argument("--accept", nargs=2, metavar=("SEL", "MARKER"))
    a = ap.parse_args()

    if a.dry_run:
        return cmd_dry_run()
    if a.accept:
        return cmd_accept(a.accept[0], a.accept[1])
    if a.candidates:
        return cmd_candidates(a.candidates)

    rc = cmd_candidates(1)
    if rc != 0:
        return rc
    return cmd_accept(str(PREVIEW / "sel_v1.png"), str(PREVIEW / "marker_v1.png"))


if __name__ == "__main__":
    sys.exit(main())
