# 批量生图工具（artgen）

> **2026-12-08 起规则变了，先读这一节。**
>
> 卡图提示词的唯一来源是提示词手册
> `01_露弥娅_75张卡牌生图提示词手册.md`（正文覆盖 #01–#90 共 90 张）。
> 每张卡的提示词 = **手册通用画质底座 + 该卡单卡提示词原文**，
> **只有 tag 明确含 `[含人物]` 的卡**才追加手册人物锚点、才允许带角色参考图。
> 纯静物 / 局部分镜 / 纯怪物 / 纯念灵 / 纯场景一律只拼前两项。
>
> `character.json` 里的 `anchor` / `style` / `composition` / `ref_instruction`
> **只服务 `char` 命令出角色立绘**，禁止进入任何卡牌提示词。
>
> 流程：`sync_cards_from_manual.py` 重建 `cards.json`（带 `tag` / `has_character`）
> → `artgen.py cards --only ... --expect N --force` → `verify_prompts.py` 验收。
>
> **单卡例外**：若某张手册标「非人物」的卡要求出现主角（例：#05《降灵敕令》），
> 在 `sync_cards_from_manual.py` 的 `CHARACTER_OVERRIDES` 里登记卡号 + 理由；
> 若还要给某张卡补一句画面要求（例：两指夹符纸），登记到 `PROMPT_ADDENDUMS`（同样要写理由）。
> 两者都**不改手册原文**，也不要在 `cards.json` 里手改（会被 sync 覆盖）。

## 命令一览

| 命令 | 作用 |
| --- | --- |
| `probe` | 自检：测 generations + edits，校验尺寸 |
| `char` | 出三视图和选择界面立绘，派生 charui 小图 |
| `cards` | 批量出卡图，已有自动跳过 |
| `cards --only a,b,c` | 只出这几张 |
| `cards --only a,b,c --expect 3 --force` | 断言命中 3 张并重画（批次任务用这个） |
| `cards --only a,b --dry-run` | 只写提示词并打印，**不调 API**（发请求前抽查用） |
| `cards --no-ref` / `--ref` | 强制关 / 开人物卡参考图（A/B 对比用） |
| `scaffold` | 扫 `MyCharacterCode/Cards/*.cs` 补进 cards.json（旧路径，已被 sync 取代） |
| `check` | 只校验进度，不调 API（含提示词漂移检查） |
| `estimate` | 估耗时和花费 |
| `pack` | 从 raw 重新切图 |

`sync_cards_from_manual.py` 与 `verify_prompts.py` 都是「只读手册 + 校验」，
前者写 `cards.json`，后者对照手册逐条核对 `cards.json` 与 `art/raw/*.txt`。

## 关于尺寸（这里有个坑）

游戏要求卡图是 **1000×760**，但 gpt-image-2.6 要求尺寸必须是 **16 的倍数**——1000×760 不合法，直接传会报错。

工具的处理是：用合法尺寸生成，再本地裁切。默认 `2000x1520`，因为它的比例正好是 1.316，**和 1000×760 完全一致，裁切不损失任何画面**。

| 尺寸 | 比例 | 裁切损失 |
| --- | --- | --- |
| `2000x1520` ✅ 默认 | 1.316 | 无 |
| `1536x1024` | 1.500 | 左右各切约 6% |
| `1000x760` ❌ | — | 16 的倍数不满足，API 直接拒 |

如果中转站不认 `2000x1520`，退用 `1536x1024`。`probe` 会自动校验尺寸合法性。

## 每批的固定动作

```powershell
$py = 'D:\软件\dsh-data\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe'
& $py .\sync_cards_from_manual.py            # 仅当手册或 C# 卡名变了才需要跑
& $py .\artgen.py cards --only <本批slug> --expect <本批张数> --dry-run   # 先抽查提示词
& $py .\artgen.py cards --only <本批slug> --expect <本批张数> --force     # 再真跑
& $py .\verify_prompts.py --only <本批slug>  # 验收：提示词/标签/锚点
```

`--expect` 是硬断言：命中数不符会直接退出，**不会**调用 API。
`--dry-run` 只写 `art/raw/<slug>.txt` 并打印，适合发请求前肉眼确认规则。

## 断点续跑

- `art/raw/` 里已有的图会跳过，中断后重跑接着来
- 单张失败只影响那一张，重跑自动补
- 每张图的实际提示词存在 `art/raw/<slug>.txt`，方便复盘

## 目录

```
tools/artgen/
  artgen.py                  主脚本
  sync_cards_from_manual.py  从手册重建 cards.json（带 tag / has_character）
  verify_prompts.py          对照手册验收 cards.json 与 art/raw/*.txt
  character.json             画质底座 + 人物锚点 + 角色立绘配置
  cards.json                 逐卡提示词（手册原文）
  config.example.json        配置模板
  art/raw/                   原始出图（别删，断点续跑靠它）
```

出图后自动写入：

- `MyCharacter/images/card_portraits/big/<slug>.png` — 1000×760
- `MyCharacter/images/card_portraits/<slug>.png` — 250×190

之后 `dotnet publish` 即可。

## 备选供应商

如果中转站的 edits 不支持，可以换：

- `"provider": "ark"` — 火山方舟 Seedream，国内直连，支持参考图，便宜
- `"provider": "gemini"` — Gemini 图像模型

改 `provider` 和对应块即可，`cards` 命令不用动。
