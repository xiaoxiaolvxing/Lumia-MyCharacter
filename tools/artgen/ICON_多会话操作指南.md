# 露弥娅图标补全：多会话并行操作指南

> 面向「开多个新会话分别处理」的场景。每个会话只做**一个**批次，互不重叠。
> 本指南所有路径、slug、尺寸均为**实测核对**结果，可直接执行。
>
> 创建时间：2026-12-08

---

## 0. 为什么需要这份指南

角色 mod 的功能已基本完成（90 张卡机制 + 卡图 + 5 事件 + 14 遗物 + 4 药水），
但**图标类美术几乎全是占位图**：所有遗物共用一张 `relic.png`，所有药水共用一张
`potion.png`，所有能力/状态共用一张 `power.png`。游戏里这些格子长得一模一样。

本指南把这批缺口拆成**互不重叠的独立批次**，可交给多个新会话并行完成。

---

## 1. 现状实测基线（不要重复做已完成的部分）

| 资源 | 现状 | 结论 |
|---|---|---|
| 卡图 `card_portraits/` | 107 张（250×190）+ `big/` 107 张（1000×760） | ✅ 已完成 |
| 角色 UI 图标 `charui/` | 6 张已替换 | ✅ 已完成 |
| **遗物图标** `relics/` | 只有 `relic.png` + `relic_outline.png` + `big/relic.png` | ❌ **14 件共用** |
| **药水图标** `potions/` | 只有 `potion.png` + `outline/potion.png` | ❌ **4 瓶共用** |
| **能力/状态图标** `powers/` | 只有 `power.png` + `big/power.png` | ❌ **27 个共用** |
| **资源图标（线索/灵能）** | 借用 `power.png` / `relic.png` | ❌ 需专门设计 |
| 事件配图 | 无 | ❌ 5 个事件全占位 |
| 角色战斗立绘/音效 | `PlaceholderID` 未覆盖 = `"ironclad"` | ❌ 仍是铁甲战士（**本指南不覆盖**） |

> ⚠️ 角色立绘、音效、选人背景属于「需要美术产出」的重资产，**不在本指南范围**。
> 本指南只处理**可由 AI 生图 + 脚本切图**解决的图标类资源。

---

## 2. 命名与路径规则（已核实，务必遵守）

### 2.1 文件名怎么来的

所有图标文件名 = **C# 类名转 snake_case**。

```csharp
// 代码里的规则
$"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".RelicImagePath();
```

`RemovePrefix()` 会砍掉第一个 `-` 之前的部分（即 `MYCHARACTER-`），再转小写。

```
MYCHARACTER-DOUBLE_FACED_WATCH  →  double_faced_watch
MYCHARACTER-SPIRIT_BARRIER_POWER →  spirit_barrier_power
```

**绝对不要改类名或文件名**，否则图标全部失配（代码会 fallback 到占位图并刷警告）。

### 2.2 目录与尺寸

| 资源 | 小图（游戏内） | 大图 | 尺寸 |
|---|---|---|---|
| 遗物图标 | `images/relics/<slug>.png` | `images/relics/big/<slug>.png` | 94×94 |
| 遗物轮廓 | `images/relics/<slug>_outline.png` | — | 94×94 |
| 药水图标 | `images/potions/<slug>.png` | — | 256×256 |
| 药水轮廓 | `images/potions/outline/<slug>.png` | — | 256×256 |
| 能力图标 | `images/powers/<slug>.png` | `images/powers/big/<slug>.png` | 64×64 |

> 轮廓图（outline）是**白色/浅色的单色剪影**，用于高亮描边。
> 可以先做图标，再程序化生成轮廓（取 alpha 通道填白），不必单独生图。

### 2.3 缺失时的行为

代码有 fallback：找不到 `<slug>.png` 就用 `relic.png` / `power.png` / `potion.png`。
所以**缺图不会崩溃**，只是显示成占位图。这允许分批渐进替换。

---

## 3. 批次划分（每个新会话做一个）

| 批次 | 内容 | 数量 | 建议会话数 |
|---|---|---|---|
| **A** | 资源图标（线索 + 灵能） | 2 | 1 个会话 |
| **B** | 遗物图标 | 14 | 2 个会话（各 7 件） |
| **C** | 能力/状态图标 | 27 | 3 个会话（各 9 个） |
| **D** | 药水图标 | 4 | 1 个会话 |
| **E** | 6 张 Token 卡图 | 6 | 1 个会话 |
| **F** | 事件配图 | 5 | 1 个会话 |

**建议顺序**：A → B → C → D（图标类，收益最大）→ E → F。

