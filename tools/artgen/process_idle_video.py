# -*- coding: utf-8 -*-
"""豆包 idle 视频处理管线：抽帧 → 绿幕抠图 → 循环筛选 → 合成 sprite sheet。
输入：art/visuals/lumia_idle.mp4（你从豆包下载后放到这里）
输出：art/visuals/idle_frames/frame_###.png（抠好透明）、
      art/visuals/lumia_idle_sheet.png（最终 sprite sheet）、
      art/visuals/idle_frames.json（帧序信息，场景搭建用）
用法：
  python.exe process_idle_video.py                 # 全流程
  python.exe process_idle_video.py --frames-only   # 只抽帧抠图（用于质检）
依赖：ffmpeg 在 PATH；Pillow。
"""
import argparse
import glob
import json
import math
import os
import shutil
import subprocess
import sys

from PIL import Image

BASE = os.path.dirname(os.path.abspath(__file__))
VIS_DIR = os.path.join(BASE, "art", "visuals")
VIDEO = os.path.join(VIS_DIR, "lumia_idle.mp4")
FRAMES_DIR = os.path.join(VIS_DIR, "idle_frames")
KEYED_DIR = os.path.join(VIS_DIR, "idle_keyed")
SHEET_OUT = os.path.join(VIS_DIR, "lumia_idle_sheet.png")
META_OUT = os.path.join(VIS_DIR, "idle_frames.json")

TARGET_H = 1150       # 输出帧目标高度（对齐 silent 立绘体量）
MAX_FRAMES = 16       # sprite sheet 最多帧数
FPS_TARGET = 8        # 从视频抽帧的等效帧率（豆包 1080p 视频通常 24/30fps）
GREEN = (0, 200, 0)   # 纯绿参考
FFMPEG = r"D:\STS2Mods\_tools\ffmpeg.exe"


def run_ffmpeg_extract() -> None:
    """按 FPS_TARGET 抽帧到 FRAMES_DIR。"""
    if os.path.isdir(FRAMES_DIR):
        shutil.rmtree(FRAMES_DIR)
    os.makedirs(FRAMES_DIR)
    cmd = [
        FFMPEG, "-y", "-i", VIDEO, "-vf", f"fps={FPS_TARGET}",
        os.path.join(FRAMES_DIR, "raw_%03d.png"),
    ]
    subprocess.run(cmd, check=True, capture_output=True)
    n = len(glob.glob(os.path.join(FRAMES_DIR, "raw_*.png")))
    print(f"extracted {n} raw frames @ {FPS_TARGET}fps")


