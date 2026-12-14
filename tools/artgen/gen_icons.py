#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
图标批量生图：读取 prompts/<批次>.json，调 API，缩放，切图，写入 images/。

与 artgen.py 的关系：
  - 复用 artgen 的 load_config / generate / fit_cover / _throttle
  - 只新增「按批次决定输出目录与尺寸」这一层，不改 artgen 本身

用法（在 tools/artgen 目录下）：
    python gen_icons.py B --dry-run     # 只检查，不调 API
    python gen_icons.py B               # 正式生成批次 B
    python gen_icons.py B --force       # 重画已有
    python gen_icons.py B --only slug1,slug2

批次与输出：
    A  2 个    images/charui/                    128x128
    B  14 个   images/relics/ + big/             94x94    + _outline.png
    C  27 个   images/powers/ + big/             64x64
    D  4 个    images/potions/ + outline/        256x256  + 轮廓
    E  6 个    images/card_portraits/ + big/     250x190 / 1000x760
    F  5 个    images/events/                    512x512

注意：本脚本只写图片，不改任何 C# 代码。
      批次 A 还需要手动改 ClueResource.cs / SpiritResource.cs 各一行。
"""

from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from PIL import Image

# 复用 artgen 的既有实现，避免重复维护 API 调用逻辑
import artgen as ag

HERE = Path(__file__).resolve().parent
PROMPTS = HERE / "prompts"
RAW = HERE / "art" / "raw_icons"
MOD_ROOT = HERE.parent.parent / "MyCharacter"
IMG = MOD_ROOT / "images"

# 批次定义：输出目录、尺寸、是否需要轮廓图、大图目录
BATCHES = {
    "A": {
        "name": "资源图标（线索/灵能）",
        "dir": IMG / "charui",
        "size": (128, 128),
        "outline": False,
        "big_dir": None,
        "big_size": None,
        "expected": 2,
    },
    "B": {
        "name": "遗物图标",
        "dir": IMG / "relics",
        "size": (94, 94),
        "outline": True,
        "big_dir": IMG / "relics" / "big",
        "big_size": (94, 94),
        "expected": 14,
    },
    "C": {
        "name": "能力/状态图标",
        "dir": IMG / "powers",
        "size": (64, 64),
        "outline": False,
        "big_dir": IMG / "powers" / "big",
        "big_size": (64, 64),
        "expected": 27,
    },
    "D": {
        "name": "药水图标",
        "dir": IMG / "potions",
        "size": (256, 256),
        "outline": True,
        "outline_dir": IMG / "potions" / "outline",
        "big_dir": None,
        "big_size": None,
        "expected": 4,
    },
    "E": {
        "name": "Token 卡图",
        "dir": IMG / "card_portraits",
        "size": (250, 190),
        "outline": False,
        "big_dir": IMG / "card_portraits" / "big",
        "big_size": (1000, 760),
        "expected": 6,
    },
    "F": {
        "name": "事件配图",
        "dir": IMG / "events",
        "size": (512, 512),
        "outline": False,
        "big_dir": None,
        "big_size": None,
        "expected": 5,
    },
}


def log(msg: str) -> None:
    print(msg, flush=True)


def load_prompts(batch: str) -> dict:
    path = PROMPTS / f"{batch}.json"
    if not path.exists():
        sys.exit(
            f"找不到 {path}\n"
            f"提示词会话必须先把它写到 prompts/{batch}.json，否则生图会话读不到。\n"
            f"见 ICON_素材清单.md 第 7.1 节。"
        )
    # 用 utf-8-sig：Windows 上 PowerShell 的 Set-Content -Encoding UTF8
    # 会写入 BOM，普通 utf-8 解析会直接报错。
    try:
        text = path.read_text(encoding="utf-8-sig")
    except UnicodeDecodeError as e:
        sys.exit(f"{path} 不是 UTF-8 文本：{e}")

    try:
        data = json.loads(text)
    except json.JSONDecodeError as e:
        sys.exit(f"{path} 不是合法 JSON：{e}")

    items = data.get("items")
    if not items:
        sys.exit(f"{path} 里没有 items 数组。")
    return data


def save_white_outline(src: Image.Image, dst: Path) -> None:
    """从图标生成白色剪影轮廓（保留 alpha，颜色全白）。"""
    alpha = src.split()[3]
    white = Image.new("RGBA", src.size, (255, 255, 255, 0))
    white.putalpha(alpha)
    dst.parent.mkdir(parents=True, exist_ok=True)
    white.save(dst)


def preview_dir(batch: str) -> Path:
    return HERE / "art" / "preview" / batch


def make_contact_sheet(batch: str, spec: dict, slugs: list[str], candidates: int) -> Path:
    """
    把预览图拼成一张联系表，方便一次性过目。
    每行一个 slug，每列一张候选，图下方标注 slug 与候选编号。
    """
    from PIL import ImageDraw

    cell = 160
    pad = 10
    label_h = 22
    cols = candidates
    rows = len(slugs)
    w = cols * (cell + pad) + pad
    h = rows * (cell + label_h + pad) + pad + 30

    sheet = Image.new("RGB", (w, h), (30, 32, 38))
    draw = ImageDraw.Draw(sheet)
    # 只用 ASCII 标题：PIL 默认字体不含中文，会渲染成方块。
    # 批次名可能是中文，这里只显示批次字母与数量。
    draw.text((pad, 8), f"Batch {batch}  ({rows} slugs x {cols} candidates)", fill=(230, 230, 230))

    for r, slug in enumerate(slugs):
        y = 30 + pad + r * (cell + label_h + pad)
        for c in range(1, candidates + 1):
            p = preview_dir(batch) / f"{slug}_{c}.png"
            x = pad + (c - 1) * (cell + pad)
            if not p.exists():
                continue
            im = Image.open(p).convert("RGBA")
            # 透明背景铺深色底，便于观察
            bg = Image.new("RGBA", im.size, (45, 48, 55, 255))
            bg.alpha_composite(im)
            im = bg.convert("RGB")
            im.thumbnail((cell, cell), Image.LANCZOS)
            ox = x + (cell - im.width) // 2
            oy = y + (cell - im.height) // 2
            sheet.paste(im, (ox, oy))
            draw.text((x + 2, y + cell + 4), f"{c}", fill=(200, 200, 120))
        draw.text((pad + cols * (cell + pad) - 90, y + cell + 4), slug[:26], fill=(160, 200, 230))

    out = preview_dir(batch) / "_contact_sheet.png"
    sheet.save(out)
    return out


def preview_batch(spec: dict, items: list[dict], cfg: dict, args) -> None:
    """生成到预览区，不碰游戏 images 目录。"""
    pdir = preview_dir(args.batch)
    pdir.mkdir(parents=True, exist_ok=True)

    n = max(1, args.candidates)
    ok, failed = [], []

    for i, it in enumerate(items, 1):
        slug = it["slug"]
        # 已有多张候选就跳过（除非 --force）
        existing = [pdir / f"{slug}_{c}.png" for c in range(1, n + 1)]
        if all(p.exists() for p in existing) and not args.force:
            log(f"[{i}/{len(items)}] 跳过 {slug}（{n} 张候选已存在，用 --force 重画）")
            ok.append(slug)
            continue

        for c in range(1, n + 1):
            dst = pdir / f"{slug}_{c}.png"
            if dst.exists() and not args.force:
                continue
            log(f"[{i}/{len(items)}] 生成 {slug} 候选 {c}/{n} …")
            try:
                blob = ag.generate(cfg, it["positive"], None)
            except Exception as e:
                log(f"    ✗ 失败：{e}")
                failed.append((slug, str(e)))
                break
            raw_path = RAW / f"{slug}_{c}.png"
            raw_path.write_bytes(blob)
            img = Image.open(raw_path).convert("RGBA")
            ag.fit_cover(img, spec["size"]).save(dst)
        else:
            ok.append(slug)

    log("")
    log("=" * 60)
    log(f"预览完成：成功 {len(ok)} / 失败 {len(failed)}")

    sheet = make_contact_sheet(args.batch, spec, ok, n)
    log(f"联系表：{sheet}")
    log("")
    log("下一步：打开预览区逐张过目 ——")
    log(f"  预览目录：{pdir}")
    log("")
    log("  满意全部 →  python gen_icons.py %s --accept all" % args.batch)
    log("  只采用部分 →  python gen_icons.py %s --accept slug1,slug2" % args.batch)
    log("  想重画某些 →  python gen_icons.py %s --preview --only slugX --force" % args.batch)
    if failed:
        log("")
        log("失败清单：")
        for slug, err in failed:
            log(f"  {slug}: {err}")
        sys.exit(1)


def adopt(spec: dict, items: list[dict], accept: str, batch: str) -> None:
    """把预览区已确认的图写进游戏 images 目录（含缩放、大图、轮廓）。"""
    slugs = [it["slug"] for it in items]
    if accept.strip().lower() not in ("all", "*"):
        wanted = [s.strip() for s in accept.split(",") if s.strip()]
        unknown = [s for s in wanted if s not in slugs]
        if unknown:
            sys.exit(f"--accept 里有本批次不存在的 slug：{unknown}")
        slugs = wanted

    pdir = preview_dir(batch)
    done, missing = [], []
    for slug in slugs:
        cands = sorted(pdir.glob(f"{slug}_*.png"))
        if not cands:
            missing.append(slug)
            continue
        src = cands[0]
        img = Image.open(src).convert("RGBA")

        spec["dir"].mkdir(parents=True, exist_ok=True)
        fitted = ag.fit_cover(img, spec["size"])
        fitted.save(spec["dir"] / f"{slug}.png")

        if spec.get("big_dir") and spec.get("big_size"):
            spec["big_dir"].mkdir(parents=True, exist_ok=True)
            ag.fit_cover(img, spec["big_size"]).save(spec["big_dir"] / f"{slug}.png")

        if spec.get("outline"):
            out_dir = spec.get("outline_dir") or spec["dir"]
            save_white_outline(fitted, out_dir / f"{slug}_outline.png")

        done.append(slug)
        log(f"  ✓ 采用 {slug}  ← {src.name}")

    log("")
    log(f"已采用 {len(done)} 个")
    if missing:
        log(f"⚠️ 预览区找不到这些 slug 的图：{missing}")
        log("   先跑 --preview 生成，再 --accept")
        sys.exit(1)

    log("")
    log("下一步：全部批次采用完后，统一发布一次")
    log("  dotnet publish .\\MyCharacter.csproj -c Release")


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("batch", choices=sorted(BATCHES), help="批次字母 A-F")
    ap.add_argument("--dry-run", action="store_true", help="只检查，不调 API")
    ap.add_argument("--force", action="store_true", help="重画已存在的图")
    ap.add_argument("--only", default="", help="逗号分隔的 slug，只处理这些")
    ap.add_argument(
        "--preview",
        action="store_true",
        help="只生成到预览区 art/preview/<批次>/，**不写入游戏 images 目录**，供人工挑选",
    )
    ap.add_argument(
        "--accept",
        default="",
        help="把预览区已确认的图采用到游戏目录。留空=全部采用；也可传逗号分隔的 slug",
    )
    ap.add_argument(
        "--candidates",
        type=int,
        default=1,
        help="每个 slug 生成几张候选（仅 --preview 有效，默认 1，建议 3）",
    )
    args = ap.parse_args()

    spec = BATCHES[args.batch]
    data = load_prompts(args.batch)
    items = data["items"]

    only = [s.strip() for s in args.only.split(",") if s.strip()]
    if only:
        items = [it for it in items if it.get("slug") in only]
        log(f"按 --only 过滤后剩 {len(items)} 条")

    log(f"批次 {args.batch}：{spec['name']}")
    log(f"条目数 {len(items)}（预期 {spec['expected']}）")
    if len(items) != spec["expected"] and not only:
        log(f"⚠️ 条目数与预期不符，请确认 prompts/{args.batch}.json 是否完整")

    # 检查字段完整性
    bad = []
    for it in items:
        slug = it.get("slug")
        if not slug or not it.get("positive"):
            bad.append(slug or "<无 slug>")
    if bad:
        sys.exit(f"以下条目缺 slug 或 positive：{bad}")

    # ---- 采用模式：把预览图搬进游戏目录 ----
    if args.accept:
        adopt(spec, items, args.accept, args.batch)
        return

    if args.dry_run:
        log("")
        log("将要生成：")
        for it in items:
            dst = spec["dir"] / f"{it['slug']}.png"
            mark = "已存在" if dst.exists() else "待生成"
            log(f"  {it['slug']:<46} {mark}")
        log("")
        log(f"输出目录：{spec['dir']}  尺寸 {spec['size']}")
        if spec.get("big_dir"):
            log(f"大图目录：{spec['big_dir']}  尺寸 {spec['big_size']}")
        if spec.get("outline"):
            log(f"同时生成轮廓图")
        log("")
        log("（--dry-run 未调用 API）")
        return

    cfg = ag.load_config()
    RAW.mkdir(parents=True, exist_ok=True)

    # ---- 预览模式：只写预览区，不动游戏目录 ----
    if args.preview:
        preview_batch(spec, items, cfg, args)
        return

    ok, skipped, failed = [], [], []
    for i, it in enumerate(items, 1):
        slug = it["slug"]
        dst = spec["dir"] / f"{slug}.png"

        if dst.exists() and not args.force:
            log(f"[{i}/{len(items)}] 跳过 {slug}（已存在，用 --force 重画）")
            skipped.append(slug)
            continue

        log(f"[{i}/{len(items)}] 生成 {slug} …")
        try:
            blob = ag.generate(cfg, it["positive"], None)
        except Exception as e:
            log(f"    ✗ 失败：{e}")
            failed.append((slug, str(e)))
            continue

        # 原始图留档，便于重切
        raw_path = RAW / f"{slug}.png"
        raw_path.write_bytes(blob)

        try:
            img = Image.open(raw_path).convert("RGBA")
            fitted = ag.fit_cover(img, spec["size"])

            spec["dir"].mkdir(parents=True, exist_ok=True)
            fitted.save(dst)

            if spec.get("big_dir") and spec.get("big_size"):
                spec["big_dir"].mkdir(parents=True, exist_ok=True)
                ag.fit_cover(img, spec["big_size"]).save(spec["big_dir"] / f"{slug}.png")

            if spec.get("outline"):
                out_dir = spec.get("outline_dir") or spec["dir"]
                save_white_outline(fitted, out_dir / f"{slug}_outline.png")

            ok.append(slug)
            log(f"    ✓ {dst.name}")
        except Exception as e:
            log(f"    ✗ 切图失败：{e}")
            failed.append((slug, f"pack: {e}"))

    log("")
    log("=" * 60)
    log(f"成功 {len(ok)} / 跳过 {len(skipped)} / 失败 {len(failed)}")
    if failed:
        log("失败清单：")
        for slug, err in failed:
            log(f"  {slug}: {err}")
        log("")
        log("重试失败项：")
        log(f"  python gen_icons.py {args.batch} --only {','.join(s for s, _ in failed)} --force")
        sys.exit(1)

    log("")
    log("下一步：")
    log("  1) 全部批次完成后统一发布：dotnet publish .\\MyCharacter.csproj -c Release")
    log("  2) 校验 PCK 头部是否为 GDPC")
    log("  3) 查 godot.log 确认无图片路径 fallback 警告")


if __name__ == "__main__":
    main()