---

## 4. 通用工作流（每个批次都照这个走）

### 4.1 新会话启动提示词模板

```text
请在 D:\STS2Mods\MyCharacter 继续露弥娅 mod 的图标补全。
先读 HANDOFF.md 和 tools\artgen\ICON_多会话操作指南.md，再读本批次的 slug 清单。
你只负责【批次 X：<名称>】的 <N> 个图标，不要碰其它批次，不要修改游戏代码。
按指南第 2 节的路径与尺寸规则生成，文件名必须与 slug 完全一致。
完成后报告：成功/失败清单、文件尺寸校验结果、是否有 fallback 警告。
```

### 4.2 生图方式

项目已有 `tools/artgen/artgen.py`（中转站 gpt-image-2.6），但它**只支持卡图**，
不支持图标。两个选择：

**方案一（推荐）：扩展 artgen**
复用它的 API 调用、并发控制、重试逻辑，新增 `icons` 子命令。
需要读 `artgen.py` 的 `cmd_cards` 与 `write_pack`，照抄请求逻辑，改输出路径。

**方案二：手工小批量**
图标数量少（2–27 个），可直接写一个独立脚本调同一 API，用 Pillow 缩放到目标尺寸。

> API 配置见 `tools/artgen/config.json`（`base_url`、`model`、`size`、`quality`）。
> 密钥从环境变量 `RELAY_API_KEY` 读，**绝不写进文件**：
> ```powershell
> $key = Read-Host 'StarryAPI key' -AsSecureString
> $env:RELAY_API_KEY = [System.Net.NetworkCredential]::new('', $key).Password
> ```

### 4.3 生图提示词要点

图标与卡图**风格必须统一**，否则界面会很脏。建议所有图标共用一段底座：

```
masterpiece, best quality, 2D game icon, centered composition,
clean silhouette, readable at small size, thick outlines,
flat shading, no text, no watermark, no frame, transparent background,
```

再拼接每个图标的具体描述。**关键约束**：

- 图标要**小尺寸可读**（64×64 时还能辨认），不要塞太多细节
- 统一**视角**（建议正面或 3/4 侧）与**光照方向**
- 统一**色板**：角色主色是 `#8ec8d4`（青蓝），线索是 `#e79b73`（暖橙），灵能是 `#91c6dc`（浅蓝）
- 背景必须**透明**（alpha 通道），否则会盖住 UI

### 4.4 生成后处理（脚本已实测可运行）

项目自带 Python 与 Pillow（已验证 Pillow 12.3.0）：

```powershell
$py = 'D:\软件\dsh-data\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe'
```

**缩放 + 生成白剪影轮廓**（一次产出两张，遗物/药水通用）：

```python
# tools/artgen/make_icon.py
import sys
from PIL import Image

src, out_resized, out_outline, size = sys.argv[1], sys.argv[2], sys.argv[3], int(sys.argv[4])

img = Image.open(src).convert("RGBA").resize((size, size), Image.LANCZOS)
img.save(out_resized)

# 轮廓 = 保留 alpha，颜色全填白
alpha = img.split()[3]
white = Image.new("RGBA", img.size, (255, 255, 255, 0))
white.putalpha(alpha)
white.save(out_outline)

print("resized:", Image.open(out_resized).size)
print("outline:", Image.open(out_outline).size)
```

用法：

```powershell
# 遗物：94×94，同时出图标与轮廓
& $py .\make_icon.py 'art\raw\glow_chalk.png' `
    '..\..\MyCharacter\images\relics\glow_chalk.png' `
    '..\..\MyCharacter\images\relics\glow_chalk_outline.png' 94
```

> 只需要图标、不需要轮廓的（能力图标），可只取第一个输出，
> 或把 `out_outline` 指向临时路径。

### 4.5 完成后必须做

1. **校验尺寸**：每张图必须等于目标尺寸（94/64/256）
2. **校验文件名**：与 slug 逐字一致（大小写、下划线）
3. **重新发布**，否则 PCK 里不会包含新图：

```powershell
cd D:\STS2Mods\MyCharacter
dotnet build .\MyCharacter.csproj
dotnet publish .\MyCharacter.csproj -c Release
```

4. **校验 PCK**（判定标准不是退出码）：

```powershell
$p='D:\steam\steamapps\common\Slay the Spire 2\mods\MyCharacter\MyCharacter.pck'
$b=[System.IO.File]::ReadAllBytes($p)
[System.Text.Encoding]::ASCII.GetString($b,0,4)   # 必须是 GDPC
```

5. **查日志确认没有 fallback 警告**：

