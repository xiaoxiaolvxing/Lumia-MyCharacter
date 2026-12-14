#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Rebuild cards.json from the Lumia prompt handbook and card model titles.

唯一提示词来源：手册 `01_露弥娅_75张卡牌生图提示词手册.md`（正文实际覆盖 #01–#90）。
本脚本只做「搬运 + 校验」，不改写任何一条提示词。

产出字段：
    number        手册编号 "01".."90"
    slug          C# 类名转 snake_case（与游戏资源路径一致，保持既有映射）
    class         C# 卡牌类名
    title         中文卡名（与 C# CardLoc 的 zhs 文案一一对应）
    tag           手册卡名标签，例如 "[半遮脸特写·防风防揍·含人物]"
    has_character 仅当 tag 明确含 "含人物" 时为 True
    prompt        手册单卡提示词原文（不含画质底座）

画质底座与人物锚点放在 character.json 的 quality_base / manual_anchor，
本脚本会校验它们与手册逐字一致，防止两边漂移。
"""

from __future__ import annotations

import json
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parent.parent
MANUAL = Path(
    r"C:\Users\独自旅行\Documents\Codex\2026-12-06\2-mod-c-2-mod-alchyr\outputs\01_露弥娅_75张卡牌生图提示词手册.md"
)
CARDS_DIR = PROJECT / "MyCharacterCode" / "Cards"
OUTPUT = HERE / "cards.json"
CHARACTER = HERE / "character.json"

# 手册里唯一的「含人物」标记。只有它允许拼人物锚点 / 带角色参考图。
CHARACTER_MARK = "含人物"

# 用户明确指定的例外：这些卡在手册里不是 [含人物]，但要求画面里出现露弥娅。
# 只改「是否出现主角」，不改手册对该卡要素的描述；必须写明理由，便于追溯。
# 目前为空：#05 曾加过人物，但用户 2026-12-08 判定人物版人体崩坏，已回退为手册原样的纯场景背影。
CHARACTER_OVERRIDES: dict[str, str] = {}

# 单卡提示词追加：手册原文一字不改，只在末尾追加一句动作/细节。
# 用于用户对某一张卡提出的具体修改，必须写明理由。
# 目前为空：#05 曾追加过「深色长风衣背影剪影」，用户 2026-12-08 从 3 张候选里
# 选了「手册原版」，该追加句已撤销，卡图回到纯手册提示词。
PROMPT_ADDENDUMS: dict[str, dict[str, str]] = {}


def card_slug(class_name: str) -> str:
    value = re.sub(r"(?<!^)(?=[A-Z])", "_", class_name).lower()
    return re.sub(r"[^a-z0-9_]", "", value)


def read_manual_text() -> str:
    if not MANUAL.exists():
        sys.exit(f"找不到提示词手册：{MANUAL}")
    return MANUAL.read_text(encoding="utf-8")


def read_global_block(text: str, heading: str) -> str:
    """抓取某个 ### 小节后紧跟的第一个 ```text 代码块。"""
    index = text.find(heading)
    if index < 0:
        sys.exit(f"手册里找不到小节：{heading}")
    match = re.search(r"```text\s*\n(.*?)\n```", text[index:], re.S)
    if not match:
        sys.exit(f"小节 {heading} 后面没有 ```text 代码块")
    return match.group(1).strip()


def read_handbook(text: str) -> list[dict]:
    """逐卡解析：卡号、卡名、标签、单卡提示词原文。"""
    pattern = re.compile(
        r"- \*\*#(\d{2}) 《([^》]+)》\*\*[^\r\n]*?`(\[[^`]+\])`\s*\r?\n\s*`([^`]+)`",
        re.MULTILINE,
    )
    items = [
        {
            "number": number,
            "title": title,
            "tag": tag.strip(),
            "prompt": prompt.strip(),
            "has_character": CHARACTER_MARK in tag,
        }
        for number, title, tag, prompt in pattern.findall(text)
    ]
    if len(items) != 90:
        sys.exit(f"手册应解析出 90 张卡，实际 {len(items)} 张——正则或手册结构变了，先修脚本再生成。")

    numbers = [item["number"] for item in items]
    expected = [f"{i:02d}" for i in range(1, 91)]
    if numbers != expected:
        missing = sorted(set(expected) - set(numbers))
        sys.exit(f"卡号不连续，缺失：{missing}")
    return items


