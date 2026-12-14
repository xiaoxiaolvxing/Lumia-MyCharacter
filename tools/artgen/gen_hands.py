#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""多人猜拳手势 4 张（point / rock / paper / scissors）生成 + 裁切。

规格来自游戏 PCK 实测（不是猜的）：
    原版 7 个角色 × 4 姿势 = 24 张，全部 424×1200 RGBA。
    构图完全统一：手臂自画面底部竖直升起，袖子占底部约 30%，手掌在顶部。
    透明占比约 31.6%，主体 bbox 约 (64,16)-(323,1164)。

我们用 4 个 CustomArm*TexturePath 覆盖，路径由 PlaceholderCharacterModel 拼装：
    CustomArmPointingTexturePath => images/ui/hands/multiplayer_hand_<id>_point.png
    CustomArmRockTexturePath     => ..._rock.png
    CustomArmPaperTexturePath    => ..._paper.png
    CustomArmScissorsTexturePath => ..._scissors.png
注意命名与实际手势的对应（原版就是这样，point=食指，rock=握拳，paper=张开，scissors=剪刀手）。

用法（在 tools/artgen 目录下）：
    python gen_hands.py --dry-run
    python gen_hands.py --candidates 3
    python gen_hands.py --accept-dir art/preview/hands
    python gen_hands.py                     # 生成并直接采用

环境变量：RELAY_API_KEY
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
HANDS_DIR = IMG / "hands"
PREVIEW = HERE / "art" / "preview" / "hands"

# 原版实测尺寸与锚点
OUT_SIZE = (424, 1200)
BOTTOM_ANCHOR_Y = 1108   # 原版主体底边统一落点（底部留 92px 空白）
TOP_LIMIT = 20           # 原版最高手势（paper）顶端约在 y=12~26
# 比例 2896/1024 ≈ 1:2.83，在 1:3~3:1 内；两边都是 16 的倍数；总像素 2.97M 合规。
GEN_SIZE = "1024x2896"

SENTINEL = (255, 0, 255)

# 四种姿势的手型描述。键名必须与 CustomArm*TexturePath 的语义一致。
POSES = {
    "point": "index finger extended straight upward, other fingers curled into a loose fist, thumb resting to the side",
    "rock": "closed fist, all fingers curled tightly, thumb wrapped across the front",
    "paper": "open hand with all five fingers spread wide and extended straight upward, palm facing the viewer",
    "scissors": "index and middle fingers extended upward in a V sign, other fingers curled, thumb folded",
}

# 统一的手臂/服装锚点：露弥娅的侦探装束。
# 与 character.json 一致：白衬衫 + 红领带 + 象牙白/深靛蓝双色斗篷 + 黑白异色无指手套。
ARM_ANCHOR = (
    "Lumia's arm, pale skin, "
    "sleeve of a white collared shirt with a rolled cuff, "
    "ivory-white and dark-indigo two-tone detective capelet fabric draped over the forearm, "
    "mismatched black-and-white fingerless glove on the hand, "
    "a thin antique brass pocket-watch chain looped near the wrist"
)

STYLE = (
    "gothic detective mystery blended with eastern occult folklore, "
    "deep indigo and warm gold contrasting palette, cel shading with painterly depth, "
    "soft rim light, crisp clean lineart, vibrant lighting, "
    "game UI asset, single arm only, vertical composition, "
    "arm rising straight up from the bottom edge of the frame, "
    "sleeve occupying the lower third, hand and fingers at the top, "
    "isolated on a completely flat pure white background, no scenery, no border, no frame, "
    "no text, no watermark"
)

NEGATIVE = (
    "full body, face, head, torso, two arms, multiple hands, extra fingers, missing fingers, "
    "bad anatomy, blurry, lowres, watermark, text, signature, UI frame, "
    "realistic photo, 3d render, detailed background, gradient background, colored background, "
    "horizontal composition, arm pointing sideways"
)