```
%APPDATA%\SlayTheSpire2\logs\godot.log
```

搜 `images/relics`、`images/powers`、`images/potions` 的路径警告。
如果还有警告，说明对应 slug 的文件名或路径不对。

---

## 5. 批次 A：资源图标（线索 / 灵能）★ 最高优先级

### 为什么最优先

你截图里圈出的就是这两个。它们是**战斗常驻显示**的资源计数图标，
出现在能量球旁边，玩家每次看手牌都会看到。

### 当前实现（需要改代码）

```csharp
// MyCharacterCode/Resources/ClueResource.cs
public override string IconPath => "power.png".PowerImagePath();   // 借用能力占位图
public override Color MainColor => new("e79b73");                  // 暖橙

// MyCharacterCode/Resources/SpiritResource.cs
public override string IconPath => "relic.png".RelicImagePath();   // 借用遗物占位图
public override Color MainColor => new("91c6dc");                  // 浅蓝
```

### 要做的

1. 生成两个图标：
   - **线索**：放大镜 / 指纹 / 卷宗 / 发光线索，暖橙色系 `#e79b73`
   - **灵能**：幽灵火焰 / 灵体 / 幽蓝光点，浅蓝色系 `#91c6dc`
2. 存到 `images/charui/` 下，建议命名：
   - `resource_clue.png`（64×64 或 128×128，建议 128 再缩）
   - `resource_spirit.png`
3. **修改两处代码**指向新图：

```csharp
// ClueResource.cs
public override string IconPath => "resource_clue.png".CharacterUiPath();

// SpiritResource.cs
public override string IconPath => "resource_spirit.png".CharacterUiPath();
```

> ⚠️ `CharacterUiPath()` 指向 `images/charui/`，与现有的 `big_energy.png` 同目录。

4. 发布并进游戏确认这两个图标已替换。

### 这个批次要改代码

这是**唯一**需要改 C# 的批次。其余批次只加图片文件。

---

## 6. 批次 B：遗物图标（14 件）

### slug 清单（逐字复制）

```
glow_chalk
mint_candy
exorcism_sticker
cracked_magnifier
yin_yang_fan
spirit_realm_card
scales_of_truth
night_parade_lantern
awakened_watch
detective_badge
all_weather_warrant
spare_inkwell
special_teapot
double_faced_watch
```

### 每件遗物的视觉要点

| slug | 名称 | 视觉描述建议 |
|---|---|---|
| `double_faced_watch` | 双面怀表 | 黄铜怀表，一面正常表盘、一面裂开泛幽光 |
| `awakened_watch` | 双面怀表·觉醒 | 同上但表盘碎裂重组，双指针同一夹缝，更强光效 |
| `glow_chalk` | 荧光粉笔 | 半截粉笔，笔尖发青绿荧光 |
| `mint_candy` | 薄荷提神糖 | 糖纸包裹的圆形薄荷糖，薄荷绿 |
| `exorcism_sticker` | 除灵贴纸 | Q 版小幽灵便利贴，黄色 |
| `cracked_magnifier` | 裂纹放大镜 | 黄铜放大镜，镜片有一道裂纹 |
| `yin_yang_fan` | 阴阳折扇 | 折扇，一半黑一半白 |
| `spirit_realm_card` | 灵界名片 | 烫金名片，边缘烧焦 |
| `scales_of_truth` | 真理天平 | 小天平，一端称布丁 |
| `night_parade_lantern` | 百鬼夜行灯 | 提灯，里面有小灵体排队 |
| `detective_badge` | 神探徽章 | 铜质徽章，亮晶晶 |
| `all_weather_warrant` | 全天候搜查证 | 泛黄纸质通行证，带印章 |
| `spare_inkwell` | 备用墨水瓶 | 玻璃墨水瓶，蓝色墨水 |
| `special_teapot` | 特制红茶壶 | 陶瓷茶壶，冒热气 |

### 产出（每件 3 张）

```
images/relics/<slug>.png           94×94
images/relics/<slug>_outline.png   94×94  （白剪影）
images/relics/big/<slug>.png       94×94  （可同图，或更高分辨率）
```

合计 **42 个文件**。

### 分两个会话

- 会话 B1：前 7 个 slug
- 会话 B2：后 7 个 slug

---

## 7. 批次 C：能力/状态图标（27 个）

### slug 清单

