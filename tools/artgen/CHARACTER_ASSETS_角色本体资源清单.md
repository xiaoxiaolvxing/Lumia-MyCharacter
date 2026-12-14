# 露弥娅角色本体资源清单（第三段：角色本体）

> 这是「图标补全之后」的下一阶段，**当前的主任务**。
> 本文件回答：**做一个完整的角色 mod，除了卡图和图标，角色本体还需要什么。**
>
> 实测依据：`MyCharacterCode/Character/MyCharacter.cs` +
> `_decomp/BaseLib/BaseLib.Abstracts/PlaceholderCharacterModel.cs`
>
> 创建时间：2026-12-08
> 状态更新：2026-12-09 —— 图标（遗物/药水/能力/事件/Token）已全部完成并发布，
> 主任务正式转向本文件所述的角色本体资源。

---

## 0. 结论先行

当前角色继承 `PlaceholderCharacterModel`，且 **`PlaceholderID` 未覆盖**，
默认值是 `"ironclad"`（铁甲战士）。

**已覆盖 13 项，未覆盖 16 项。** 未覆盖的全部回退到铁甲战士的资源。

这意味着现在进游戏：
- 战斗中立绘是**铁甲战士**
- 攻击/施法/死亡音效是**铁甲战士**
- 选人背景是**铁甲战士**
- 能量计数器样式是**铁甲战士**
- 篝火休息、商店交易动画是**铁甲战士**
- 多人猜拳手势是**铁甲战士**

---

## 1. 完整资源矩阵

### 1.1 已覆盖（13 项，无需再做）

| 成员 | 当前值 |
|---|---|
| `NameColor` | `#8ec8d4` |
| `Gender` | `Neutral` |
| `StartingHp` | 70 |
| `StartingDeck` | 10 张（4×手杖敲击 + 3×风衣急掀 + 3 张单卡） |
| `StartingRelics` | R01 双面怀表 |
| `CardPool` / `RelicPool` / `PotionPool` | 三个自定义池 |
| `CustomIcon` | 自绘 Control |
| `CustomIconTexturePath` | `charui/character_icon_char_name.png` |
| `CustomCharacterSelectIconPath` | `charui/char_select_char_name.png` |
| `CustomCharacterSelectLockedIconPath` | `charui/char_select_char_name_locked.png` |
| `CustomMapMarkerPath` | `charui/map_marker_char_name.png` |

### 1.2 未覆盖（16 项）★ 本清单的重点

| # | 成员 | 类型 | 难度 | 说明 |
|---|---|---|---|---|
| 1 | `CustomVisualPath` | **`.tscn` 场景** | ★★★★★ | **战斗立绘**，最重的一块 |
| 2 | `CustomIconPath` | `.tscn` 场景 | ★★★★ | 顶栏头像场景（当前只换了纹理，没换场景） |
| 3 | `CustomIconOutlineTexturePath` | PNG | ★ | 顶栏头像轮廓 |
| 4 | `CustomEnergyCounterPath` | `.tscn` 场景 | ★★★★ | 能量计数器样式 |
| 5 | `CustomCharacterSelectBg` | `.tscn` 场景 | ★★★★ | 选人背景 |
| 6 | `CustomCharacterSelectTransitionPath` | `.tres` 材质 | ★★★ | 选人转场 |
| 7 | `CustomRestSiteAnimPath` | `.tscn` 场景 | ★★★★ | 篝火休息动画 |
| 8 | `CustomMerchantAnimPath` | `.tscn` 场景 | ★★★★ | 商店交易动画 |
| 9 | `CustomTrailPath` | `.tscn` 场景 | ★★★ | 卡牌拖尾特效 |
| 10 | `CustomArmPointingTexturePath` | PNG | ★ | 多人猜拳·石头 |
| 11 | `CustomArmRockTexturePath` | PNG | ★ | 多人猜拳·布 |
| 12 | `CustomArmPaperTexturePath` | PNG | ★ | 多人猜拳·剪刀 |
| 13 | `CustomArmScissorsTexturePath` | PNG | ★ | 多人猜拳·第四种 |
| 14 | `CharacterSelectSfx` | 音频事件 | ★★ | 选人音效 |
| 15 | `CustomAttackSfx` / `CustomCastSfx` / `CustomDeathSfx` | 音频事件 | ★★ | 战斗三音效 |
| 16 | `CharacterTransitionSfx` | 音频事件 | ★★ | 转场音效 |

