#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
角色参考图变体生成器。

用途：在**角色设定完全不变**的前提下，出多张不同姿态/视角/表情的候选图，
由用户挑一张作为全库造型基准。

与 artgen.py 的区别：
  * artgen.py char 是「定稿一次成型」，用于最终确认后的正式出图。
  * 本脚本是「候选批量」，每张换一个 seed + 一段姿势修饰，方便横向对比。

用法：
    python variants.py                 # 出 6 张候选
    python variants.py -n 8            # 出 8 张
    python variants.py -n 4 --force    # 重画已有

产物：art/raw/variants/character_v1.png ... character_vN.png
"""

from __future__ import annotations

import argparse
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import artgen  # noqa: E402  复用 HTTP / 供应商适配 / 配置加载

HERE = Path(__file__).resolve().parent
VAR_DIR = HERE / "art" / "raw" / "variants"

# 每张候选只改这些「构图修饰」，角色本体描述一个字都不动。
# 目的是让候选之间有真实的差异（姿势/景别/表情），而不是 seed 抖动。
POSE_VARIANTS = [
    ("v1", "standing pose, facing viewer, cheerful energetic smile, one hand raising the magnifying glass, the other holding the open notebook, slight dynamic lean, full body visible head to toe"),
    ("v2", "three-quarter view, walking forward confidently, mischievous grin with one fang showing, winking, capelet fluttering in wind, full body visible head to toe"),
    ("v3", "playful detective pose, one finger raised as if deducing, head tilted, soft confident smile, magnifying glass held up near her eye, full body visible head to toe"),
    ("v4", "dynamic action pose, mid-step forward, capelet swept back, bright laughing expression, both spirit wisps orbiting closer, full body visible head to toe"),
    ("v5", "relaxed standing pose, weight on one leg, hands on hips with the magnifying glass tucked under her arm, cheeky smirk, full body visible head to toe"),
    ("v6", "elegant poised stance, turning to look over her shoulder at the viewer, calm knowing smile, notebook held against her chest, full body visible head to toe"),
    ("v7", "energetic leap, capelet and ponytail flying upward, wide excited smile, magnifying glass thrust forward, full body visible head to toe"),
    ("v8", "casual idle pose, adjusting her crooked peaked cap with one hand, warm friendly smile, looking directly at viewer, full body visible head to toe"),
]


def build_prompt(character: dict, pose: str) -> str:
    """角色定稿 prompt + 构图修饰 + 画风锚 + 反向。"""
    parts = [
        character["prompt"].strip(),
        pose + ".",
        "Style: " + character.get("style", ""),
    ]
    if character.get("negative"):
        parts.append("Negative: " + character["negative"])
    return "\n".join(p for p in parts if p)


def main() -> None:
    ap = argparse.ArgumentParser(description="生成角色参考图候选")
    ap.add_argument("-n", "--num", type=int, default=6, help="生成几张（默认 6）")
    ap.add_argument("--force", action="store_true", help="覆盖已有")
    ap.add_argument("--ids", help="只出指定编号，如 v1,v3")
    args = ap.parse_args()

    cfg = artgen.load_config()
    character = artgen.load_json(HERE / "character.json")
    if not character:
        sys.exit("找不到 character.json")

    size = character.get("size")
    problems = artgen.validate_openai_size(size) if size else []
    if problems:
        sys.exit(f"character.json 的 size={size} 不合规：" + "；".join(problems))

    poses = POSE_VARIANTS[: max(1, args.num)]
    if args.ids:
        want = {s.strip() for s in args.ids.split(",") if s.strip()}
        poses = [p for p in poses if p[0] in want]

    VAR_DIR.mkdir(parents=True, exist_ok=True)
    base_seed = int(cfg.get("seed") or 20261207)

    for i, (tag, pose) in enumerate(poses):
        target = VAR_DIR / f"character_{tag}.png"
        if target.exists() and not args.force:
            artgen.log(f"跳过（已存在）：{target.name}")
            continue

        prompt = build_prompt(character, pose)
        (VAR_DIR / f"character_{tag}.txt").write_text(prompt, encoding="utf-8")

        # 每张换 seed，配合不同的姿势修饰，得到真正有差异的候选。
        cfg_i = dict(cfg)
        cfg_i["seed"] = base_seed + i * 101

        artgen.log(f"[{i+1}/{len(poses)}] 生成 {tag}  seed={cfg_i['seed']}")
        try:
            blob = artgen.generate(cfg_i, prompt, None, size=size)
            target.write_bytes(blob)
            artgen.log(f"    OK -> {target}")
        except Exception as e:
            artgen.log(f"    FAIL {tag}: {e}")

    artgen.log("")
    artgen.log(f"候选图目录：{VAR_DIR}")
    artgen.log("挑一张后告诉我编号，我会把它复制成 art/raw/character.png 作为全库基准。")


if __name__ == "__main__":
    main()