def defringe(img: Image.Image) -> Image.Image:
    """边缘去绿 + 1px alpha 腐蚀，消除抠图绿边。"""
    w, h = img.size
    px = img.load()
    # 先腐蚀 alpha：任何 4 邻域有半透明的像素 alpha 减半，纯边像素清零
    lows = []
    for y in range(h):
        for x in range(w):
            a = px[x, y][3]
            if a == 0:
                continue
            edge = False
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3] < 128:
                    edge = True
                    break
            if edge:
                lows.append((x, y))
    for x, y in lows:
        r, g, b, a = px[x, y]
        # 去绿：边缘像素的绿通道压向 r/b 均值
        if g > r and g > b:
            g = (r + b) // 2
        px[x, y] = (r, g, b, a // 3)
    return img


def chroma_key(src: str, dst: str) -> None:
    """绿幕抠图：以边缘像素估计绿底色，色距+亮度双阈值，去绿溢出。"""
    im = Image.open(src).convert("RGB")
    w, h = im.size
    px = im.load()
    # 用四角采样估计背景绿
    corners = [px[2, 2], px[w - 3, 2], px[2, h - 3], px[w - 3, h - 3]]
    bg = tuple(sum(c[i] for c in corners) // 4 for i in range(3))
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    opx = out.load()
    for y in range(h):
        for x in range(w):
            r, g, b = px[x, y]
            # 与背景绿的色距
            dr, dg, db = r - bg[0], g - bg[1], b - bg[2]
            dist = math.sqrt(dr * dr + dg * dg + db * db)
            if dist < 55:
                continue  # 全透明
            alpha = 255 if dist > 110 else int((dist - 55) / 55 * 255)
            # 去绿溢出（spill suppression）：绿通道压到 r/b 均值
            if g > r and g > b:
                spill = (g - max(r, b)) // 2
                g = g - spill
            opx[x, y] = (r, g, b, alpha)
    out = defringe(out)
    # 裁内容 bbox，缩放到 TARGET_H
    bbox = out.getbbox()
    if bbox:
        out = out.crop(bbox)
    scale = TARGET_H / out.height
    out = out.resize((max(1, round(out.width * scale)), TARGET_H), Image.LANCZOS)
    out.save(dst)


def build_sheet() -> None:
    """选循环区间（首尾最接近的连续段），拼横向 sheet。"""
    keyed = sorted(glob.glob(os.path.join(KEYED_DIR, "key_*.png")))
    if not keyed:
        print("no keyed frames")
        sys.exit(1)
    # 首尾帧相似度：找 i 使 frame[i] 与 frame[i+MAX_FRAMES-1] 差最小（若帧数富余）
    imgs = [Image.open(p).convert("RGBA") for p in keyed]
    n = len(imgs)
    if n > MAX_FRAMES:
        best_i, best_d = 0, float("inf")
        for i in range(n - MAX_FRAMES + 1):
            a, b = imgs[i], imgs[i + MAX_FRAMES - 1]
            # 缩到 64x64 快速比较
            sa = a.resize((64, 64)); sb = b.resize((64, 64))
            pa, pb = sa.load(), sb.load()
            d = sum(abs(pa[x, y][ch] - pb[x, y][ch])
                    for y in range(64) for x in range(64) for ch in (0, 1, 2, 3))
            if d < best_d:
                best_i, best_d = i, d
        seq = imgs[best_i:best_i + MAX_FRAMES]
        print(f"loop window: frames {best_i+1}..{best_i+MAX_FRAMES} (diff {best_d})")
    else:
        seq = imgs
    fw = max(im.width for im in seq)
    sheet = Image.new("RGBA", (fw * len(seq), TARGET_H), (0, 0, 0, 0))
    for i, im in enumerate(seq):
        # 居中放在等宽单元里
        x = i * fw + (fw - im.width) // 2
        sheet.alpha_composite(im, (x, 0))
    sheet.save(SHEET_OUT)
    meta = {
        "frame_count": len(seq),
        "frame_width": fw,
        "frame_height": TARGET_H,
        "fps": FPS_TARGET,
        "sheet": os.path.basename(SHEET_OUT),
    }
    with open(META_OUT, "w", encoding="utf-8") as f:
        json.dump(meta, f, indent=2)
    print(f"sheet: {SHEET_OUT} ({len(seq)} frames, cell {fw}x{TARGET_H})")


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--frames-only", action="store_true")
    args = ap.parse_args()
    if not os.path.isfile(VIDEO):
        print(f"missing video: {VIDEO}\n把豆包下载的 mp4 放到该路径后重跑。")
        sys.exit(1)
    run_ffmpeg_extract()
    if os.path.isdir(KEYED_DIR):
        shutil.rmtree(KEYED_DIR)
    os.makedirs(KEYED_DIR)
    raws = sorted(glob.glob(os.path.join(FRAMES_DIR, "raw_*.png")))
    for p in raws:
        dst = os.path.join(KEYED_DIR, "key_" + os.path.basename(p)[4:])
        chroma_key(p, dst)
    print(f"keyed {len(raws)} frames -> {KEYED_DIR}")
    if not args.frames_only:
        build_sheet()


if __name__ == "__main__":
    main()