---

## 2. 分档：哪些能做，哪些做不了

### 2.1 第一档：纯图片，AI 生图 + 脚本即可（低成本）

| 项目 | 产出 | 说明 |
|---|---|---|
| `CustomIconOutlineTexturePath` | 1 张 PNG | 头像轮廓，脚本从现有图生成白剪影 |
| 4 个 `CustomArm*TexturePath` | 4 张 PNG | 猜拳手势，可用简笔画风格 |

**这一档建议直接做掉**，工作量小、收益明确。

### 2.2 第二档：需要音频素材（中等成本）

| 项目 | 需求 |
|---|---|
| `CharacterSelectSfx` | 选人语音/音效 |
| `CustomAttackSfx` | 攻击音效 |
| `CustomCastSfx` | 施法音效 |
| `CustomDeathSfx` | 死亡音效 |
| `CharacterTransitionSfx` | 转场音效 |

**技术形式**：FMOD 事件路径（形如 `event:/sfx/characters/lumia/lumia_attack`）。

⚠️ **关键限制**：这需要往游戏的 **FMOD 音效工程**里添加事件，
不是简单丢一个 .wav 就能用。要么：
- 用现成的免费音效包，且**复用原版已有的音效事件**（改指向即可）
- 或联系懂 FMOD 的人制作音频 bank

> **低成本方案**：先把 `PlaceholderID` 换成某个音色接近的原版角色
> （如 `"silent"` 静默猎手，女性音色），能立刻改善观感，零素材成本。

### 2.3 第三档：需要 Godot 场景制作（高成本）

这一档是真正的门槛。**这些不是图片，是 `.tscn` 场景文件**：

| 项目 | 本质 |
|---|---|
| `CustomVisualPath` | **战斗立绘**：带骨骼动画的场景 |
| `CustomEnergyCounterPath` | 能量计数器 UI 场景 |
| `CustomCharacterSelectBg` | 选人背景场景 |
| `CustomRestSiteAnimPath` | 篝火动画场景 |
| `CustomMerchantAnimPath` | 商店动画场景 |
| `CustomTrailPath` | 卡牌拖尾粒子场景 |
| `CustomIconPath` | 顶栏头像场景 |

**为什么难**：
- 战斗立绘不是一张静态图，而是**分部件 + 骨骼动画**的 Godot 场景
  （原版用 Spine 或 Godot 的 Skeleton2D）
- 需要把立绘拆成头/身/手/武器等部件，绑骨骼，做 idle/attack/hurt/die 动画
- 这是**角色美术 + 动画师**的工作，不是 AI 生图能替代的

---

## 3. 现实路径建议

### 路径 A：快速可玩版（推荐先做）

**目标**：让角色看起来是「露弥娅」，但不追求完全原创动画。

1. 用 `PlaceholderID = "silent"`（静默猎手，女性）
   → 立绘、音效、动画全部变成女性角色，观感立刻改善
2. 做完第一档的 5 张 PNG（头像轮廓 + 4 个猜拳手势）
3. 顶栏头像用已做好的 `character_icon_char_name.png`

**成本**：1 行代码 + 5 张图。**当天可完成。**

### 路径 B：静态立绘版（中等）

**目标**：战斗中立绘是露弥娅，但不做骨骼动画。

1. 用 AI 生成露弥娅的**全身立绘**（正面/侧面）
2. 在 Godot 里做成**单张精灵**的 `creature_visuals` 场景（无骨骼，只有 idle 微动）
3. 其余动画（attack/hurt）用简单的位移/缩放/闪白代替

**成本**：需要会用 Godot 编辑器做场景，约 1–2 天。

> 参考：`_decomp` 里可以查原版 `creature_visuals` 场景的结构。

### 路径 C：完全原创（高成本）

完整骨骼动画 + 全套音效 + 专属 UI。
**这需要美术 + 动画 + 音频三个专业方向**，不是单人短周期能完成的。

---

## 4. 立绘的技术规格（路径 B 用）

如果要走路径 B，需要知道：

### 4.1 图片规格

- **格式**：PNG，透明背景
- **尺寸**：建议 **1024×1536** 或更高（原版角色立绘是高分辨率）
- **比例**：竖版，全身或 3/4 身
- **朝向**：面向右侧（游戏内玩家角色朝右）

### 4.2 拆件要求（若做动画）

- 头（含帽）
- 躯干（风衣）
- 左右手臂（分开）
- 武器（手杖）
- 披肩（可独立摆动）

