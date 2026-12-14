#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""不依赖生图 API 的猜拳手势：纯代码绘制（占位版）。

定位说明：
    这是 RELAY_API_KEY 未配置时的**占位方案**，画质明显低于 AI 生图版。
    它的唯一价值是让多人猜拳界面不出现铁甲战士的手。
    等 key 到位后，用 gen_hands.py 生成正式版覆盖同名文件即可。

规格（与生图版一致，来自游戏 PCK 实测）：
    424×1200 RGBA。手臂自底部竖直升起，袖子占底部约 30%，手掌在顶部。
    原版主体 bbox ≈ (64,16)-(323,1164)，透明占比约 31.6%。
    命名 multiplayer_hand_char_name_{point,rock,paper,scissors}.png

画风：扁平赛璐璐 + 深靛蓝/象牙白/暖金，与模组同色系。

用法：
    python draw_hands.py            # 生成 4 张到 images/charui/hands/
    python draw_hands.py --preview  # 只出对比图
"""

from __future__ import annotations

import math
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

HERE = Path(__file__).resolve().parent
MOD_ROOT = HERE.parent.parent / "MyCharacter"
HANDS_DIR = MOD_ROOT / "images" / "charui" / "hands"

W, H = 424, 1200

# ---- 纵向布局（按原版比例）----
HAND_TOP = 60          # 指尖最高处
PALM_TOP = 200         # 掌部上沿
WRIST_Y = 360          # 腕线（手掌底）
SLEEVE_TOP = 840       # 袖口上沿
SLEEVE_BOT = H

# 横向中心
CX = W // 2
PALM_HALF = 72         # 掌宽半幅

# 配色
SKIN = (246, 222, 208, 255)
SKIN_SHADOW = (212, 174, 164, 255)
SKIN_DEEP = (188, 148, 140, 255)
GLOVE_BLACK = (40, 40, 52, 255)
GLOVE_WHITE = (240, 240, 246, 255)
SHIRT = (250, 250, 252, 255)
SHIRT_SHADOW = (206, 210, 224, 255)
CAPELET = (32, 36, 74, 255)
CAPELET_LIGHT = (50, 56, 108, 255)
GOLD = (198, 158, 78, 255)
GOLD_DARK = (150, 116, 52, 255)
LINE = (28, 28, 40, 255)


# --------------------------------------------------------------------------- #
# 部件
# --------------------------------------------------------------------------- #

def draw_forearm(d: ImageDraw.ImageDraw) -> None:
    """前臂：从腕线连续延伸到袖口内部（不留缝）。"""
    top_w = 0.40
    top_e = 0.60
    bot_w = 0.335
    bot_e = 0.665
    # 主体（略微上窄下宽，符合透视）
    d.polygon([
        (W * top_w, WRIST_Y - 10),
        (W * top_e, WRIST_Y - 10),
        (W * bot_e, SLEEVE_TOP + 60),
        (W * bot_w, SLEEVE_TOP + 60),
    ], fill=SKIN)
    # 右侧阴影带
    d.polygon([
        (W * 0.555, WRIST_Y - 10),
        (W * top_e, WRIST_Y - 10),
        (W * bot_e, SLEEVE_TOP + 60),
        (W * 0.615, SLEEVE_TOP + 60),
    ], fill=SKIN_SHADOW)
    # 腕部收紧的暗部
    d.ellipse((W * 0.40, WRIST_Y - 34, W * 0.60, WRIST_Y + 26), fill=SKIN_SHADOW)
    d.ellipse((W * 0.415, WRIST_Y - 30, W * 0.585, WRIST_Y + 18), fill=SKIN)


def draw_sleeve(d: ImageDraw.ImageDraw) -> None:
    """袖部：靛蓝斗篷覆盖 + 白衬衫袖口 + 金色袖扣。"""
    d.polygon([
        (W * 0.20, SLEEVE_BOT),
        (W * 0.315, SLEEVE_TOP + 30),
        (W * 0.685, SLEEVE_TOP + 30),
        (W * 0.80, SLEEVE_BOT),
    ], fill=CAPELET)
    # 高光褶
    d.polygon([
        (W * 0.27, SLEEVE_BOT),
        (W * 0.355, SLEEVE_TOP + 70),
        (W * 0.44, SLEEVE_TOP + 70),
        (W * 0.40, SLEEVE_BOT),
    ], fill=CAPELET_LIGHT)
    d.polygon([
        (W * 0.60, SLEEVE_BOT),
        (W * 0.575, SLEEVE_TOP + 90),
        (W * 0.635, SLEEVE_TOP + 90),
        (W * 0.70, SLEEVE_BOT),
    ], fill=CAPELET_LIGHT)
    # 白衬衫袖口（盖在斗篷上沿）
    d.rounded_rectangle((W * 0.315, SLEEVE_TOP - 54, W * 0.685, SLEEVE_TOP + 46),
                        radius=20, fill=SHIRT, outline=LINE, width=3)
    d.rectangle((W * 0.315, SLEEVE_TOP + 22, W * 0.685, SLEEVE_TOP + 46), fill=SHIRT_SHADOW)
    # 金色袖扣
    d.ellipse((CX - 16, SLEEVE_TOP - 40, CX + 16, SLEEVE_TOP - 4),
              fill=GOLD, outline=LINE, width=2)


def draw_wrist_chain(d: ImageDraw.ImageDraw) -> None:
    """怀表链：绕腕的暖金链环。"""
    cy = WRIST_Y - 4
    for i in range(9):
        t = -1.0 + 2.0 * i / 8
        cx = CX + t * (W * 0.108)
        yy = cy + math.cos(t * math.pi / 2) * 5
        d.ellipse((cx - 8, yy - 8, cx + 8, yy + 8), outline=GOLD, width=3)
    # 垂下一小段链子
    for i in range(3):
        d.ellipse((CX + 52, cy + 14 + i * 17, CX + 66, cy + 28 + i * 17),
                  outline=GOLD_DARK, width=2)


def draw_glove(d: ImageDraw.ImageDraw) -> None:
    """无指手套：左半黑、右半白（异色设计）。"""
    top = PALM_TOP + 96
    bot = WRIST_Y + 6
    mid = CX
    d.rounded_rectangle((CX - PALM_HALF - 4, top, mid + 3, bot),
                        radius=20, fill=GLOVE_BLACK, outline=LINE, width=3)
    d.rounded_rectangle((mid - 3, top, CX + PALM_HALF + 4, bot),
                        radius=20, fill=GLOVE_WHITE, outline=LINE, width=3)


def draw_palm(d: ImageDraw.ImageDraw, top: int = PALM_TOP) -> None:
    """掌部（带描边）。"""
    d.rounded_rectangle((CX - PALM_HALF, top, CX + PALM_HALF, WRIST_Y + 8),
                        radius=34, fill=SKIN, outline=LINE, width=3)


def finger(d: ImageDraw.ImageDraw, cx: float, tip_y: float, base_y: float,
           width: int, lean: float = 0.0) -> None:
    """单根手指：tip_y 为指尖，base_y 为根部（会插进掌部）。"""
    half = width / 2
    # 描边层
    d.line((cx, base_y, cx + lean, tip_y), fill=LINE, width=width + 6)
    # 填充层
    d.line((cx, base_y, cx + lean, tip_y), fill=SKIN, width=width)
    # 指尖圆头
    d.ellipse((cx + lean - half, tip_y - half, cx + lean + half, tip_y + half),
              fill=SKIN, outline=LINE, width=3)


def knuckle_lines(d: ImageDraw.ImageDraw, top: int, count: int = 3) -> None:
    for i in range(count):
        y = top + 26 + i * 24
        d.line((CX - PALM_HALF + 14, y, CX + PALM_HALF - 14, y),
               fill=SKIN_SHADOW, width=3)


# --------------------------------------------------------------------------- #
# 四种姿势
# --------------------------------------------------------------------------- #

def pose_point(d: ImageDraw.ImageDraw) -> None:
    """食指竖起，其余握拳。"""
    draw_palm(d)
    knuckle_lines(d, PALM_TOP)
    # 食指：从掌部左上伸出，竖直向上
    finger(d, CX - 30, HAND_TOP, PALM_TOP + 40, 42)
    # 拇指：贴右侧
    d.line((CX + 58, PALM_TOP + 80, CX + 76, PALM_TOP + 8), fill=LINE, width=40)
    d.line((CX + 58, PALM_TOP + 80, CX + 76, PALM_TOP + 8), fill=SKIN, width=34)


def pose_rock(d: ImageDraw.ImageDraw) -> None:
    """握拳：无伸出指。"""
    draw_palm(d, PALM_TOP + 30)
    for i in range(4):
        y = PALM_TOP + 66 + i * 26
        d.line((CX - PALM_HALF + 12, y, CX + PALM_HALF - 12, y),
               fill=SKIN_SHADOW, width=4)
    # 拇指横压
    d.rounded_rectangle((CX - 58, PALM_TOP + 118, CX + 58, PALM_TOP + 156),
                        radius=18, fill=SKIN, outline=LINE, width=3)


def pose_paper(d: ImageDraw.ImageDraw) -> None:
    """五指张开向上。"""
    draw_palm(d)
    tips = [
        (CX - 66, HAND_TOP + 96, 34, -18),
        (CX - 34, HAND_TOP + 34, 36, -6),
        (CX + 2, HAND_TOP, 38, 0),
        (CX + 38, HAND_TOP + 26, 36, 8),
        (CX + 70, HAND_TOP + 90, 34, 18),
    ]
    for cx, tip, w, lean in tips:
        finger(d, cx, tip, PALM_TOP + 46, w, lean)


def pose_scissors(d: ImageDraw.ImageDraw) -> None:
    """食指 + 中指 V 字。"""
    draw_palm(d)
    knuckle_lines(d, PALM_TOP + 40, 2)
    finger(d, CX - 26, HAND_TOP + 10, PALM_TOP + 50, 40, -30)
    finger(d, CX + 26, HAND_TOP + 10, PALM_TOP + 50, 40, 30)


POSES = {
    "point": pose_point,
    "rock": pose_rock,
    "paper": pose_paper,
    "scissors": pose_scissors,
}


# --------------------------------------------------------------------------- #
# 组装
# --------------------------------------------------------------------------- #

def build(pose: str) -> Image.Image:
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)

    # 顺序：前臂 → 袖（盖住前臂底端）→ 腕链 → 掌 → 手套 → 手指
    draw_forearm(d)
    draw_sleeve(d)
    draw_wrist_chain(d)

    # 姿势各自画掌与手指
    POSES[pose](d)

    # 手套压在掌部下半（不遮手指）
    draw_glove(d)

    # 极轻的外发光，贴合游戏内描边观感
    glow = img.filter(ImageFilter.GaussianBlur(1.6))
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    out.alpha_composite(glow)
    out.alpha_composite(img)
    return out


def main() -> int:
    preview_only = "--preview" in sys.argv
    made = {}
    for pose in POSES:
        im = build(pose)
        made[pose] = im
        if not preview_only:
            HANDS_DIR.mkdir(parents=True, exist_ok=True)
            dst = HANDS_DIR / f"multiplayer_hand_char_name_{pose}.png"
            im.save(dst)
            print(f"-> {dst}")

    cell_w, cell_h = 212, 600
    sheet = Image.new("RGBA", (cell_w * 4, cell_h), (28, 30, 36, 255))
    dd = ImageDraw.Draw(sheet)
    for i, pose in enumerate(POSES):
        t = made[pose].resize((cell_w, cell_h), Image.LANCZOS)
        sheet.alpha_composite(t, (i * cell_w, 0))
        dd.text((i * cell_w + 8, 8), pose, fill=(150, 230, 255, 255))
    p = Path(r"D:\STS2Mods\_preview\hands_code_drawn.png")
    sheet.save(p)
    print(f"preview -> {p}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