```
haunting_power
insight_power
seance_power
spirit_barrier_power
case_files_power
ghost_story_column_power
perfect_recreation_power
spirit_detective_agency_power
spirit_replay_power
logic_loop_power
dual_nature_power
dual_world_echo_power
barrier_counter_power
bitter_coffee_power
clumsy_assistant_power
detectives_whim_power
footprint_tracing_power
haunting_shadow_power
immortal_spirit_domain_power
medium_constitution_power
medium_marathon_power
all_spirits_return_power
agency_strength_power
exorcist_blow_strength_power
paper_talisman_dexterity_power
shikigami_guard_power
temporary_strength_down_power
```

### 视觉要点

- **核心机制类**（`haunting_power` 灵祟 / `insight_power` 明察 / `seance_power` 降灵 /
  `spirit_barrier_power` 灵障）：这 4 个最重要，玩家会频繁看到，必须辨识度极高
- **能力牌附属**（`xxx_power` 对应某张能力牌）：可复用该卡图的**核心元素特写**
- **临时属性类**（`agency_strength_power` 等）：可用统一的「力量/敏捷」符号 + 角色色调

### 产出（每个 2 张）

```
images/powers/<slug>.png       64×64
images/powers/big/<slug>.png   64×64（或更高）
```

合计 **54 个文件**。

### 分三个会话

- C1：`haunting_power` … `spirit_replay_power`（9 个）
- C2：`logic_loop_power` … `haunting_shadow_power`（9 个）
- C3：`immortal_spirit_domain_power` … `temporary_strength_down_power`（9 个）

---

## 8. 批次 D：药水图标（4 瓶）

### slug 清单

```
clue_revealing_water
concentrated_spirit_dew
seance_incense_pill
truth_elixir
```

### 视觉要点

| slug | 名称 | 描述 |
|---|---|---|
| `clue_revealing_water` | 线索显影水 | 玻璃小瓶，淡黄液体，柠檬感 |
| `concentrated_spirit_dew` | 浓缩灵能露 | 幽蓝发光液体，冒气泡 |
| `seance_incense_pill` | 降灵香丸 | 药丸状，冒紫烟 |
| `truth_elixir` | 真相秘药 | 稀有药水，金色+紫，华丽瓶身 |

### 产出（每瓶 2 张）

```
images/potions/<slug>.png           256×256
images/potions/outline/<slug>.png   256×256（白剪影）
```

合计 **8 个文件**。

---

## 9. 批次 E：6 张 Token 卡图

### 背景

这 6 张是选择界面的选项牌（#21 灵光一闪 / #25 急转直下 / #86 等价交换）。
它们是 2026-12-08 修复的「选择界面崩溃」bug 的产物，**目前没有卡图**。

### slug 清单

```
bright_idea_clue_option
bright_idea_spirit_option
sudden_turn_clue_option
sudden_turn_spirit_option
equivalent_exchange_barrier_option
equivalent_exchange_spirit_option
```

### 产出

```
images/card_portraits/<slug>.png        250×190
images/card_portraits/big/<slug>.png    1000×760
```

合计 **12 个文件**。

### 注意

Token 牌在选择界面是**大尺寸显示**的，建议直接用文字性的简洁构图
（如「线索」图标 + 数量、「灵能」图标 + 数量），保持与批次 A 的资源图标一致。

---

## 10. 批次 F：事件配图（5 个）

### slug / 名称

| 事件类 | 中文名 | 文件 |
|---|---|---|
| `LostAndFoundBox` | 墙缝里的失物招领箱 | `Events/LostAndFoundBox.cs` |
| `HeadlessKnightCase` | 无头骑士的假案委托 | `Events/HeadlessKnightCase.cs` |
| `MidnightDessertStall` | 幽界深夜甜品摊 | `Events/MidnightDessertStall.cs` |
| `NotaryTypoDocket` | 灵界公证处的错字卷宗 | `Events/NotaryTypoDocket.cs` |
| `MidnightPawnshop` | 裂隙当铺的午夜典当 | `Events/MidnightPawnshop.cs` |

### 需要先确认

事件配图**需要改代码**（在事件类里覆写配图路径）。

BaseLib 已提供这些虚属性（`BaseLib/BaseLib.Abstracts/CustomEventModel.cs`，已核实）：

```csharp
public virtual string? CustomInitialPortraitPath => null;    // 事件立绘（主要用这个）
public virtual string? CustomBackgroundScenePath => null;    // 背景场景 .tscn
public virtual string? CustomVfxPath => null;                // 特效 .tscn
```

原版默认路径规则（`EventModel.cs`）：

```
events/<事件ID小写>.png            ← 立绘
events/<事件ID小写>_phobia_mode.png ← 恐惧模式变体（可选）
```

事件 ID 形如 `MYCHARACTER-LOST_AND_FOUND_BOX`，所以实际找的是
`events/mycharacter-lost_and_found_box.png`。

