#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""把挑中的候选图安装为正式卡图。

做三件事，保证「图、提示词、大图小图」三者一致：
  1. 候选图复制到 art/raw/<slug>.png
  2. 按当前规则重新生成 art/raw/<slug>.txt（与真正发往 API 的字符串一致）
  3. 用同一套 fit_cover 切出 1000x760 大图与 250x190 小图

用法：
    python install_pick.py --slug cane_strike --src D:/.../01_C.png
    python install_pick.py --slug a,b,c --src-dir D:/.../candidates   # 按 <slug>.png 取名
"""
from __future__ import annotations

import argparse
import json
import shutil
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import artgen  # noqa: E402


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--slug", required=True, help="逗号分隔的 slug")
    ap.add_argument("--src", help="单张候选图路径（只装一张时用）")
    ap.add_argument("--src-dir", help="候选目录，按 <slug>.png 取名（装多张时用）")
    args = ap.parse_args()

    data = json.loads((HERE / "cards.json").read_text(encoding="utf-8"))
    character = json.loads((HERE / "character.json").read_text(encoding="utf-8"))
    by_slug = {c["slug"]: c for c in data["cards"]}

    slugs = [s.strip() for s in args.slug.split(",") if s.strip()]
    for slug in slugs:
        if slug not in by_slug:
            sys.exit(f"未知 slug：{slug}")
        if args.src:
            src = Path(args.src)
        elif args.src_dir:
            src = Path(args.src_dir) / f"{slug}.png"
        else:
            sys.exit("需要 --src 或 --src-dir")
        if not src.exists():
            sys.exit(f"候选图不存在：{src}")

        card = by_slug[slug]
        blob = src.read_bytes()
        artgen.RAW.mkdir(parents=True, exist_ok=True)
        (artgen.RAW / f"{slug}.png").write_bytes(blob)
        prompt = artgen.compose_card_prompt(card, character)
        (artgen.RAW / f"{slug}.txt").write_text(prompt, encoding="utf-8")
        artgen.write_pack(slug, blob)
        print(f"已安装 {slug}  <-  {src.name}")
        print(f"  提示词 {len(prompt)} 字符，大图/小图已重新切出")


if __name__ == "__main__":
    main()
