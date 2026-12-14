#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""导出一批卡图的最终正向提示词（Markdown 提示词包）。

提示词由 artgen.compose_card_prompt 生成，与真正发往 API 的字符串**完全一致**，
所以这个文件既能给新会话照着跑，也能直接粘到别处用。

用法：
    python export_prompt_pack.py --only slug1,slug2 --out ARTGEN_批次二_提示词包.md --title "批次二"
"""
from __future__ import annotations

import argparse
import datetime
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))

import artgen  # noqa: E402


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--title", required=True)
    args = ap.parse_args()

    data = json.loads((HERE / "cards.json").read_text(encoding="utf-8"))
    character = json.loads((HERE / "character.json").read_text(encoding="utf-8"))
    by_slug = {c["slug"]: c for c in data["cards"]}

    slugs = [s.strip() for s in args.only.split(",") if s.strip()]
    unknown = [s for s in slugs if s not in by_slug]
    if unknown:
        sys.exit("未知 slug：" + ", ".join(unknown))

    cards = [by_slug[s] for s in slugs]
    chars = [c for c in cards if c["has_character"]]
    nums = [c["number"] for c in cards]

    lines: list[str] = []
    lines.append(f"# {args.title} 生图提示词包（#{nums[0]}–#{nums[-1]}）")
    lines.append("")
    lines.append(f"- 导出时间：{datetime.datetime.now():%Y-%m-%d %H:%M:%S}")
    lines.append(f"- 卡片数：{len(cards)}（`[含人物]` {len(chars)} 张 / 非人物 {len(cards) - len(chars)} 张）")
    lines.append("- 提示词来源：`cards.json`，由 `artgen.compose_card_prompt` 生成，与真正发往 API 的字符串逐字一致")
    lines.append("")
    lines.append("## 规则")
    lines.append("")
    lines.append("| 类别 | 提示词构成 | 参考图 |")
    lines.append("|---|---|---|")
    lines.append("| `[含人物]` | 通用画质底座 + 单卡原文 + 人物锚点 | 带 `art/raw/character.png`，走 `/images/edits` |")
    lines.append("| 非人物 | 通用画质底座 + 单卡原文 | 不带 |")
    lines.append("")
    lines.append("## 执行命令")
    lines.append("")
    lines.append("```powershell")
    lines.append("$py = 'D:\\软件\\dsh-data\\dsh-runtimes\\dsh-primary-runtime\\dependencies\\python\\python.exe'")
    lines.append("Set-Location 'D:\\STS2Mods\\MyCharacter\\tools\\artgen'")
    lines.append(f"$batch = '{','.join(slugs)}'")
    lines.append("& $py .\\artgen.py cards --only $batch --expect " + str(len(cards)) + " --dry-run   # 先抽查")
    lines.append("& $py .\\artgen.py cards --only $batch --expect " + str(len(cards)) + " --force     # 再真跑")
    lines.append("& $py .\\verify_prompts.py --only $batch                                # 验收")
    lines.append("```")
    lines.append("")
    lines.append("## 逐卡提示词")
    lines.append("")

    for card in cards:
        prompt = artgen.compose_card_prompt(card, character)
        ref = "**带**（`art/raw/character.png` → `/images/edits`）" if card["has_character"] else "不带（纯文生图）"
        lines.append(f"### #{card['number']} {card['title']} · `{card['slug']}`")
        lines.append("")
        lines.append(f"- 标签：`{card['tag']}`")
        lines.append(f"- 参考图：{ref}")
        if card.get("prompt_addendum"):
            lines.append(f"- 追加句（手册原文未改）：`{card['prompt_addendum']}`")
            lines.append(f"  - 理由：{card['prompt_addendum_reason']}")
        lines.append("")
        lines.append("```text")
        lines.append(prompt)
        lines.append("```")
        lines.append("")

    out = HERE / args.out
    out.write_text("\n".join(lines), encoding="utf-8")
    print(f"{len(cards)} 张（含人物 {len(chars)}）-> {out}")


if __name__ == "__main__":
    main()
