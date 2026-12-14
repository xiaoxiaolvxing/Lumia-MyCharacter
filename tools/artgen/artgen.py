#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
批量生图流水线：为 Slay the Spire 2 角色 mod 一次生成全部卡图 / 角色图。

用法（在本目录下）：
    python artgen.py cards                 # 生成所有还没生成的卡图
    python artgen.py cards --only scene_sketch
    python artgen.py cards --force         # 重画已有
    python artgen.py char                  # 生成角色相关图
    python artgen.py scaffold              # 扫描 C# 卡片类，补全 cards.json 骨架
    python artgen.py check                 # 只做校验，不调 API
    python artgen.py pack                  # 把 raw 图切好写进 mod 的 images 目录

设计要点：
  * 断点续跑：raw/ 里已有文件就跳过，中断后重跑接着来。
  * 一张卡一次请求：失败只重试那一张，不拖累整批。
  * 图生图锚定：character.png 存在时，支持参考图的供应商会带上它，保证同一张脸。
  * 出图后自动裁切到游戏要求的尺寸（大图 1000x760、小图 250x190）。
"""

from __future__ import annotations

import argparse
import base64
import hashlib
import io
import json
import os
import re
import sys
import threading
import time
import urllib.error
import urllib.request
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

try:
    from PIL import Image
except ImportError:
    sys.exit("缺少 Pillow。请用 DSH 自带的 python 运行，或 pip install pillow。")

HERE = Path(__file__).resolve().parent
RAW = HERE / "art" / "raw"
OUT = HERE / "art" / "out"
STATE = HERE / "art" / "state.json"

MOD_ROOT = HERE.parent.parent / "MyCharacter"
BIG_DIR = MOD_ROOT / "images" / "card_portraits" / "big"
SMALL_DIR = MOD_ROOT / "images" / "card_portraits"
CHARUI_DIR = MOD_ROOT / "images" / "charui"

BIG_SIZE = (1000, 760)
SMALL_SIZE = (250, 190)


# --------------------------------------------------------------------------- #
# 基础工具
# --------------------------------------------------------------------------- #

def log(msg: str) -> None:
    print(msg, flush=True)


def load_json(path: Path, default=None):
    if not path.exists():
        return default
    return json.loads(path.read_text(encoding="utf-8"))


def save_json(path: Path, data) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    tmp = path.with_suffix(path.suffix + ".tmp")
    tmp.write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")
    tmp.replace(path)


def load_config() -> dict:
    cfg_path = HERE / "config.json"
    if not cfg_path.exists():
        sys.exit(
            "找不到 config.json。\n"
            "请复制 config.example.json 为 config.json，并填上你的 API key。"
        )
    cfg = load_json(cfg_path)
    for key in ("ark", "openai", "relay", "gemini"):
        block = cfg.get(key) or {}
        env = block.get("api_key_env")
        if env and os.environ.get(env):
            block["api_key"] = os.environ[env]
            cfg[key] = block
    return cfg


def provider_of(cfg: dict) -> dict:
    name = cfg.get("provider", "ark")
    block = dict(cfg.get(name) or {})
    if not block.get("api_key"):
        env = block.get("api_key_env", f"{name.upper()}_API_KEY")
        sys.exit(f"供应商 {name} 没有可用的 API key，请设置环境变量 {env} 或写进 config.json。")
    block["_name"] = name
    return block


# --------------------------------------------------------------------------- #
# HTTP
# --------------------------------------------------------------------------- #

UA = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) artgen/1.0"


def http_post(url: str, payload: dict, headers: dict, timeout: int) -> dict:
    body = json.dumps(payload, ensure_ascii=False).encode("utf-8")
    req = urllib.request.Request(url, data=body, method="POST")
    req.add_header("Content-Type", "application/json")
    # 必须带 UA：不少中转站会直接 403 掉 Python-urllib 的默认 UA（实测 starryapi 如此）。
    req.add_header("User-Agent", UA)
    for k, v in headers.items():
        req.add_header(k, v)
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


def http_get_bytes(url: str, timeout: int) -> bytes:
    req = urllib.request.Request(url)
    req.add_header("User-Agent", "Mozilla/5.0")
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return resp.read()


def http_post_multipart(url: str, fields: dict, files: dict, headers: dict, timeout: int) -> dict:
    """最小 multipart/form-data 实现，不引入第三方依赖。"""
    boundary = "----artgen" + hashlib.md5(str(time.time()).encode()).hexdigest()
    buf = io.BytesIO()

    def w(s: str) -> None:
        buf.write(s.encode("utf-8"))

    for k, v in fields.items():
        if v is None:
            continue
        w(f"--{boundary}\r\n")
        w(f'Content-Disposition: form-data; name="{k}"\r\n\r\n')
        w(f"{v}\r\n")

    for k, (filename, content, mime) in files.items():
        w(f"--{boundary}\r\n")
        w(f'Content-Disposition: form-data; name="{k}"; filename="{filename}"\r\n')
        w(f"Content-Type: {mime}\r\n\r\n")
        buf.write(content)
        w("\r\n")

    w(f"--{boundary}--\r\n")

    req = urllib.request.Request(url, data=buf.getvalue(), method="POST")
    req.add_header("Content-Type", f"multipart/form-data; boundary={boundary}")
    req.add_header("User-Agent", UA)
    for k, v in headers.items():
        req.add_header(k, v)
    with urllib.request.urlopen(req, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))


# --------------------------------------------------------------------------- #
# 供应商适配
# --------------------------------------------------------------------------- #

def gen_ark(p: dict, prompt: str, ref_b64: str | None, cfg: dict) -> bytes:
    """火山方舟 / Seedream。也兼容任何 OpenAI 风格的 /images/generations。"""
    payload = {
        "model": p["model"],
        "prompt": prompt,
        "size": p.get("size", "2304x1728"),
        "response_format": "url",
        "watermark": False,
    }
    if cfg.get("seed") is not None:
        payload["seed"] = cfg["seed"]
    if ref_b64:
        payload["image"] = [f"data:image/png;base64,{ref_b64}"]

    data = http_post(
        p["base_url"].rstrip("/") + "/images/generations",
        payload,
        {"Authorization": f"Bearer {p['api_key']}"},
        cfg.get("timeout", 180),
    )
    item = data["data"][0]
    if item.get("b64_json"):
        return base64.b64decode(item["b64_json"])
    return http_get_bytes(item["url"], cfg.get("timeout", 180))


def _openai_image_payload(p: dict, prompt: str, cfg: dict) -> dict:
    """gpt-image 系列共用的生成参数。尺寸必须是 16 的倍数、宽高比 1:3–3:1。"""
    payload = {
        "model": p["model"],
        "prompt": prompt,
        "n": 1,
        "size": p.get("size", "1536x1024"),
        "output_format": "png",
    }
    if p.get("quality"):
        payload["quality"] = p["quality"]
    if p.get("background"):
        payload["background"] = p["background"]
    if p.get("moderation"):
        payload["moderation"] = p["moderation"]
    # seed：让同一提示词可复现。中转站不一定支持，不支持时通常忽略而非报错。
    if cfg.get("seed") is not None:
        payload["seed"] = cfg["seed"]
    return payload


def gen_openai(p: dict, prompt: str, ref_b64: str | None, cfg: dict) -> bytes:
    """
    OpenAI 官方 / 中转站通用适配。

    有参考图时走 /images/edits：这是 gpt-image 系列的图生图接口，
    参数与文生图不同（JSON 用 images[]，multipart 用 image/image[]）。
    中转站若不支持 edits，会返回 404/400，调用方据此给出明确提示，
    而不是静默退化成纯文生图。
    """
    base = p["base_url"].rstrip("/")
    headers = {"Authorization": f"Bearer {p['api_key']}"}
    timeout = cfg.get("timeout", 180)

    if ref_b64:
        # 优先 JSON + images[]（多数中转站实现的是这种）
        payload = _openai_image_payload(p, prompt, cfg)
        payload["images"] = [{"image_url": f"data:image/png;base64,{ref_b64}"}]
        try:
            data = http_post(base + "/images/edits", payload, headers, timeout)
        except urllib.error.HTTPError as e:
            if e.code not in (400, 404, 415, 422):
                raise
            # 退回 multipart（官方 OpenAI 文档的标准形态）
            data = http_post_multipart(
                base + "/images/edits",
                fields=_openai_image_payload(p, prompt, cfg),
                files={"image": ("reference.png", base64.b64decode(ref_b64), "image/png")},
                headers=headers,
                timeout=timeout,
            )
    else:
        data = http_post(base + "/images/generations", _openai_image_payload(p, prompt, cfg), headers, timeout)

    item = data["data"][0]
    if item.get("b64_json"):
        return base64.b64decode(item["b64_json"])
    if item.get("url"):
        return http_get_bytes(item["url"], timeout)
    raise RuntimeError("响应里既没有 b64_json 也没有 url：" + json.dumps(data, ensure_ascii=False)[:300])


def gen_gemini(p: dict, prompt: str, ref_b64: str | None, cfg: dict) -> bytes:
    parts = [{"text": prompt}]
    if ref_b64:
        parts.append({"inline_data": {"mime_type": "image/png", "data": ref_b64}})

    payload = {
        "contents": [{"role": "user", "parts": parts}],
        "generationConfig": {
            "responseModalities": ["IMAGE"],
            "imageConfig": {
                "aspectRatio": p.get("aspect", "4:3"),
                "imageSize": p.get("image_size", "2K"),
            },
        },
    }
    data = http_post(
        f"{p['base_url'].rstrip('/')}/models/{p['model']}:generateContent",
        payload,
        {"x-goog-api-key": p["api_key"]},
        cfg.get("timeout", 180),
    )
    for cand in data.get("candidates", []):
        for part in cand.get("content", {}).get("parts", []):
            inline = part.get("inline_data") or part.get("inlineData")
            if inline and inline.get("data"):
                return base64.b64decode(inline["data"])
    raise RuntimeError("Gemini 响应里没有图片，可能被安全策略拦截：" + json.dumps(data, ensure_ascii=False)[:300])


GENERATORS = {"ark": gen_ark, "openai": gen_openai, "relay": gen_openai, "gemini": gen_gemini}

# 全局限流：无论并发多少，两次请求之间至少间隔 _min_interval 秒
_rate_lock = threading.Lock()
_last_call = [0.0]


def _throttle(cfg: dict) -> None:
    interval = float(cfg.get("min_interval", 0) or 0)
    if interval <= 0:
        return
    with _rate_lock:
        wait = interval - (time.time() - _last_call[0])
        if wait > 0:
            time.sleep(wait)
        _last_call[0] = time.time()


def generate(cfg: dict, prompt: str, ref_b64: str | None, size: str | None = None) -> bytes:
    p = provider_of(cfg)
    fn = GENERATORS.get(p["_name"])
    if fn is None:
        sys.exit(f"不认识的 provider: {p['_name']}，可选 {list(GENERATORS)}")

    # 允许单次调用覆盖尺寸：立绘用竖版、卡图用横版。
    if size:
        p = dict(p)
        p["size"] = size

    retries = int(cfg.get("retries", 4))
    last = None
    for attempt in range(1, retries + 1):
        _throttle(cfg)
        try:
            return fn(p, prompt, ref_b64, cfg)
        except urllib.error.HTTPError as e:
            detail = e.read().decode("utf-8", "replace")[:400]
            last = f"HTTP {e.code}: {detail}"
            if e.code in (429, 500, 502, 503, 504, 524):
                time.sleep(min(2 ** attempt, 30))
                continue
            raise RuntimeError(last) from None
        except Exception as e:  # 网络抖动、超时
            last = f"{type(e).__name__}: {e}"
            time.sleep(min(2 ** attempt, 30))
    raise RuntimeError(f"重试 {retries} 次仍失败：{last}")


# --------------------------------------------------------------------------- #
# 图片处理
# --------------------------------------------------------------------------- #

def fit_cover(img: Image.Image, size: tuple[int, int]) -> Image.Image:
    """等比放大铺满目标框，再从中心裁切，保证不变形。"""
    tw, th = size
    w, h = img.size
    scale = max(tw / w, th / h)
    nw, nh = max(1, round(w * scale)), max(1, round(h * scale))
    img = img.resize((nw, nh), Image.LANCZOS)
    left = (nw - tw) // 2
    top = (nh - th) // 2
    return img.crop((left, top, left + tw, top + th))


def head_crop(img: Image.Image, size: tuple[int, int], head_ratio: float = 0.30) -> Image.Image:
    """
    从全身立绘里裁出头部区域再缩放。

    头像只有 128x128，直接把全身图缩进去脸就糊成几个像素了。
    全身像的头部大致位于画面上部，这里取顶部 head_ratio 高度的中间区域。
    """
    w, h = img.size
    ch = max(1, int(h * head_ratio))
    cw = min(w, int(ch * size[0] / size[1]))
    left = (w - cw) // 2
    box = (left, 0, left + cw, ch)
    return img.crop(box).resize(size, Image.LANCZOS)


def save_png(img: Image.Image, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    img.convert("RGB").save(path, "PNG", optimize=True)


def write_pack(slug: str, data: bytes, also_small: bool = True) -> None:
    img = Image.open(io.BytesIO(data)).convert("RGB")
    big = fit_cover(img, BIG_SIZE)
    save_png(big, BIG_DIR / f"{slug}.png")
    if also_small:
        save_png(big.resize(SMALL_SIZE, Image.LANCZOS), SMALL_DIR / f"{slug}.png")


# --------------------------------------------------------------------------- #
# 提示词组装
# --------------------------------------------------------------------------- #

def compose_card_prompt(card: dict, character: dict) -> str:
    """
    逐卡按手册标签构造正向提示词。规则（见 ARTGEN_四次新会话操作指南.md）：

      * 每张卡 = 手册「通用画质底座」+ 该卡「单卡提示词原文」。
      * 仅当 tag 明确含「含人物」时，才追加手册「露弥娅人物外观锚点」。
      * 其它任何标签（纯静物/局部分镜/纯怪物/纯念灵/纯场景……）只允许上面两项。

    明确禁止进入卡图提示词的全局字段：
      character.json 的 anchor / style / composition / ref_instruction，
    以及 scene / mood 这类会隐性加入角色外观的补充描述。

    手册的通用反向提示词也不在这里拼接——StarryAPI 的 gpt-image 接口
    没有独立的 negative 参数，混进正向提示词属于规则 6 明令禁止的做法。
    """
    base = (character.get("quality_base") or "").strip()
    if not base:
        sys.exit("character.json 缺少 quality_base（通用画质底座），请先跑 sync_cards_from_manual.py。")

    pieces = [base, card["prompt"].strip()]

    # 用户对单张卡的追加要求（手册原文不改，只在其后补一句），见 sync_cards_from_manual.py
    addendum = (card.get("prompt_addendum") or "").strip()
    if addendum:
        pieces.append(addendum)

    if card.get("has_character"):
        anchor = (character.get("manual_anchor") or "").strip()
        if not anchor:
            sys.exit("character.json 缺少 manual_anchor，无法为 [含人物] 卡拼人物锚点。")
        pieces.append(anchor)

    return "\n".join(p for p in pieces if p)


def ref_image_b64(character: dict, which: str) -> str | None:
    path = RAW / f"{which}.png"
    if not path.exists():
        return None
    return base64.b64encode(path.read_bytes()).decode("ascii")


# --------------------------------------------------------------------------- #
# 命令：scaffold（从 C# 卡片类生成 cards.json 骨架）
# --------------------------------------------------------------------------- #

CARD_RE = re.compile(r"class\s+(\w+)\s*(?::|\().*?MyCharacterCard", re.S)
TITLE_RE = re.compile(r'"zhs"\s*=>\s*new\s+CardLoc\(\s*"([^"]+)"', re.S)


def slugify(name: str) -> str:
    s = re.sub(r"(?<!^)(?=[A-Z])", "_", name).lower()
    return re.sub(r"[^a-z0-9_]", "", s)


def cmd_scaffold(_args) -> None:
    cards_dir = MOD_ROOT.parent / "MyCharacterCode" / "Cards"
    if not cards_dir.exists():
        sys.exit(f"找不到卡片目录：{cards_dir}")

    path = HERE / "cards.json"
    existing = load_json(path, {"cards": []}) or {"cards": []}
    known = {c["slug"] for c in existing["cards"]}

    added = 0
    for cs in sorted(cards_dir.glob("*.cs")):
        text = cs.read_text(encoding="utf-8", errors="replace")
        if not CARD_RE.search(text) or cs.stem in ("MyCharacterCard",):
            continue
        slug = slugify(cs.stem)
        if slug in known:
            continue
        title_match = TITLE_RE.search(text)
        title = title_match.group(1) if title_match else cs.stem
        existing["cards"].append(
            {
                "slug": slug,
                "class": cs.stem,
                "title": title,
                "prompt": f"卡牌插画，表现《{title}》这张牌的效果瞬间。",
                "scene": "",
                "mood": "",
                "_todo": True,
            }
        )
        known.add(slug)
        added += 1

    save_json(path, existing)
    log(f"cards.json 已更新，新增 {added} 张，共 {len(existing['cards'])} 张。")


# --------------------------------------------------------------------------- #
# 命令：cards
# --------------------------------------------------------------------------- #

def cmd_cards(args) -> None:
    cfg = load_config()
    character = load_json(HERE / "character.json")
    data = load_json(HERE / "cards.json", {"cards": []}) or {"cards": []}

    all_cards = data["cards"]
    unlabeled = [c["slug"] for c in all_cards if "has_character" not in c]
    if unlabeled:
        sys.exit(
            "cards.json 里有卡缺 has_character 标签，无法判定是否该拼人物锚点：\n  "
            + ", ".join(unlabeled[:10])
            + "\n请先运行 sync_cards_from_manual.py 从手册重建清单。"
        )

    cards = all_cards
    if args.only:
        want = [s.strip() for s in args.only.split(",") if s.strip()]
        known = {c["slug"] for c in all_cards}
        unknown = [s for s in want if s not in known]
        if unknown:
            sys.exit("--only 里出现 cards.json 不存在的 slug：" + ", ".join(unknown))
        dup = sorted({s for s in want if want.count(s) > 1})
        if dup:
            sys.exit("--only 里有重复 slug（会导致重复计费）：" + ", ".join(dup))
        cards = [c for c in all_cards if c["slug"] in set(want)]

    if args.expect is not None and len(cards) != args.expect:
        sys.exit(f"--expect {args.expect}，实际匹配 {len(cards)} 张。拒绝调用 API，请检查 --only 列表。")

    chars = [c for c in cards if c["has_character"]]
    log(f"本批匹配 {len(cards)} 张：" + ", ".join(c["slug"] for c in cards))

    # 只对本次调用生效：忽略单卡追加句，用于对比「手册原版」与「追加后」的差异。
    if getattr(args, "no_addendum", False):
        cards = [dict(c, prompt_addendum="") for c in cards]
        log("  --no-addendum：本次忽略 cards.json 的 prompt_addendum（只影响本次调用）")
    log(f"  [含人物] {len(chars)} 张（拼人物锚点）：" + (", ".join(c["slug"] for c in chars) or "无"))
    log(f"  非人物   {len(cards) - len(chars)} 张（只拼单卡提示词 + 画质底座）")

    # 参考图只允许用于 [含人物] 卡。ref_for_character_cards 默认关闭：
    # 手册强调 90 张要「强差异化」，竖版全身参考图容易把姿势/构图拽回站桩。
    use_ref = (
        bool(cfg.get("ref_for_character_cards", False)) or getattr(args, "ref", False)
    ) and not getattr(args, "no_ref", False)
    ref = ref_image_b64(character, "character") if use_ref else None
    if ref:
        log("参考图策略：仅 [含人物] 卡带角色参考图（走 /images/edits）。")
    else:
        log("参考图策略：全部纯文生图（人物一致性靠手册锚点文字）。")

    todo = []
    for c in cards:
        target = RAW / f"{c['slug']}.png"
        if target.exists() and not args.force and not getattr(args, "dry_run", False):
            continue
        todo.append(c)

    if not todo:
        log("没有需要生成的卡图。")
    else:
        log(f"待生成 {len(todo)} 张，并发 {cfg.get('concurrency', 3)}。")

    RAW.mkdir(parents=True, exist_ok=True)

    if getattr(args, "dry_run", False):
        # 只写提示词并打印，不调 API——用于发请求前抽查规则是否符合手册。
        for c in todo:
            prompt = compose_card_prompt(c, character)
            (RAW / f"{c['slug']}.txt").write_text(prompt, encoding="utf-8")
            log("")
            log(f"=== #{c['number']} {c['title']} ({c['slug']}) tag={c['tag']} "
                f"has_character={c['has_character']}")
            log(prompt)
        log("")
        log(f"dry-run 结束：已写出 {len(todo)} 个提示词文件，未调用 API。")
        return

    results = {"ok": [], "fail": []}

    def work(card: dict) -> tuple[str, str]:
        prompt = compose_card_prompt(card, character)
        (RAW / f"{card['slug']}.txt").write_text(prompt, encoding="utf-8")
        card_ref = ref if (card["has_character"] and ref) else None
        blob = generate(cfg, prompt, card_ref)
        (RAW / f"{card['slug']}.png").write_bytes(blob)
        write_pack(card["slug"], blob)
        return card["slug"], "ok"

    with ThreadPoolExecutor(max_workers=int(cfg.get("concurrency", 3))) as pool:
        futures = {pool.submit(work, c): c for c in todo}
        for i, fut in enumerate(as_completed(futures), 1):
            card = futures[fut]
            try:
                slug, _ = fut.result()
                results["ok"].append(slug)
                log(f"[{i}/{len(todo)}] OK   {card['title']} -> {slug}.png")
            except Exception as e:
                results["fail"].append(card["slug"])
                log(f"[{i}/{len(todo)}] FAIL {card['title']} ({card['slug']}): {e}")

    save_json(STATE, {"last_run": time.strftime("%Y-%m-%d %H:%M:%S"), **results})
    log(f"\n完成：成功 {len(results['ok'])}，失败 {len(results['fail'])}。")
    if results["fail"]:
        log("失败清单：" + ", ".join(results["fail"]))
        log("重跑同一条命令即可只补失败的图。")


# --------------------------------------------------------------------------- #
# 命令：char（角色图）
# --------------------------------------------------------------------------- #

def cmd_char(args) -> None:
    """
    第 2 步：生成角色参考图。

    `character.png` 是**全库造型锚点**——后面所有卡图都以它为参考图，
    所以这里用的是 character.json 里那份经过确认的英文定稿 prompt，
    而不是临时拼装的中文三视图描述（中英混用会让造型漂移）。
    """
    cfg = load_config()
    character = load_json(HERE / "character.json")

    anchor = character.get("anchor", "")
    style = character.get("style", "")

    # 立绘/参考图走竖版：横版会把全身像裁掉一截，构图直接废掉。
    char_size = character.get("size")
    if char_size:
        problems = validate_openai_size(char_size)
        if problems:
            sys.exit(f"character.json 的 size={char_size} 不合规：" + "；".join(problems))

    # ---- 1. 主参考图：定稿 prompt 一次成型 ----
    ref_target = RAW / "character.png"
    if ref_target.exists() and not args.force:
        log(f"跳过主参考图（已存在，要重画加 --force）：character.png")
    else:
        log(f"生成主参考图：character  (size={char_size})")
        blob = generate(cfg, character["prompt"], None, size=char_size)
        ref_target.parent.mkdir(parents=True, exist_ok=True)
        ref_target.write_bytes(blob)
        (RAW / "character.txt").write_text(character["prompt"], encoding="utf-8")
        log(f"OK -> {ref_target}")

    # ---- 2. 选人立绘：以主参考图为参考图派生，保证与主图完全对齐 ----
    #
    # 之前这里是「用同一段文字独立生成」，结果两张图各画各的：
    # 帽子形态、斗篷主色、姿势气质都对不上。选人立绘必须和主图是同一个造型，
    # 所以改为走 edits（图生图），只换背景与景别，不重新描述角色。
    sel_target = RAW / "char_select.png"
    if sel_target.exists() and not args.force:
        log(f"跳过选人立绘（已存在，要重画加 --force）：char_select.png")
    else:
        ref_b64 = base64.b64encode(ref_target.read_bytes()).decode("ascii")
        select = character.get("select_prompt") or (
            "Same character as the reference image, identical outfit, hairstyle, hat and colors. "
            "Full body standing character-select portrait, vertical composition, facing viewer at a slight angle, "
            "cheerful lively expression with a playful smile, feet firmly on the ground, "
            "clean soft gradient background, character fully visible and not cropped, no ground shadow, no text."
        )
        log(f"生成选人立绘（以主图为参考）：char_select  (size={char_size})")
        try:
            blob = generate(cfg, select, ref_b64, size=char_size)
        except Exception as e:
            # edits 不可用时必须显式失败，不能静默退化成「另画一张」——
            # 那正是两张图对不齐的根因。
            sys.exit(
                f"选人立绘派生失败（/images/edits 不可用）：{e}\n"
                "  这不是可以忽略的错误：退化成纯文生图会让立绘和主图造型不一致。\n"
                "  请换支持参考图的中转站，或改用 ark / gemini 供应商。"
            )
        sel_target.write_bytes(blob)
        (RAW / "char_select.txt").write_text(select, encoding="utf-8")
        log(f"OK -> {sel_target}")

    log("")
    log("角色图已生成：art/raw/character.png（主参考图）、art/raw/char_select.png（选人立绘）。")
    log("请先肉眼确认造型满意，再跑 `python artgen.py cards` —— 后面 90 张都会照着主图来画。")

    # 由角色图派生 UI 小图
    src = RAW / "char_select.png"
    if src.exists():
        img = Image.open(src).convert("RGB")
        CHARUI_DIR.mkdir(parents=True, exist_ok=True)
        save_png(fit_cover(img, (132, 195)), CHARUI_DIR / "char_select_char_name.png")
        gray = fit_cover(img, (132, 195)).convert("L").convert("RGB")
        save_png(gray, CHARUI_DIR / "char_select_char_name_locked.png")
        # 头像只有 128x128：全身图直接缩放会让脸糊成几个像素，必须裁头部。
        icon = head_crop(img, (128, 128))
        save_png(icon, CHARUI_DIR / "character_icon_char_name.png")
        save_png(icon, CHARUI_DIR / "map_marker_char_name.png")
        log("已派生 charui 图：选择界面、锁定态、头像（头部裁切）、地图标记。")


# --------------------------------------------------------------------------- #
# 命令：check
# --------------------------------------------------------------------------- #

def cmd_check(_args) -> None:
    character = load_json(HERE / "character.json")
    data = load_json(HERE / "cards.json", {"cards": []}) or {"cards": []}
    cards = data["cards"]

    log(f"角色提示词：{'有' if character and character.get('prompt') else '缺失'}")
    log(f"卡牌总数：{len(cards)}")

    missing_prompt = [c["slug"] for c in cards if not c.get("prompt", "").strip()]
    todo = [c["slug"] for c in cards if not (RAW / f"{c['slug']}.png").exists()]
    done = [c["slug"] for c in cards if (RAW / f"{c['slug']}.png").exists()]
    slugs = [c["slug"] for c in cards]
    dup = {s for s in slugs if slugs.count(s) > 1}

    log(f"已完成：{len(done)}    未生成：{len(todo)}")
    if dup:
        log("重复 slug：" + ", ".join(sorted(dup)))
    if missing_prompt:
        log("提示词为空：" + ", ".join(missing_prompt))
    if todo:
        log("未生成清单：" + ", ".join(todo))

    # 标签规则检查：只有 tag 含「含人物」才允许出现人物锚点
    unlabeled = [c["slug"] for c in cards if "has_character" not in c]
    if unlabeled:
        log("缺少 has_character 标签：" + ", ".join(unlabeled[:10]))
    chars = [c for c in cards if c.get("has_character")]
    log(f"[含人物] {len(chars)} 张：" + ", ".join(f"#{c['number']}" for c in chars))

    # 提示词一致性：磁盘上的 txt 必须等于当前规则拼出的结果
    drift = []
    leaked = []
    for c in cards:
        txt = RAW / f"{c['slug']}.txt"
        if not txt.exists():
            continue
        actual = txt.read_text(encoding="utf-8")
        if actual != compose_card_prompt(c, character):
            drift.append(c["slug"])
        if not c.get("has_character") and (character.get("manual_anchor") or "")[:60] in actual:
            leaked.append(c["slug"])
    if drift:
        log(f"提示词与当前规则不一致（旧图，需 --force 重生成）：{len(drift)} 张 -> " + ", ".join(drift[:15]))
    if leaked:
        log("非人物卡里混进了人物锚点：" + ", ".join(leaked))

    # 检查 mod 里已有卡图尺寸
    if BIG_DIR.exists():
        bad = []
        for png in BIG_DIR.glob("*.png"):
            w, h = Image.open(png).size
            if (w, h) != BIG_SIZE:
                bad.append(f"{png.name} {w}x{h}")
        if bad:
            log("大图尺寸不合规（应为 1000x760）：" + "; ".join(bad))
        else:
            log("大图尺寸全部合规。")


# --------------------------------------------------------------------------- #
# 命令：pack（从 raw 重新切图）
# --------------------------------------------------------------------------- #

def cmd_estimate(_args) -> None:
    """粗算额度与耗时，避免一次跑 75 张时心里没底。"""
    cfg = load_config()
    data = load_json(HERE / "cards.json", {"cards": []}) or {"cards": []}
    cards = data["cards"]
    todo = [c for c in cards if not (RAW / f"{c['slug']}.png").exists()]

    conc = int(cfg.get("concurrency", 3))
    per = int(cfg.get("seconds_per_image", 25))
    interval = float(cfg.get("min_interval", 0) or 0)

    # 受并发与最小间隔双重约束
    effective = max(conc, 1)
    if interval > 0:
        effective = min(effective, max(1, int(60 / interval)))
    eta = len(todo) * per / max(effective, 1)

    log(f"供应商：{cfg.get('provider')}")
    log(f"总卡数 {len(cards)}，待生成 {len(todo)}")
    log(f"并发 {conc}，最小间隔 {interval}s -> 有效并发约 {effective}")
    log(f"单张约 {per}s，预计耗时约 {eta/60:.1f} 分钟")
    log(f"按 Seedream 4.0 的 2K 档粗估，单张约 0.2-0.3 元，合计约 {len(todo)*0.25:.1f} 元（以实际账单为准）")


def cmd_probe(_args) -> None:
    """
    上线前自检：确认中转站到底支持哪些能力。
    这一步能提前发现「参考图不生效」这种不会报错、但会毁掉 75 张卡的问题。
    """
    cfg = load_config()
    p = provider_of(cfg)
    name = p["_name"]
    base = p["base_url"].rstrip("/")
    headers = {"Authorization": f"Bearer {p['api_key']}"}
    timeout = cfg.get("timeout", 180)

    log(f"供应商：{name}")
    log(f"地址：{base}")
    log(f"模型：{p['model']}")

    size = p.get("size", "")
    if size:
        problems = validate_openai_size(size)
        if problems:
            log(f"尺寸 {size} 不合规：" + "；".join(problems))
            log("请先改 config.json 里的 size，否则 API 会直接报错。")
        else:
            log(f"尺寸 {size} 校验通过。")
    log("")

    ok = {}

    # 1) 文生图
    log("[1/2] 测试文生图 /images/generations ...")
    try:
        blob = gen_openai(p, "一张简单的测试图：深蓝色背景中央一颗金色星星，画面无文字", None, cfg)
        Image.open(io.BytesIO(blob)).verify()
        log(f"      通过，返回图片 {len(blob)//1024} KB")
        ok["generations"] = True
    except Exception as e:
        log(f"      失败：{e}")
        ok["generations"] = False

    # 2) 参考图（edits）
    log("[2/2] 测试参考图 /images/edits（第 3 步能否保持角色一致的关键）...")
    ref = ref_image_b64({}, "character") or ref_image_b64({}, "char_select")
    if not ref:
        log("      跳过：没有 art/raw/character.png，先跑 `char` 生成角色图再测。")
        ok["edits"] = None
    else:
        try:
            blob = gen_openai(
                p,
                "保持参考图中角色的发型、瞳色、服装完全不变，仅把背景换成纯深蓝色，输出卡牌插画",
                ref,
                cfg,
            )
            Image.open(io.BytesIO(blob)).verify()
            log(f"      通过，返回图片 {len(blob)//1024} KB")
            ok["edits"] = True
        except Exception as e:
            log(f"      失败：{e}")
            ok["edits"] = False

    log("")
    if ok.get("generations") and ok.get("edits"):
        log("结论：中转站两项都支持，可以按你的三步方案跑 75 张。")
    elif ok.get("generations") and ok.get("edits") is False:
        log("结论：只支持文生图，不支持参考图。")
        log("      直接跑 75 张的话，每张脸都会不一样，而且程序不会报错。")
        log("      对策：换一个支持 /images/edits 的中转站，或改用 ark / gemini 供应商。")
    elif ok.get("generations") is False:
        log("结论：连文生图都不通，先检查 base_url 和 key。")
    else:
        log("结论：文生图可用；参考图能力未测（缺角色图）。")


def validate_openai_size(size: str) -> list[str]:
    """gpt-image 系列对 size 有硬性约束，提前检查比等 API 报错更省时间。"""
    problems = []
    m_ = re.fullmatch(r"(\d+)x(\d+)", size or "")
    if not m_:
        return [f"size 格式应为 WIDTHxHEIGHT，当前是 {size!r}"]
    w, h = int(m_.group(1)), int(m_.group(2))
    if w % 16 or h % 16:
        problems.append(f"宽高必须是 16 的倍数（当前 {w}x{h}）")
    if not (1 / 3 <= w / h <= 3):
        problems.append(f"宽高比须在 1:3~3:1 之间（当前 {w/h:.2f}）")
    if max(w, h) > 3840:
        problems.append(f"最长边不得超过 3840（当前 {max(w,h)}）")
    px = w * h
    if not (655360 <= px <= 8294400):
        problems.append(f"总像素须在 655360~8294400 之间（当前 {px}）")
    return problems


def cmd_pack(_args) -> None:
    data = load_json(HERE / "cards.json", {"cards": []}) or {"cards": []}
    n = 0
    for c in data["cards"]:
        src = RAW / f"{c['slug']}.png"
        if not src.exists():
            continue
        write_pack(c["slug"], src.read_bytes())
        n += 1
    log(f"已重新打包 {n} 张卡图到 {BIG_DIR.parent}。")


# --------------------------------------------------------------------------- #

def main() -> None:
    ap = argparse.ArgumentParser(description="StS2 角色 mod 批量生图")
    sub = ap.add_subparsers(dest="cmd", required=True)

    p_cards = sub.add_parser("cards", help="批量生成卡图")
    p_cards.add_argument("--only", help="只生成这些 slug，逗号分隔")
    p_cards.add_argument("--force", action="store_true", help="覆盖已有图")
    p_cards.add_argument("--expect", type=int, help="断言匹配到的卡数，不符就拒绝调用 API")
    p_cards.add_argument("--dry-run", action="store_true", help="只写提示词并打印，不调 API")
    p_cards.add_argument("--no-ref", action="store_true", help="即使配置允许，也不给人物卡带参考图")
    p_cards.add_argument("--ref", action="store_true", help="强制给人物卡带参考图（A/B 对比用）")
    p_cards.add_argument("--no-addendum", action="store_true", help="忽略单卡追加句（对比手册原版用）")
    p_cards.set_defaults(func=cmd_cards)

    p_char = sub.add_parser("char", help="生成角色图")
    p_char.add_argument("--force", action="store_true")
    p_char.set_defaults(func=cmd_char)

    sub.add_parser("scaffold", help="扫描 C# 卡片类补全 cards.json").set_defaults(func=cmd_scaffold)
    sub.add_parser("check", help="校验配置与进度").set_defaults(func=cmd_check)
    sub.add_parser("estimate", help="预估耗时与花费").set_defaults(func=cmd_estimate)
    sub.add_parser("probe", help="上线前自检：确认中转站是否支持参考图").set_defaults(func=cmd_probe)
    sub.add_parser("pack", help="重新切图打包").set_defaults(func=cmd_pack)

    args = ap.parse_args()
    args.func(args)


if __name__ == "__main__":
    main()
