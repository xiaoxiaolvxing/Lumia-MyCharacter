#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
角色参考图精修器。

用途：用户选定某张候选后，以它为**参考图**走 /images/edits 做定点修正，
只改指定问题（如腿部站姿），其余特征由参考图锁定。

这样做的理由：纯文生图重画会让造型漂移；图生图才能保证「还是同一个角色」。

用法：
    python refine.py v3                          # 用默认修正项精修 v3
    python refine.py v3 -n 3                     # 出 3 个精修版本
    python refine.py v3 --fix "legs together"    # 自定义修正描述
    python refine.py v3 --fix "..." --tag legs   # 自定义输出标签

产物：art/raw/refined/character_v3_fix1.png ...
"""

from __future__ import annotations

import argparse
import base64
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import artgen  # noqa: E402

HERE = Path(__file__).resolve().parent
VAR_DIR = HERE / "art" / "raw" / "variants"
OUT_DIR = HERE / "art" / "raw" / "refined"

# 第二轮修正（以 fix1 为参考图）。
# fix1 把腿并得太死，且放大镜画成了「发光圆盘 + 短镜柄」，不像古董放大镜。
DEFAULT_FIXES = [
    (
        "fix1",
        "Fix the leg stance only: bring the legs closer together into a natural, "
        "relaxed standing pose with knees near each other, weight balanced, both feet "
        "firmly planted flat on the ground. Keep the hips level and the silhouette slim. "
        "Keep everything else identical to the reference image: same face, same expression, "
        "same hairstyle, same hat, same outfit, same arm poses, same colors, same background.",
    ),
    (
        "fix2",
        "Correct the pose so she stands with her legs together in a tidy confident stance, "
        "feet close and flat on the floor, no wide split stance, no floating. "
        "Preserve the reference image exactly for the face, hair, hat, capelet, necktie, "
        "skirt, gloves, socks, boots, pocket watch, magnifying glass and notebook.",
    ),
    (
        "fix3",
        "Refine the lower body only: natural straight standing legs, slight elegant "
        "contrapposto instead of a wide stance, both boots touching the ground, "
        "skirt hanging naturally. Do not change the upper body, face, expression or outfit "
        "from the reference image in any way.",
    ),
]

# 第二轮：腿缝 + 放大镜。以 fix1 为参考图跑。（历史轮次，保留以复现）
ROUND2_FIXES = [
    (
        "r2a",
        "Make exactly two corrections, leave everything else identical to the reference image.\n"
        "1) Legs: give the legs a small natural gap between the thighs and knees so they are not "
        "pressed together or crossed. A relaxed standing stance with a slight, comfortable space "
        "between the legs, both feet flat on the ground, natural weight distribution. "
        "Do not widen into a split stance and do not press the legs tightly shut.\n"
        "2) Magnifying glass: redraw it as a proper antique brass magnifying glass. "
        "The lens must be CLEAR transparent glass with only a faint white specular highlight, "
        "showing the background through it — NOT a glowing orb, NOT filled with mist, fog, "
        "spirit energy, runes or blue light. Give it a distinct circular brass rim with visible "
        "thickness, and a proper long straight brass handle with a decorative grip that her "
        "hand actually wraps around. The handle should point down and away from the lens.",
    ),
    (
        "r2b",
        "Two targeted corrections only, keep the character otherwise pixel-identical.\n"
        "Legs: relaxed natural stance, thighs and knees separated by a small comfortable gap, "
        "not touching and not spread wide, both boots resting on the ground.\n"
        "Magnifying glass: a clean realistic antique magnifying glass with a plain transparent "
        "glass lens (clear, no glow, no fog, no magic light inside), a solid brass circular frame, "
        "and a long straight brass handle held in her fist. Remove any glowing energy or mist "
        "from inside the lens.",
    ),
    (
        "r2c",
        "Adjust only these two things.\n"
        "1) The legs should have a natural narrow gap — a normal standing posture where the "
        "inner thighs do not touch. Keep the stance upright and relaxed.\n"
        "2) Replace the glowing circular object in her hand with a classic detective magnifying "
        "glass: transparent clear lens you can see through, thin elegant brass rim, long brass "
        "handle with a knurled grip. No magical glow, no smoke, no runes inside the glass.",
    ),
]

# 第三轮：在 v4 定稿上做 P1+P2 七项定点修正（含腿部再放开）。
# 参考图 = art/raw/final/character_final.png
ROUND3_FIXES = [
    (
        "r3a",
        "Apply exactly these seven local corrections and keep every other part of the reference "
        "image unchanged — same face, same eyes, same expression, same hat shape, same outfit, "
        "same background, same composition.\n"
        "1) Legs: relax the stance. Feet hip-width apart, a slender line of daylight clearly "
        "visible between the legs from mid-thigh down to the calves, knees soft and unlocked, "
        "gentle contrapposto with weight mostly on one leg, both boots still flat on the ground. "
        "Do not press the legs together and do not use a wide split stance.\n"
        "2) Left hand holding the notebook: redraw with correct anatomy — five distinct fingers "
        "with natural knuckle joints in a relaxed curl around the book edge. The fingers must "
        "not look skeletal, waxy, or fused.\n"
        "3) Hair: remove the blue strand that crosses her face. The pale-blue color remains only "
        "as inner-layer streaks under the white hair and at the tips of the side ponytail.\n"
        "4) Belt chains: remove the loose copper chain on the right side of her waist that "
        "dangles into mid-air. Only the two pocket watches hang from the belt, each on its own "
        "neat short brass chain.\n"
        "5) Hat talisman: attach the paper talisman flat against the cap with a visible small "
        "red cord and a tiny brass pin so it no longer floats.\n"
        "6) Right hand holding the magnifying glass: clearly separated fingertips wrapping the "
        "brass handle, natural thumb position.\n"
        "7) Right boot: align the block heel flush with the boot sole.",
    ),
    (
        "r3b",
        "Seven targeted corrections only; everything else stays pixel-identical to the "
        "reference (face, eyes, expression, hat, outfit, background).\n"
        "1) Stance: natural relaxed A-frame stance — a narrow even gap of daylight between the "
        "thighs and between the calves, knees never touching, weight shifted slightly onto her "
        "right leg, feet flat and grounded.\n"
        "2) Notebook hand: five clearly separated fingers with visible joints, gently curled "
        "around the book cover; remove the skeletal, over-long finger look.\n"
        "3) Face: delete the blue hair strand crossing the cheek; keep pale-blue streaks only "
        "inside the hair layers and at the ponytail tips.\n"
        "4) Waist: delete the dangling copper chain segment on the right hip that connects to "
        "nothing.\n"
        "5) Cap: the paper talisman is tied to the cap with a thin red loop around the side "
        "button, lying flat.\n"
        "6) Magnifier hand: distinct fingertips with clear nail lines gripping the handle.\n"
        "7) Boots: right boot heel block joined flush to the sole, no gap or offset.",
    ),
    (
        "r3c",
        "Keep the character exactly as in the reference and change only these details.\n"
        "1) Legs: a relaxed, natural standing pose with a small but unmistakable gap between "
        "the legs — visible daylight from mid-thigh through the knees to the calves, soft "
        "knees, slight contrapposto, feet planted hip-width and flat on the ground.\n"
        "2) Left hand on the notebook: realistic five-finger anatomy, separated fingers, "
        "relaxed grip; no waxy or fused fingers.\n"
        "3) Hair: the pale-blue inner streaks must stay inside the hair (under-layers and "
        "ponytail ends); remove the blue strand lying across the face.\n"
        "4) Right hip: remove the loose floating chain; keep only the two pocket-watch chains "
        "attached cleanly to the belt.\n"
        "5) Hat: pin the paper talisman flat against the cap with a small red cord and brass "
        "pin.\n"
        "6) Right hand on the magnifier: distinct separated fingertips around the brass "
        "handle.\n"
        "7) Right boot: heel block flush with the sole.",
    ),
]


def main() -> None:
    ap = argparse.ArgumentParser(description="以选定候选为参考图做定点精修")
    ap.add_argument("variant", help="候选编号，如 v3")
    ap.add_argument("-n", "--num", type=int, default=len(DEFAULT_FIXES))
    ap.add_argument("--fix", help="自定义修正描述（覆盖默认）")
    ap.add_argument("--tag", default="fix", help="输出文件名标签")
    ap.add_argument(
        "--round",
        type=int,
        default=1,
        choices=[1, 2, 3],
        help="1=第一轮(腿型) 2=第二轮(腿缝+放大镜) 3=第三轮(P1+P2七项修正)",
    )
    ap.add_argument("--src", help="参考图路径（默认 art/raw/variants/character_<variant>.png）")
    ap.add_argument("--force", action="store_true")
    args = ap.parse_args()

    cfg = artgen.load_config()
    character = artgen.load_json(HERE / "character.json")

    src = Path(args.src) if args.src else VAR_DIR / f"character_{args.variant}.png"
    if not src.exists():
        sys.exit(f"找不到参考图：{src}")

    size = character.get("size")
    problems = artgen.validate_openai_size(size) if size else []
    if problems:
        sys.exit(f"size={size} 不合规：" + "；".join(problems))

    ref_b64 = base64.b64encode(src.read_bytes()).decode("ascii")
    OUT_DIR.mkdir(parents=True, exist_ok=True)

    table = {1: DEFAULT_FIXES, 2: ROUND2_FIXES, 3: ROUND3_FIXES}[args.round]
    fixes = table[: max(1, args.num)]
    if args.fix:
        fixes = [(args.tag, args.fix)]

    base_seed = int(cfg.get("seed") or 20261207)

    for i, (tag, fix) in enumerate(fixes):
        target = OUT_DIR / f"character_{args.variant}_{tag}.png"
        if target.exists() and not args.force:
            artgen.log(f"跳过（已存在）：{target.name}")
            continue

        prompt = (
            "Keep this exact character and illustration style. " + fix + "\n"
            "Style: " + character.get("style", "") + "\n"
            "Negative: " + character.get("negative", "")
        )
        (OUT_DIR / f"character_{args.variant}_{tag}.txt").write_text(prompt, encoding="utf-8")

        cfg_i = dict(cfg)
        cfg_i["seed"] = base_seed + 500 + i

        artgen.log(f"[{i+1}/{len(fixes)}] 精修 {args.variant}/{tag}  seed={cfg_i['seed']}")
        try:
            blob = artgen.generate(cfg_i, prompt, ref_b64, size=size)
            target.write_bytes(blob)
            artgen.log(f"    OK -> {target}")
        except Exception as e:
            artgen.log(f"    FAIL {tag}: {e}")
            artgen.log("    如果是 404/400，说明中转站不支持 /images/edits，无法做图生图精修。")

    artgen.log("")
    artgen.log(f"精修结果：{OUT_DIR}")


if __name__ == "__main__":
    main()
