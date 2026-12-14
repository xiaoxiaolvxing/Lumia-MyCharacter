# 露弥娅（Lumia）角色 Mod · 交接索引

> 2026-12-10 00:30 ｜ **只读这一页即可开工，按需再读子文档。**

## 一句话现状

机制、90 张卡、卡图、遗物/药水/能力/事件图标、事件宽幅配图 **全部完成并发布**。
`PlaceholderID = "silent"` 已生效（女性占位，已发布）。
**2026-12-10 PCK 实证**：头像轮廓 PNG + 4 张猜拳手势 PNG **已随包发布但未生效**
（BaseLib 按 PlaceholderID 拼 `res://images/` 约定路径，当前实际显示 silent 占位）。
**2026-12-10 更新**：轮廓 + 4 手势已 override 接入并发布。**轮廓已游戏实测通过**；
4 手势单人看不到（原版仅多人宝藏房投票渲染），**待开多人房间实测**（双开 + 控制台
`multiplayer test` 即可，见 `docs/ASSETS.md`）。临时单人调试补丁已试过并撤销，
踩坑记录在 `docs/API.md`（Harmony Postfix 参数注入）。
**当前主任务**：战斗立绘已接入并部署，待游戏实测。用户选择第四轮候选 1，定稿纹理为 `MyCharacter/images/creature_visuals/lumia_combat_side_right.png`，场景为 `MyCharacter/scenes/creature_visuals/mycharacter.tscn`，`MyCharacter.cs` 已 override `CustomVisualPath`。场景不直接引用游戏外部 C# 脚本，使用 BaseLib `NCreatureVisualsFactory` 转换。暂存 PCK 的 GDPC 头、资源路径、Godot ResourceLoader 加载与五个 unique-name 节点均验证通过；DLL/PDB/manifest/PCK 已部署且与暂存哈希一致。Godot ResourceLoader 已验证实际部署 PCK 的贴图、场景实例与五个必需 unique-name 节点。用户指出角色偏小并提供同分辨率原版战斗截图后，按图中可见高度估算原版约 275px、露弥娅旧版约 238px；Sprite2D scale 已从 `0.16343` 调为 `0.1889`，position Y 从 `-121.2` 调为 `-140.3` 保持靴底锚点，Bounds 不变；新版已重新发布部署并通过 PCK ResourceLoader 检查。该倍率是用户提供的同分辨率截图比例估算，不是 Silent Spine bounds 精确推导。新版已进入首场战斗：画面可见人物约 275px 高，与原版参照接近，脚底完整；鼠标悬停显示角色名，hover 区响应。`scale=0.1889` 版已实测约 275px 高、头脚完整且 hover 正常。之后按用户反馈先调至 `0.20`，再微调至最新已部署 `scale=0.21`、offset Y `-156.1`；Bounds / markers 不变。新版 PCK 通过 ResourceLoader 验证。用户要求自行操作游戏，助手不得再启动、点击、输入或操作游戏；`scale=0.21` 尚待用户实测，意图位置与通用受击 VFX 待触发确认；当前静态单帧不含受击姿势动画。早期 `lumia_combat_idle.png`、`lumia_combat_enemy_gaze.png` 草稿未采用，无场景引用。不得回退到 Tripo/旧 B 方案图稿或旧视频流程。
**2026-12-11 复核**：头像场景 `CustomIconPath` 确认**无需实现**（`CustomIcon` override 优先短路）；能量计数器/卡牌拖尾/选人转场/音效当前均为 silent 占位且运行正常，charui 的 `big_energy.png`/`text_energy.png` 未被代码引用；是否升级为专属实现待用户确认（详见 `docs/ASSETS.md` 表格与 `tools/artgen/CHARACTER_ASSETS_总清单.md` 修订稿）。
**2026-12-11 23:45 M1 战斗动画已落地发布** → **⚠️ 23:53 已回退**：用户实机报告立绘全黑剪影，根因未查明（离线验证全部 PASS，属运行时交互问题，首要嫌疑是 AnimationTree active 与 BaseLib 场景转换的交互）。`mycharacter.tscn` 已恢复纯静态五节点版本并重新发布（PCK SHA-256 前缀 `2bac064933c61161`），PCK 内场景验证 PASS（无 AnimTree/TalkPos 残留）。**一切场景级动画改动冻结**，重试前须先离线复现或经用户同意小步灰度。当前主线改为 M2 素材流水线：用户用豆包生成视频、助手负责提取（抽帧/抠像/图集），接入方式确定前不动场景。详见 `docs/ANIM_PLAN.md` M1 落地记录一节。**动画入口已核实**：静态立绘路线下 Attack/Cast/Hit/Dead 触发为空安全 no-op（攻击/施法音效仍播，当前 silent 占位）；场景内加 `AnimationPlayer` 做 idle 微动可行（BaseLib 转换保留子节点），姿态动画需触发映射（Harmony postfix 或 `CreateCustomVisuals`），方案与证据见 `docs/ASSETS.md`。
工作区清理记录见 `docs/CLEANUP_2026-12-09.md`。

## 子文档地图（按需读，别全读）

| 文件 | 内容 | ~token |
|---|---|---|
| `docs/ENV.md` | 环境、构建发布、产物验证 | 1,500 |
| `docs/STATUS.md` | 完成度总表、**待游戏实测清单**、已知隐患 | 2,100 |
| `docs/ASSETS.md` | **★ 主任务**：角色本体 16 项未覆盖资源 | 1,850 |
| `docs/ANIM_PLAN.md` | **★ 战斗动画计划**：BaseLib 非 Spine 动画链路 + 豆包图生视频流水线 | 2,200 |
| `docs/API.md` | **踩过的 API 坑**（改代码前必读） | 4,200 |
| `docs/CODE.md` | 用户偏好约束、代码结构、改卡铁律 | 1,400 |
| `docs/ART.md` | 生图工具链、事件宽幅图工作流 | 1,500 |
| `docs/CLEANUP_2026-12-09.md` | 工作区清理记录、五类分流规则 | 1,200 |
| `HANDOFF_选人框图重做.md` | 选人框图线收尾记录（已完结） | 2,000 |

## 三条铁律（无论做什么都适用）

1. **不要改类名 / 文件名 / 命名空间** —— 卡图按类名 snake_case 硬绑定。
2. **不要编造 API** —— 先在 `sts2.xml` / `BaseLib.xml` 或 `_decomp` 反编译源码确认。
3. **无版本控制**（没有 git），改之前想清楚，不要假设能回滚。

## 上下文纪律（务必遵守）

新会话开场成本已实测：读 3 个大文档 = **约 3 万 token**，还没开始干活。

- **只读本索引 + 你真正需要的那 1 个子文档**。
- 大文件不要整份读：`_decomp`（4540 个 .cs）、`.godot`（861 个产物）、`PCK`（159MB）
  一律用脚本或 `Select-String` 只取需要的字段。
- **同一排查方向连续 3 步无进展 → 停下问用户**，别换角度硬试。
- 换模型会让缓存前缀全部失效，要换优先开新会话。

## 目录约定

- 权威源码：`D:\STS2Mods\MyCharacter`（`C:\Users\...\outputs\MyCharacter\` 是旧副本，勿改）
- 不要扫描：`_decomp\`、`MyCharacter\.godot\`、`tools/artgen/art\`