### 4.3 需要做的动画

| 动画 | 说明 |
|---|---|
| idle | 待机呼吸 + 披肩微动 |
| attack | 挥杖 |
| cast | 施法（放大镜发光） |
| hurt | 受击后仰 |
| die | 倒地 |

---

## 5. 立绘的提示词素材

角色外观锚点已存在于 `tools/artgen/character.json`，可直接复用：

```
manual_anchor:
Lumia (petite lively teen girl detective, white hair with pale-blue inner streaks,
side ponytail, heterochromia eyes one bright cyan and one glowing violet,
crooked detective peaked cap pinned with a paper talisman ribbon,
ivory-white and dark-indigo two-tone short detective capelet,
white shirt with red necktie, navy pleated skirt,
mismatched black-and-white fingerless gloves)
```

完整版（含怀表、放大镜、念灵）见 `character.json` 的 `anchor` 字段。

---

## 6. 建议的执行顺序

```
第一步（当天）
  └─ PlaceholderID 改为 "silent" + 第一档 5 张 PNG
     └─ 立刻可玩，观感合格

第二步（图标补全之后）
  └─ 生成露弥娅全身立绘（复用 character.json 的 anchor）
     └─ 做成静态 creature_visuals 场景

第三步（可选，成本高）
  └─ 骨骼动画 + FMOD 音效 + 专属 UI 场景
```

### 6.1 第一步的确切改法

文件：`D:\STS2Mods\MyCharacter\MyCharacterCode\Character\MyCharacter.cs`

在 `NameColor` 附近加一行：

```csharp
/// <summary>
/// 占位资源所用的原版角色。
/// 未覆盖时默认 "ironclad"（铁甲战士）——战斗立绘/音效/动画全是男的。
/// 改用 "silent"（静默猎手，女性）可让全部占位资源立刻变成女性角色。
/// 这是**过渡占位**，后续做专属立绘时改为自己的 `creature_visuals`。
/// </summary>
public override string PlaceholderID => "silent";
```

改完：

```powershell
cd D:\STS2Mods\MyCharacter
dotnet build .\MyCharacter.csproj
dotnet publish .\MyCharacter.csproj -c Release
# 校验 PCK 头部 GDPC，然后进游戏看立绘是否变女性
```

> ⚠️ 这一行**只改占位来源**，不影响任何机制与数值。
> 若游戏内立绘异常（不显示/错位），回退成 `"ironclad"` 即可，零风险。

### 6.2 验证要点

进游戏后在**战斗场景**确认：
1. 立绘变成女性角色（不再是铁甲战士）
2. 攻击/受击音效变为女性音色
3. 选人界面背景变化
4. 能量计数器样式变化

这 4 项都变，说明 `PlaceholderID` 生效。

---

## 7. 待验证事项

以下**尚未实测**，动手前需先确认：

1. `PlaceholderID = "silent"` 是否真的能正常加载（需进游戏验证）
2. 原版 `creature_visuals` 场景的具体结构（需查 `_decomp` 或解包游戏 PCK）
3. FMOD 事件能否只靠 mod 覆盖（可能受音频 bank 限制）

### ✅ 已排除的关键疑虑：`.tscn` 能进 PCK

原本最担心「mod 能不能打包场景文件」。已实测确认**可以**：

```ini
# export_presets.cfg
export_filter="all_resources"     # 所有资源都打包，不限于图片
exclude_filter="ModTemplate.json" # 只排除这一个
```

`all_resources` 表示 Godot 会把工程里**所有可导入资源**（`.png` / `.tscn` / `.tres` / `.gd` 等）
一并写入 PCK。所以只要把场景文件放在工程目录内、Godot 能识别，
就会被导出。**路径 B（静态立绘场景）和路径 C（骨骼动画）在打包层面没有障碍**，
剩下的只是「谁来制作这些场景」的问题。

> 仍需实测的是：游戏运行时能否正确加载 mod PCK 里的自定义
> `creature_visuals` 场景（这属于运行时验证，需进游戏）。

---

## 8. 相关文档

| 文档 | 用途 |
|---|---|
| `tools/artgen/ICON_素材清单.md` | 图标类素材（第一、二段） |
| `tools/artgen/ICON_多会话操作指南.md` | 图标批次执行流程 |
| `tools/artgen/character.json` | 角色外观锚点（生立绘用） |
| `HANDOFF.md` | 主交接文档 |