def subject_alpha(img: Image.Image) -> Image.Image:
    """主体 alpha。优先用现成 alpha，否则边缘泛洪抠近白背景。"""
    if img.mode == "RGBA":
        a = img.getchannel("A")
        hist = a.histogram()
        if sum(hist[:10]) / float(a.width * a.height) > 0.05:
            return a

    rgb = img.convert("RGB")
    w, h = rgb.size
    work = rgb.copy()
    seeds = [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1),
             (w // 2, 0), (w // 2, h - 1), (0, h // 2), (w - 1, h // 2),
             (w // 4, 0), (3 * w // 4, 0), (w // 4, h - 1), (3 * w // 4, h - 1)]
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
    return mask.filter(ImageFilter.GaussianBlur(0.8))


def fit_canvas(img: Image.Image, size: tuple[int, int]) -> Image.Image:
    """按原版锚点摆放：**底边对齐**到固定 y，水平居中，不拉满画布。

    原版实测（7 个角色 × 4 姿势 = 28 张，全部一致）：
        - 画布 424×1200
        - 主体底边统一落在 y=1108（底部留 92px 空白，供游戏内旋转/阴影）
        - 左右不贴边：x 范围约 13~72 起，312~413 止（角色差异，但不为 0/423）
        - 顶部随手势浮动：rock 最低（127~197），point/scissors 约 13~50，paper 最高（12~26）
          => 说明锚点是「底边固定、手型自然向上生长」，不是「袖口对齐」

    我们的输入是生图，手型大小不一。这里按**底边对齐 + 高度归一**处理：
    先等比缩放到目标高度，再让底边贴到 BOTTOM_ANCHOR_Y。
    """
    bbox = img.getchannel("A").getbbox()
    if bbox is None:
        return Image.new("RGBA", size, (0, 0, 0, 0))
    body = img.crop(bbox)

    tw, th = size
    # 目标：底边到 BOTTOM_ANCHOR_Y，且整体高度不超过可用的臂长区域
    target_h = BOTTOM_ANCHOR_Y - TOP_LIMIT
    scale = min(target_h / body.height, (tw * 0.86) / body.width)
    nw, nh = max(1, int(body.width * scale)), max(1, int(body.height * scale))
    body = body.resize((nw, nh), Image.LANCZOS)

    canvas = Image.new("RGBA", size, (0, 0, 0, 0))
    x = (tw - nw) // 2
    y = BOTTOM_ANCHOR_Y - nh          # 底边对齐
    canvas.alpha_composite(body, (x, y))
    return canvas


def build_prompt(pose: str) -> str:
    return (
        "masterpiece, best quality, anime style, game UI hand asset, "
        f"{POSES[pose]}, "
        f"{ARM_ANCHOR}, "
        f"{STYLE}, "
        f"negative: {NEGATIVE}"
    )


def cmd_dry_run() -> int:
    print(f"输出尺寸: {OUT_SIZE[0]}x{OUT_SIZE[1]} (原版实测)")
    print(f"API 出图: {GEN_SIZE}")
    print(f"输出目录: {HANDS_DIR}")
    for p in POSES:
        print(f"\n----- {p} -----")
        print(build_prompt(p))
    print("\n提示：设置 RELAY_API_KEY 后才能出图。")
    return 0


def cmd_candidates(n: int) -> int:
    cfg = ag.load_config()
    PREVIEW.mkdir(parents=True, exist_ok=True)
    made: list[tuple[str, Path]] = []
    for pose in POSES:
        for i in range(n):
            ag.log(f"[{pose} {i + 1}/{n}] 生成…")
            try:
                raw = ag.generate(cfg, build_prompt(pose), None, size=GEN_SIZE)
            except SystemExit:
                raise
            except Exception as exc:                 # noqa: BLE001
                ag.log(f"    失败: {type(exc).__name__}: {exc}")
                continue
            img = Image.open(io.BytesIO(raw)).convert("RGBA")
            img.putalpha(subject_alpha(img))
            out = fit_canvas(img, OUT_SIZE)
            dst = PREVIEW / f"{pose}_v{i + 1}.png"
            out.save(dst)
            made.append((pose, dst))
            ag.log(f"    -> {dst}")

    if not made:
        ag.log("没有成功产出。")
        return 1

    # 对比图
    cell_w, cell_h = 212, 600
    sheet = Image.new("RGBA", (cell_w * n, cell_h * len(POSES)), (40, 42, 50, 255))
    d = ImageDraw.Draw(sheet)
    for pi, pose in enumerate(POSES):
        for i in range(n):
            p = PREVIEW / f"{pose}_v{i + 1}.png"
            if not p.exists():
                continue
            im = Image.open(p).convert("RGBA").resize((cell_w, cell_h), Image.LANCZOS)
            sheet.alpha_composite(im, (i * cell_w, pi * cell_h))
            d.text((i * cell_w + 6, pi * cell_h + 6), f"{pose} v{i+1}",
                   fill=(150, 230, 255, 255))
    sp = PREVIEW / "_contact_sheet.png"
    sheet.save(sp)
    ag.log(f"预览: {sp}")
    return 0


def cmd_accept_dir(src: str) -> int:
    """从目录按 <pose>.png 或 <pose>_v1.png 采用。"""
    d = Path(src)
    if not d.exists():
        ag.log(f"找不到目录 {d}")
        return 1
    HANDS_DIR.mkdir(parents=True, exist_ok=True)
    ok = 0
    for pose in POSES:
        cand = None
        for name in (f"{pose}.png", f"{pose}_v1.png"):
            if (d / name).exists():
                cand = d / name
                break
        if cand is None:
            ag.log(f"缺少 {pose}.png，跳过")
            continue
        img = Image.open(cand).convert("RGBA")
        img = fit_canvas(img, OUT_SIZE)
        # 命名必须与 CustomArm*TexturePath 的拼装一致
        dst = HANDS_DIR / f"multiplayer_hand_char_name_{pose}.png"
        img.save(dst)
        ag.log(f"{pose} -> {dst}")
        ok += 1
    ag.log(f"完成 {ok}/4。记得删 .import 并重新 publish。")
    return 0 if ok == 4 else 1


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--candidates", type=int, default=0)
    ap.add_argument("--accept-dir", type=str, default=None)
    a = ap.parse_args()

    if a.dry_run:
        return cmd_dry_run()
    if a.accept_dir:
        return cmd_accept_dir(a.accept_dir)
    if a.candidates:
        return cmd_candidates(a.candidates)

    rc = cmd_candidates(1)
    if rc != 0:
        return rc
    return cmd_accept_dir(str(PREVIEW))


if __name__ == "__main__":
    sys.exit(main())