def read_models() -> dict[str, str]:
    result: dict[str, str] = {}
    declaration = re.compile(r"\bclass\s+(\w+)\b")
    title_pattern = re.compile(r'"zhs"\s*=>\s*new\s+CardLoc\(\s*"([^"\r\n]+)"')

    for source in sorted(CARDS_DIR.glob("*.cs")):
        text = source.read_text(encoding="utf-8")
        matches = list(declaration.finditer(text))
        for index, match in enumerate(matches):
            next_start = matches[index + 1].start() if index + 1 < len(matches) else len(text)
            block = text[match.start():next_start]
            body_start = block.find("{")
            header = block[:body_start] if body_start >= 0 else block[:500]
            if not re.search(r":\s*MyCharacterCard\b", header):
                continue
            title_match = title_pattern.search(block)
            if not title_match:
                raise RuntimeError(f"No Chinese CardLoc title found for {match.group(1)} in {source.name}")
            title = title_match.group(1)
            if title in result:
                raise RuntimeError(f"Duplicate localized card title: {title}")
            result[title] = match.group(1)

    if len(result) != 90:
        raise RuntimeError(f"Expected 90 card model titles, found {len(result)}")
    return result


def check_character_json(base: str, anchor: str, negative: str) -> None:
    """校验 character.json 里的画质底座 / 人物锚点与手册逐字一致。"""
    character = json.loads(CHARACTER.read_text(encoding="utf-8"))
    problems = []
    if character.get("quality_base", "").strip() != base:
        problems.append("quality_base 与手册「通用画质底座」不一致")
    if character.get("manual_anchor", "").strip() != anchor:
        problems.append("manual_anchor 与手册「露弥娅人物外观锚点」不一致")
    if character.get("manual_negative", "").strip() != negative:
        problems.append("manual_negative 与手册「通用反向提示词」不一致")
    if problems:
        sys.exit(
            "character.json 与手册不同步，拒绝生成 cards.json：\n  - "
            + "\n  - ".join(problems)
        )


def main() -> None:
    text = read_manual_text()
    base = read_global_block(text, "### 1. 通用画质底座")
    anchor = read_global_block(text, "### 2. 露弥娅人物外观锚点")
    negative = read_global_block(text, "### 3. 通用反向提示词")
    check_character_json(base, anchor, negative)

    handbook = read_handbook(text)
    classes = read_models()

    missing = [item["title"] for item in handbook if item["title"] not in classes]
    if missing:
        sys.exit("手册卡名在 C# 卡牌里找不到：" + "、".join(missing))

    previous: dict[str, str] = {}
    if OUTPUT.exists():
        old = json.loads(OUTPUT.read_text(encoding="utf-8"))
        previous = {c["slug"]: c.get("title", "") for c in old.get("cards", [])}

    cards = []
    for item in handbook:
        class_name = classes[item["title"]]
        override = CHARACTER_OVERRIDES.get(item["number"], "")
        addendum = PROMPT_ADDENDUMS.get(item["number"], {})
        cards.append({
            "number": item["number"],
            "slug": card_slug(class_name),
            "class": class_name,
            "title": item["title"],
            "tag": item["tag"],
            "has_character": item["has_character"] or bool(override),
            "character_override": bool(override),
            "character_override_reason": override,
            "prompt": item["prompt"],
            "prompt_addendum": addendum.get("text", ""),
            "prompt_addendum_reason": addendum.get("reason", ""),
        })

    slugs = [card["slug"] for card in cards]
    if len(slugs) != len(set(slugs)):
        dup = sorted({s for s in slugs if slugs.count(s) > 1})
        sys.exit("slug 不唯一：" + ", ".join(dup))

    payload = {
        "_comment": (
            "90 张卡牌。slug 来自实际 C# 卡牌类名，与游戏资源路径一致；"
            "prompt/tag 逐条取自生图提示词手册原文；"
            "has_character 仅在 tag 含「含人物」时为 true。"
        ),
        "_quality_base": base,
        "_manual_anchor": anchor,
        "_manual_negative": negative,
        "cards": cards,
    }
    OUTPUT.write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    new_slugs = set(slugs)
    if previous:
        removed = sorted(set(previous) - new_slugs)
        added = sorted(new_slugs - set(previous))
        if removed or added:
            print("⚠ slug 映射发生变化：")
            if removed:
                print("  旧清单有、新清单无：" + ", ".join(removed))
            if added:
                print("  新清单有、旧清单无：" + ", ".join(added))
        else:
            print("slug 映射与旧 cards.json 完全一致。")

    chars = [c["number"] for c in cards if c["has_character"]]
    overrides = [c for c in cards if c.get("character_override")]
    addendums = [c for c in cards if c.get("prompt_addendum")]
    print(f"Wrote {len(cards)} cards to {OUTPUT}")
    print(f"其中 [含人物] {len(chars)} 张：" + ", ".join("#" + n for n in chars))
    if overrides:
        print(f"另有 {len(overrides)} 张按用户指定加了人物（手册未标含人物）：")
        for c in overrides:
            print(f"  #{c['number']} {c['title']}：{c['character_override_reason']}")
    if addendums:
        print(f"另有 {len(addendums)} 张追加了提示词（手册原文未改）：")
        for c in addendums:
            print(f"  #{c['number']} {c['title']}：+ \"{c['prompt_addendum']}\"（{c['prompt_addendum_reason']}）")
    print(f"非人物 {len(cards) - len(chars)} 张。")


if __name__ == "__main__":
    main()
