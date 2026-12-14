#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""卡图提示词验收：对照手册逐条核对 cards.json 与 art/raw/*.txt。

检查项（对应 ARTGEN_四次新会话操作指南.md 的提示词规则）：
  1. cards.json 的 90 条 prompt / tag 与手册同编号原文逐字一致；
  2. 只有 tag 含「含人物」的卡 has_character 为 true；
  3. 每张卡的 art/raw/<slug>.txt = 画质底座 + 单卡原文 (+ 人物锚点，仅含人物卡)；
  4. 非人物卡的 txt 里不得出现人物锚点、角色 style / composition / ref_instruction。

用法：
    python verify_prompts.py                 # 全部 90 张
    python verify_prompts.py --only a,b,c    # 只查这些 slug
    python verify_prompts.py --require-all   # 要求 90 张 txt 与 PNG 全都在
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
RAW = HERE / "art" / "raw"
MANUAL = Path(
    r"C:\Users\独自旅行\Documents\Codex\2026-12-06\2-mod-c-2-mod-alchyr\outputs\01_露弥娅_75张卡牌生图提示词手册.md"
)

# 明确禁止进入非人物卡的全局字段（取前 40 字符做指纹，避免误判）
FORBIDDEN_FIELDS = ("style", "composition", "ref_instruction", "anchor")


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--only", help="逗号分隔的 slug 白名单")
    ap.add_argument("--require-all", action="store_true", help="要求 90 张 txt + png 齐备")
    args = ap.parse_args()

    text = MANUAL.read_text(encoding="utf-8")
    pattern = re.compile(
        r"- \*\*#(\d{2}) 《([^》]+)》\*\*[^\r\n]*?`(\[[^`]+\])`\s*\r?\n\s*`([^`]+)`",
        re.MULTILINE,
    )
    manual = {
        m.group(1): {"title": m.group(2), "tag": m.group(3).strip(), "prompt": m.group(4).strip()}
        for m in pattern.finditer(text)
    }
    assert len(manual) == 90, f"手册解析出 {len(manual)} 条，应为 90"

    data = json.loads((HERE / "cards.json").read_text(encoding="utf-8"))
    character = json.loads((HERE / "character.json").read_text(encoding="utf-8"))
    base = character["quality_base"].strip()
    anchor = character["manual_anchor"].strip()

    cards = data["cards"]
    if args.only:
        want = {s.strip() for s in args.only.split(",") if s.strip()}
        cards = [c for c in cards if c["slug"] in want]

    errors: list[str] = []
    missing_txt: list[str] = []
    missing_png: list[str] = []
    ok = 0

    # 全局：手册与 cards.json 逐条对齐
    for card in data["cards"]:
        ref = manual[card["number"]]
        if card["prompt"] != ref["prompt"]:
            errors.append(f"#{card['number']} {card['slug']}: prompt 与手册不一致")
        if card["tag"] != ref["tag"]:
            errors.append(f"#{card['number']} {card['slug']}: tag 与手册不一致")
        if card["title"] != ref["title"]:
            errors.append(f"#{card['number']} {card['slug']}: 卡名与手册不一致")
        # 手册标 [含人物]，或该卡被用户显式指定加入主角（cards.json 的 character_override）
        expected_char = ("含人物" in ref["tag"]) or bool(card.get("character_override"))
        if card["has_character"] != expected_char:
            errors.append(f"#{card['number']} {card['slug']}: has_character 判定错误")
        if card.get("character_override") and not card.get("character_override_reason"):
            errors.append(f"#{card['number']} {card['slug']}: character_override 缺少理由")
        if card.get("prompt_addendum") and not card.get("prompt_addendum_reason"):
            errors.append(f"#{card['number']} {card['slug']}: prompt_addendum 缺少理由")

    for card in cards:
        slug = card["slug"]
        num = card["number"]
        expected = "\n".join(
            [base, card["prompt"]]
            + ([card["prompt_addendum"].strip()] if card.get("prompt_addendum") else [])
            + ([anchor] if card["has_character"] else [])
        )
        txt_path = RAW / f"{slug}.txt"
        png_path = RAW / f"{slug}.png"

        if not png_path.exists():
            missing_png.append(slug)
        if not txt_path.exists():
            missing_txt.append(slug)
            continue

        actual = txt_path.read_text(encoding="utf-8")
        if actual != expected:
            errors.append(f"#{num} {slug}: txt 与规则拼装结果不一致")
            continue

        if not card["has_character"]:
            for field in FORBIDDEN_FIELDS:
                value = (character.get(field) or "").strip()
                if value and value[:40] in actual:
                    errors.append(f"#{num} {slug}: 非人物卡混进了 character.json 的 {field}")
            if anchor[:40] in actual:
                errors.append(f"#{num} {slug}: 非人物卡混进了人物锚点")
        else:
            if anchor not in actual:
                errors.append(f"#{num} {slug}: 含人物卡缺少人物锚点")
        ok += 1

    print(f"核对 {len(cards)} 张（手册 {len(manual)} 条，cards.json {len(data['cards'])} 条）")
    print(f"提示词合规：{ok} 张")
    if missing_png:
        print(f"缺 raw PNG：{len(missing_png)} -> " + ", ".join(missing_png))
    if missing_txt:
        print(f"缺提示词 txt：{len(missing_txt)} -> " + ", ".join(missing_txt))
    if errors:
        print(f"❌ 错误 {len(errors)} 条：")
        for e in errors:
            print("  - " + e)
    else:
        print("✅ 无规则错误")

    if args.require_all and (missing_png or missing_txt):
        sys.exit(1)
    if errors:
        sys.exit(1)


if __name__ == "__main__":
    main()
