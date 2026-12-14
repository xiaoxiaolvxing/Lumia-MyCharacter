"""v4：在 v3 定稿（R2A）基础上做「元素融合」。

v3 已经把所有道具/服装元素画全了，但各元素是「并列摆放」的——放大镜、笔记本、
灵体、怀表各占一块。v4 要让它们互相咬合、产生互动，同时保持人物本体不变。
"""
from __future__ import annotations

import argparse
import base64
import sys
from pathlib import Path

import artgen

HERE = Path(__file__).resolve().parent
SRC = HERE / "art/raw/v4_init.png"
OUT_DIR = HERE / "art/raw/refined"

# 每版只描述「元素怎么融合」，不重复角色特征，避免模型重画造型。
FUSIONS = [
    (
        "R2A",
        "Keep the character, face, outfit and pose exactly as in the reference image. "
        "Only improve how the props relate to each other so the composition feels like one "
        "connected scene instead of separate objects.\n"
        "- Have the ghost companion drift closer so it peeks over the rim of the magnifying "
        "glass, and let its faint light catch the brass of the lens rim.\n"
        "- Let the open rune notebook in her other hand tilt so a few pages curl and one thin "
        "ribbon bookmark trails out, tying it visually to the tassels on her hat.\n"
        "- Make the pocket watches hang on visible brass chains that link into her belt, so they "
        "read as attached equipment rather than floating discs.\n"
        "- Unify the light: one soft cool key light from upper left, so the lens glass, the "
        "notebook pages and the ghost all share the same highlight direction.",
    ),
    (
        "R2B",
        "Preserve the reference image's character, expression, hairstyle, hat, capelet, necktie, "
        "skirt, gloves, socks, boots and stance exactly. Rework only the prop staging.\n"
        "- Move the ghost so it hovers right beside the magnifying glass and is partly seen "
        "through the clear lens, slightly distorted, as if she is inspecting it.\n"
        "- Add subtle brass chain links connecting both pocket watches up to the belt buckle.\n"
        "- Let the notebook's glow spill faint blue light onto her gloves and the underside of "
        "her chin, so the magical light source feels physically present.\n"
        "- Keep the capelet and skirt silhouette untouched; only the props and their lighting "
        "should change.",
    ),
    (
        "R2C",
        "Same character, same outfit, same pose as the reference image — do not redesign her. "
        "Change only the arrangement and interaction of the props.\n"
        "- She holds the magnifying glass up so the clear lens frames one of the ghosts behind "
        "it; the ghost appears slightly enlarged inside the glass.\n"
        "- The notebook rests against her hip with its spine tucked under her belt, pages open "
        "and a loose page lifting.\n"
        "- Both pocket watches dangle from short brass chains clipped to the belt, swinging "
        "slightly.\n"
        "- Consistent single light direction across lens, glass, ghost and notebook.",
    ),
]


def main() -> None:
    ap = argparse.ArgumentParser(description="v4 元素融合")
    ap.add_argument("-n", "--num", type=int, default=len(FUSIONS))
    ap.add_argument("--src", default=str(SRC))
    ap.add_argument("--force", action="store_true")
    args = ap.parse_args()

    src = Path(args.src)
    if not src.exists():
        sys.exit(f"找不到参考图：{src}")

    cfg = artgen.load_config()
    character = artgen.load_json(HERE / "character.json")
    size = character.get("size")
    problems = artgen.validate_openai_size(size) if size else []
    if problems:
        sys.exit(f"size={size} 不合规：" + "；".join(problems))

    ref_b64 = base64.b64encode(src.read_bytes()).decode("ascii")
    OUT_DIR.mkdir(parents=True, exist_ok=True)

    fusions = FUSIONS[: max(1, args.num)]
    base_seed = int(cfg.get("seed") or 20261207)

    for i, (tag, body) in enumerate(fusions):
        target = OUT_DIR / f"character_v4_{tag}.png"
        if target.exists() and not args.force:
            artgen.log(f"跳过（已存在）：{target.name}")
            continue

        prompt = (
            "Keep this exact character and illustration style. " + body + "\n"
            "Style: " + character.get("style", "") + "\n"
            "Negative: " + character.get("negative", "")
        )
        (OUT_DIR / f"character_v4_{tag}.txt").write_text(prompt, encoding="utf-8")

        cfg_i = dict(cfg)
        cfg_i["seed"] = base_seed + 700 + i

        artgen.log(f"[{i+1}/{len(fusions)}] v4 融合 {tag}  seed={cfg_i['seed']}")
        try:
            blob = artgen.generate(cfg_i, prompt, ref_b64, size=size)
            target.write_bytes(blob)
            artgen.log(f"    OK -> {target}")
        except Exception as e:
            artgen.log(f"    FAIL {tag}: {e}")

    artgen.log("")
    artgen.log(f"v4 结果：{OUT_DIR}")


if __name__ == "__main__":
    main()