**推荐做法**：不改代码，直接把图放到原版约定的路径，
靠 `ImageHelper.GetImagePath("events/<id>.png")` 自动命中。
这样批次 F 也变成「只加图片」，无需碰 C#。

> 若图放进去仍不显示，再在事件类里覆写 `CustomInitialPortraitPath` 指向显式路径。
> 这一步需要进游戏验证，属于本指南中**唯一未实测**的环节。

### 尺寸

事件立绘在界面中是**竖版大图**，建议 **512×512** 或更大正方形，透明背景。
具体尺寸可参考原版 `packed/events/` 下的图（本工程未解包，需自行确认）。

> 建议**最后做**，因为它依赖路径验证，风险最高。

---

## 11. 并行执行注意事项

### 必须遵守

1. **一个会话只做一个批次**，不要把多个批次塞进一个会话
2. **批次之间文件不重叠**：B 只写 `images/relics/`，C 只写 `images/powers/`，
   D 只写 `images/potions/` —— 这是可以安全并行的前提
3. **批次 A 会改 C# 代码**（`ClueResource.cs` / `SpiritResource.cs`），
   不要和其它改代码的会话同时进行
4. **不要并发跑 `dotnet publish`**：多个会话同时发布会让 PCK 互相覆盖。
   建议**图片全部生成完**后，由**一个会话统一发布一次**

### 推荐执行顺序

```
第一轮（可并行）：批次 A + B + C + D + E   （各自只写自己的图片目录）
第二轮（串行）：统一 dotnet publish + 进游戏验证
第三轮（单独）：批次 F（需先验证事件图 API）
```

> 如果批次 A 要改代码，建议**先做 A 并发布验证**，再并行 B–E 的图片生成，
> 最后再统一发布一次。

---

## 12. 验收清单

每个批次完成后逐项确认：

- [ ] 所有 slug 都有对应文件，文件名逐字一致
- [ ] 所有文件尺寸等于目标尺寸
- [ ] 背景是透明（alpha 通道），不是白底
- [ ] 64×64 缩小后仍可辨认（能力图标尤其重要）
- [ ] `dotnet publish` 成功，PCK 头部 `GDPC`
- [ ] `godot.log` 里没有对应目录的图片路径警告
- [ ] 进游戏实际看到图标已替换（不是占位图）

---

## 13. 已知的坑（前人踩过）

1. **不要改类名/文件名** —— 卡图和图标都按 slug 硬绑定，改名全部失配
2. **不要读 `MyCharacter/.godot/`** —— 861 个构建产物，浪费时间
3. **不要 grep `_decomp/`** —— 4540 个文件，要按精确路径读单个文件
4. **PCK 判定看头部不看退出码** —— Godot 导出会报无害证书错误并返回 -1
5. **`ResourceLoader.Exists` 不能放热路径** —— 实测触发 8478 次拖死主线程
6. **本地化改完必须重新 publish** —— 否则 PCK 里是旧的

---

## 14. 相关文档

| 文档 | 用途 |
|---|---|
| `HANDOFF.md` | 主交接文档：机制、API 事实、待办 |
| `README_FOR_AGENT.md` | 工作区导航（哪些目录不要扫） |
| `tools/artgen/ICON_素材清单.md` | **★ 素材数据源**：全部 slug + 中文名 + 机制 + 风味文案，供 Gemini 写提示词 |
| `tools/artgen/CHARACTER_ASSETS_角色本体资源清单.md` | 角色本体资源（立绘/音效/动画）缺口与技术门槛 |
| `tools/artgen/README.md` | 生图工具用法 |
| `tools/artgen/ARTGEN_四次新会话操作指南.md` | 卡图重生成流程（可参考其批次写法） |
| `tools/artgen/config.json` | API 配置（base_url / model / size） |

### 三段式工作流

```
① 提示词生成会话（Gemini）
   读 ICON_素材清单.md → 输出结构化 JSON
        ↓
② 生图会话
   读 JSON → 调 API → 缩放/切图 → 写入 images/ → publish
        ↓
③ 角色本体资源（另行评估）
   见 CHARACTER_ASSETS_角色本体资源清单.md
```

需求来源（卡牌与机制设计）：

```
C:\Users\独自旅行\Documents\Codex\2026-12-06\2-mod-c-2-mod-alchyr\outputs\
├── 02_露弥娅_75张卡牌与机制开发需求说明书.md   ← 机制唯一需求来源
└── 01_露弥娅_75张卡牌生图提示词手册.md         ← 卡图提示词
```
