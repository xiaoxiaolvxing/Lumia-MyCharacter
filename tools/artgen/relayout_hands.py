#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""把已生成的 4 张手势图重新排版到原版锚点，不重新调 API。

为什么要单独一步：
    第一版 fit_canvas 用的是「主体拉满画布」，导致底边顶到 1199、左右贴边 0/423。
    原版实测（28 张全部一致）是：
        画布 424×1200，主体底边统一落在 y=1108（底部留 92px），左右不贴边。
    游戏用固定 pivot 旋转这些图：
        _pointingPivot = (163, 10)
        _fightingPivot = (197, 600)
    pivot 是**写死的像素坐标**，所以四张图的手臂必须落在同一位置，否则旋转时错位。

做法：
    1. 对每张图取 alpha bbox
    2. 求一个**四张共用的缩放系数**（保证手臂粗细一致）
    3. 统一按底边对齐到 y=1108、水平居中
    4. 输出到 _preview/hands_aligned/ 供过目

用法：
    python relayout_hands.py
"""

from __future__ import annotations

import sys
from pathlib import Path

from PIL import Image

HERE = Path(__file__).resolve().parent
SRC = HERE / "art" / "preview" / "hands"
DST = HERE / "art" / "preview" / "hands_aligned"

W, H = 424, 1200
BOTTOM_ANCHOR_Y = 1108
TOP_LIMIT = 20
MAX_WIDTH_FRAC = 0.86     # 主体最宽不超过画布 86%（原版约 58%，留余量）

POSES = ["point", "rock", "paper", "scissors"]


def main() -> int:
    DST.mkdir(parents=True, exist_ok=True)

    # 1) 收集 bbox
    info = {}
    for pose in POSES:
        p = SRC / f"{pose}_v1.png"
        if not p.exists():
            print(f"缺少 {p}")
            return 1
        im = Image.open(p).convert("RGBA")
        bbox = im.getchannel("A").getbbox()
        if bbox is None:
            print(f"{pose} 全透明")
            return 1
        info[pose] = (im, bbox, bbox[2] - bbox[0], bbox[3] - bbox[1])
        print(f"{pose:9s} bbox={bbox}  body={info[pose][2]}x{info[pose][3]}")

    # 2) 共用缩放：取所有约束里最紧的那个
    target_h = BOTTOM_ANCHOR_Y - TOP_LIMIT
    max_w = W * MAX_WIDTH_FRAC
    scales = [min(target_h / h, max_w / w) for _, _, w, h in info.values()]
    scale = min(scales)
    print(f"\n共用缩放系数 = {scale:.4f}  "
          f"(各自上限 {[round(s, 4) for s in scales]})")

    # 3) 排版
    for pose in POSES:
        im, bbox, bw, bh = info[pose]
        body = im.crop(bbox)
        nw, nh = max(1, round(bw * scale)), max(1, round(bh * scale))
        body = body.resize((nw, nh), Image.LANCZOS)

        canvas = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        x = (W - nw) // 2
        y = BOTTOM_ANCHOR_Y - nh
        canvas.alpha_composite(body, (x, y))
        canvas.save(DST / f"{pose}.png")
        print(f"{pose:9s} -> placed {nw}x{nh} at ({x},{y}), bottom={y + nh}")

    # 4) 对比图：我们的 vs 原版 silent
    cell_w, cell_h = 212, 600
    sheet = Image.new("RGBA", (cell_w * 4, cell_h * 2), (26, 28, 34, 255))
    for i, pose in enumerate(POSES):
        ours = Image.open(DST / f"{pose}.png").resize((cell_w, cell_h), Image.LANCZOS)
        sheet.alpha_composite(ours, (i * cell_w, 0))
        ref_p = Path(rf"D:\STS2Mods\_gameextract\hands\multiplayer_hand_silent_{pose}.png")
        if ref_p.exists():
            ref = Image.open(ref_p).convert("RGBA").resize((cell_w, cell_h), Image.LANCZOS)
            sheet.alpha_composite(ref, (i * cell_w, cell_h))
    out = Path(r"D:\STS2Mods\_preview\hands_aligned_vs_original.png")
    sheet.save(out)
    print(f"\n对比图（上=我们，下=原版 silent）-> {out}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
