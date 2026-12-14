# 战斗动画可行性分析：豆包图生视频 → idle/受击/攻击/死亡（2026-12-11）

> 结论先行：**可行**。接入层比预期好——BaseLib 3.4.9 已内置"非 Spine 动画转发"补丁，
> 我们只需在 `mycharacter.tscn` 里加 Godot 动画节点并按约定命名。
> 主要工作量在素材生产：图生视频 → 抽帧 → 抠像 → 帧动画，以及一致性控制。

## 一、接入层：已核实的代码证据

### 1. 所有战斗动画事件汇聚到一个入口

`NCreature.SetAnimationTrigger(string)`（`MegaCrit.Sts2.Core.Nodes.Combat.NCreature` L1011）：
攻击/施法/受击/死亡/复活全部经过它：
- `CreatureCmd.TriggerAnim` L1205（"Attack"/"Cast"/"Hit"/"PowerUp"，受击见 L371）
- `NCreature` L596 / L1122（"Dead"）、L1140（"Revive"）

### 2. BaseLib 已为无 Spine 的角色接管该入口

`BaseLib.Patches.UI.CustomAnimationPatch`（已读反编译源码）：
- `SetAnimationTrigger` prefix：角色无 Spine 动画时，在 visuals 场景里按优先级
  **AnimationTree(状态机) → AnimationPlayer → AnimatedSprite2D** 搜节点，按名字表播放：
  - "Hit" → 依次尝试 `Hit / Hurt / hit / hurt`
  - "Dead" → 依次尝试 `Dead / Die / dead / die`
  - 其他（Attack/Cast/Idle/PowerUp/Revive）→ 原名 + 全小写
- `StartDeathAnim` postfix + `AnimDie` transpiler：存在自定义动画源时，
  死亡等待时长 = `CustomCharacterModel.DeathAnimTime`（上限 5s，**我们可在 MyCharacter.cs override**）。
- `AnimTempRevive` prefix：无 Spine 时先尝试播 `revive / Revive`，没有则回退原版淡入淡出。

### 3. 场景改动范围

现有 `mycharacter.tscn` 根合同（`%Visuals` / `%Bounds` / `%IntentPos` / `%CenterPos` / `%FormVfx`）**不动**，
在根节点下加：
- `AnimationPlayer`（clips：`idle` 循环、`attack`、`hit`、`cast`、`die`，texture 轨道换帧）
- `AnimationTree`（**必须** `AnimationNodeStateMachine` 作 TreeRoot，BaseLib 只支持这种）：
  状态 `idle ⇄ attack/hit/cast/die`，动作状态播完自动过渡回 `idle`——
  这解决了 AnimatedSprite2D 路线"播完停在最后一帧"的问题。
- 节点放根节点直接子级（BaseLib `FindNode` 先查直接子级，再 `Visuals/T`、`Body/T`，最后递归）。
- `idle` 作为状态机初始状态自启；静态图作为兜底保留（动画节点找不到帧时仍显示原立绘）。

### 4. 不受影响的部分

- 游戏节奏与动画长度解耦：`TriggerAnim` 只等 `min(waitTime*0.5, 0.25s)`，
  玩家 `AttackAnimDelay=0.15s`；`IsPlayingHurtAnimation`/`IsPlayingIdleAnimation`
  在静态路线恒 false/安全。
- `SetScaleAndHue`、液体覆盖层等均针对 `SpineBody`（null 时跳过），已核实安全。
- PCK 打包：`export_filter="all_resources"`，动画节点与精灵图集直接进包，无额外配置。

## 二、素材层：豆包/Seedance 图生视频

### 能力（2026-12 核实）

- 图生视频：定稿 PNG 作**首帧**（画面从定稿姿态开始运动，与现有立绘无缝衔接）；
  Seedance 2.5 支持 4–30s、480p/720p/1080p、24fps；部分模式支持**尾帧**输入。
- 硬约束：**输出 RGB 视频，无 alpha 通道** → 必须逐帧抠像。

### 分项可行性

| 动画 | 可行性 | 说明 |
|---|---|---|
| idle 待机 | ★★★★☆ | 图生视频最擅长的轻微运动（呼吸、披风/发丝飘动）。循环方案：**首帧=定稿 PNG、尾帧=同一张图**，天然收口；或生成 8s 选 2-4s 最稳片段交叉淡化 |
| hit 受击 | ★★★☆☆ | 幅度小（后仰/闪避），易同步；状态机播完自动回 idle |
| die 死亡 | ★★★☆☆ | 倒地/消散可行；`DeathAnimTime` 提供等待兜底，死亡后另有通用消失逻辑 |
| attack 攻击 | ★★☆☆☆ | 风险最高：大动作+武器轨迹易漂移变形；**AI 视频里的角色位移无法映射到游戏内位移**（锚点固定脚底原点）。建议第一版改"上半身小幅度挥击"，或先用位移+游戏 VFX 替代 |

### 处理流水线（视频 → 帧动画）

1. 生成：纯色浅背景（便于抠像）、提示词约束"仅轻微动作、镜头固定、无位移"。
2. 24fps 抽帧 → 筛帧去抖（AI 视频帧间抖动会造成精灵闪烁）。
3. 逐帧抠 alpha（rembg/RVM 类工具）；**最大风险点**：白发+浅色系、帽子边缘的抠像质量。
4. 降采样到约 512×768/帧、12fps，打包精灵图集（AtlasTexture + SpriteFrames）控制体积
   （PCK 已 165MB；建议 idle 48–96 帧、hit 8–12、attack 12–20、die 15–25）。

## 三、建议里程碑

1. **M1（零素材风险）**：AnimationPlayer + AnimationTree 状态机接入 BaseLib 链路，
   先用轻量动效跑通 Hit/Dead/Idle 触发（呼吸浮动、受击闪白+抖动、死亡淡出下沉）→ 实机验证触发链。
2. **M2**：豆包生成 idle（首帧=尾帧=定稿 PNG）→ 流水线 → 替换 idle 状态。
3. **M3**：hit/die 视频动画；attack 最后做或维持 M1 方案。

### M1 落地记录（2026-12-11 23:45 完成，待实机验证）

- `tools/build_anim_scene.gd`：程序化生成新 `mycharacter.tscn`（可重跑再生成）。
- 新增节点：`AnimTree`（AnimationTree，root_node=".."，active=true）+ `%TalkPos` Marker2D(0,-320)。
- 动画库（AnimationTree 自带 library，"" 命名）：`idle`(2.4s 循环，上下浮动±2.5+微摆)、
  `attack`(0.32s 前扑)、`cast`(0.5s 起手+微亮)、`hit`(0.28s 抖动+红闪)、`die`(1.0s 倒地下沉+淡出，**非循环保持终帧**)、
  `revive`(0.45s 从倒地恢复)、`powerup`(0.8s 起势+亮)。全部作用于 `Visuals`，基位 (0,-156.1)/scale 0.21 不变。
- 状态机：Start→idle(auto)；idle⇄attack/cast/hit/powerup/revive（回程 auto）；idle→die（无回程，保持死亡帧）；die→revive。
  **BaseLib 触发名全部命中**：Attack→attack、Cast→cast、Hit→hit、Dead→die、Revive→revive、PowerUp→powerup（原名+小写尝试表）。
- `MyCharacter.cs` 新增 `override float DeathAnimTime => 1.0f`（与 die clip 时长一致）。
- 构建发布：`dotnet publish -c Release` 直接写入游戏 Mods 目录（PCK 164,959,444 bytes，GDPC ✅）。
- 验证：`tools/verify_anim_scene.gd` 对磁盘场景与**已部署 PCK** 均 PASS（六 unique 节点、状态机类型、
  7 动画 HasAnimation、13 转场连通、playback 可取、idle 循环/die 非循环/时长 1.0s）。
- 部署哈希：PCK `0EE75983...AB4B9`（SHA-256 完整：`0ee759834108e7419c30f9ed12b07139cfb523281fc41d29779c1106df6ab4b9`），
  DLL `21b934571077e3ba89368c22266cbfddc790c63b7f6dd052363186c9bc61ff0a`。
- **待实机验证（用户操作）**：idle 自启呼吸浮动；打牌/出牌触发 attack/cast；受击红闪抖动；死亡倒地淡出保持；
  复活恢复；PowerUp（如有触发卡/遗物）；气泡是否出现在头顶（TalkPos）。
- 旧版纯静态场景已被替换；如需回退，旧内容仅是删掉 AnimTree/TalkPos（git 不存在，重跑
  `build_anim_scene.gd` 前的版本未备份，回退需手工删两个节点）。

### M1 落地记录（2026-12-11 23:45）→ **⚠️ 已回退（23:53）：实机立绘全黑，根因未查明**

- **实机结果**：用户进战斗后角色渲染为纯黑剪影（姿势/位置正确，敌人与环境正常）。
  判定为本轮场景改动引入。**立即回退**：`mycharacter.tscn` 恢复为纯静态五节点版本，
  `DeathAnimTime` override 一并撤销；重新发布部署（PCK 164,949,940B，GDPC ✅，
  SHA-256 前缀 `2bac064933c61161`，DLL `9f86ef26370d2a50`），
  PCK 内场景验证 PASS（children 仅 FormVfx/Visuals/Bounds/CenterPos/IntentPos，无 AnimTree/TalkPos 残留）。
- **黑剪影根因未查明**，待查线索（离线静态验证全部 PASS，说明是**运行时交互问题**）：
  1. AnimationTree active 与 BaseLib `NCreatureVisualsFactory` 场景转换的运行时交互（首要嫌疑）；
  2. 值轨道（position/rotation/modulate）在转换后的目标节点上的解析异常；
  3. 游戏内某个依赖 Visuals 结构/材质的系统（液体覆盖、hue、form VFX）与新增节点冲突。
- **教训与后续纪律**：M1/M2/M3 及篝火/商店 idle 微动、PowerUp 等**一切场景级动画改动全部冻结**；
  重试前必须先离线复现黑剪影（如 Godot 独立渲染实例化场景对比）或经用户同意小步灰度（先只加 inactive AnimTree）。
- 生成器与验证器保留在 `tools/build_anim_scene.gd` / `tools/verify_anim_scene.gd`（离线验证 PASS 但**不充分**，
  不能作为接入安全的依据，仅供复用结构）。
- **当前主线改为 M2 素材流水线**：用户自行用豆包生成视频，助手负责提取（抽帧/筛帧/抠 alpha/精灵图集），
  接入方式确定前不动游戏场景。

### M2 idle 素材提取记录（2026-12-12 完成）

- 来源：用户豆包生成的 15.04s 720×960 24fps 视频（`D:\STS2Mods\_video\idle_20261212\source.mp4`）。
- 交付：`D:\STS2Mods\_video\idle_20261212\out\` — 精灵图集 `idle_lumia_sheet.png`（48 帧 ping-pong，
  单帧 304×600，9 列，9.2MB，≤4096 纹理限制）+ `idle_lumia_sheet.json` + 25 张唯一帧 RGBA 序列 +
  棋盘格 GIF 预览 + `REPORT.md`。
- 抠像：本地背景建模（rembg 模型下载被代理阻断）：时序中值+多项式拟合背景 → 差分键控 → 形态清理 → 边缘去污染。
  质检通过：轮廓干净、白袜/白手套无误透明、脚下阴影去除、帧间配准稳定、ping-pong 无缝循环。
- 时序分析：整段 15.00s 处完美回位（如需 6.25s 或全长循环，脚本可重跑换段）。
- 接入仍冻结；素材与接入方案解耦（SpriteFrames / AnimationPlayer 均可直接使用该图集）。

### M2 v2 重做（2026-12-12 01:15）：用户反馈 v1 没抠干净，已换神经抠像重出

- v1 问题（深色背景质检暴露）：脚下阴影残留、hit 帧烟尘半透明残留、白袜/白大衣半透明 + 灰描边
  （白袜 vs 浅灰背景对比度仅 ~25，差分键控先天不足）。
- 解决：从 hf-mirror.com 下载 `skytnt/anime-seg` 的 **isnetis.onnx**（176MB，存 `D:\STS2Mods\_video\isnetis.onnx`），
  改用 IS-Net anime 神经抠像 + 孤立火花残粒清除 + 大洞不填 + 内部实心 + 边缘去污染。
- 两套图集统一 bbox x[2,638] y[17,959]、scale 0.655、单帧 416×616：idle 48 帧 ping-pong（8.1MB）、
  hit 18 帧 ping-pong（3.6MB），深色背景全分辨率质检通过。
- 唯一帧序列：`idle_20261212/out/frames_rgba_reg/`、`hit_20261212/out/frames_rgba/`。接入仍冻结。

### M2 v3 修复（2026-12-12 01:20）：用户反馈两处抠像缺陷

- **idle 幽灵消失**：IS-Net 不认半透明幽灵精灵。修复：最终 alpha = **max(神经 matte, σ 过滤差分键控)**——
  幽灵带蓝色色偏（中性灰烟雾 σ 色偏小被正常滤除，两者可分），差分部分找回幽灵。
- **hit 人脸被毁**：f_0103（4.25s）火花糊在脸上，参考帧大范围替换（31k px）造成双重曝光毁脸。
  修复：**f_0103 弃用**（序列 16 帧），f_0104/105 改窄阈值清理。
- 现状：idle 48 帧 / hit 16 帧 ping-pong，统一 bbox 416×616，GIF 预览与 QC（`_video/qc_v3.jpg`）通过。
  教训：特效与面部重叠的帧优先弃用或小范围清理，不要大范围参考帧替换。

### M2 v4→v5 修复（2026-12-12 01:24-01:28）：hit 2-7 帧问题

- v3 问题定位：① snap 帧（2-4）头发/大衣周围灰色光环；② 后仰帧（5-7）帽顶融化闪烁。
- v4 尝试全帧 matte 最大值池化 → 帽子修好了但 snap 帧产生"运动并集光环"（快速动作下邻帧 matte 取 max
  = 整圈轮廓外半透明灰罩，连站立帧都中招）。
- v5 最终方案：**逐像素运动门控池化**——邻帧 matte 只在「邻帧与当前帧像素差 <30（高斯平滑）」的区域生效。
  快速运动区自动失效（无光环），慢速静止区补洞（帽子修复）。深灰底全帧 QC 通过。
- **流水线最终形态**（后续死亡/攻击视频直接复用）：NN matte（isnetis.onnx）→ 运动门控时序池化 →
  孤立暖色火花组件清除 → σ过滤差分并集（仅 idle 类有伴生小物体的素材）→ 大洞不填 → 内部实心 → 边缘去污染 →
  统一 bbox 图集。

### M2 hit 素材提取记录（2026-12-12 完成）

- 来源：用户豆包受击视频 15.07s（`D:\STS2Mods\_video\hit_20261212\source.mp4`）。受击瞬间 4.25s，
  金色火花特效在 f_0102–f_0105，按要求去除（三轮迭代：warm/hot/pale 阈值 + 干净参考帧差分限定 + 替换修补）。
- 交付：`D:\STS2Mods\_video\hit_20261212\out\` — `hit_lumia_sheet.png`（18 帧 ping-pong @12fps，
  单帧 416×616，3.8MB）+ JSON + 10 张唯一帧 + `REPORT.md`。
- **与 idle 配准一致**：统一 bbox（源 x[2,638] y[16,958]、scale 0.655）重出两套图集，
  可直接在同一 SpriteFrames/AnimationPlayer 混用，锚点无需单独调。
  **idle_lumia_sheet.png/.json 已同步重出**（单帧 416×616、8.9MB；旧 304×600 版删除）。
- 已知微小差异：两批视频靴底位置差 ~10 源 px（AI 批次差异），接入时如脚位不齐微调 offset。
- 接入仍冻结。

### ⚠️ 2026-12-12 02:00 重置：idle/hit 素材全部删除，等豆包重新生成

- 用户决定弃用现有 idle 与受击两套素材（多轮抠像修复后仍有质量问题），豆包将重新生成视频。
- **已删除**：`D:\STS2Mods\_video\idle_20261212\`、`D:\STS2Mods\_video\hit_20261212\` 两个目录全部内容
  （含原视频 source.mp4、全部帧、图集、GIF、QC 图、REPORT.md，共约 405MB），以及 `_video` 根下所有 diag/qc/test 诊断图。
  上文 M2 各节的交付路径均已失效，仅保留过程经验与教训。
- **保留**：`D:\STS2Mods\_video\isnetis.onnx`（176MB anime 抠像模型，新视频流水线直接复用）。
- 新视频生成建议沿用上次提示词要点：首帧=尾帧=定稿立绘 PNG、镜头固定、人物无位移、**纯色背景且注明"无烟尘/无粒子特效/无闪光"**（本次受击视频的火花烟尘是主要质量问题来源）。
- 流水线（抽帧 → NN 抠像 + 门控池化 → 统一 bbox 图集）经验保留在本文，新视频到位后重跑。

### 重新生成提示词 v2（2026-12-12 12:25，全部重写、带硬约束）

通用参数：图生视频模式；**首帧 = 定稿立绘** `D:\STS2Mods\MyCharacter\tools\artgen\art\combat_enemy_facing_20261211\lumia_combat_candidate_1.png`；idle/hit/attack 的**尾帧也选同一张**（循环收口）；720p 或 1080p。

关键变化 vs v1：①背景浅灰 → **纯绿幕**（与白发白大衣对比拉满，抠像不再依赖低对比差分）；
②显式禁止烟尘/火花/闪光/粒子（上次受击视频主要污染源）；③锁定外观防漂移；④背景写明"无渐变无阴影无反光"。

**① idle 待机（时长 4–8 秒）**

> 镜头完全固定不动。角色站在完全均匀的纯绿色单色背景前，原地做轻微的呼吸起伏：胸口和肩膀缓缓起伏，白发发梢和大衣下摆轻微飘动，帽子装饰微微晃动。双脚不移动，身体不位移、不转身，保持面朝右侧的站姿和首帧图片中的外观、服装、颜色，不变形不变色。表情不变，动作幅度小而柔和，缓慢循环。背景无渐变、无阴影、无反光。全程无烟尘、无粒子、无闪光、无任何特效元素。画面稳定无抖动，无文字，无水印。

**② 受击（时长 2–3 秒，短）**

> 镜头完全固定不动。角色站在完全均匀的纯绿色单色背景前，原地被突然击中：上半身猛地向后小幅仰缩，头部后仰，发丝和衣摆向后扬起，随即快速恢复到首帧图片中的原站立姿势。动作短促干净，只发生一次，不重复。双脚不移动，身体不位移，不转身。角色外观、服装、颜色与首帧图片完全一致。背景无渐变、无阴影、无反光。全程无烟尘、无火花、无闪光、无弹孔、无粒子、无任何击中特效。无文字，无水印。

**③ 攻击（时长 2–3 秒，短）**

> 镜头完全固定不动。角色站在完全均匀的纯绿色单色背景前，原地用右手向前方快速挥动她手中的放大镜划出一道攻击：上半身小幅前倾挥动后立即收回，恢复到首帧图片中的原站立姿势。动作干脆利落，只发生一次。全程放大镜始终握在右手中不脱手，挥击方向无轨迹光效、无斩击特效、无闪光。双脚不移动，身体不位移。角色外观、服装、颜色与首帧图片完全一致，左手书本和身旁两只小幽灵保持原位。背景无渐变、无阴影、无反光。全程无烟尘、无粒子、无任何特效。无文字，无水印。

**④ 死亡（时长 3–5 秒，尾帧不设，最终姿势保持）**

> 镜头完全固定不动。角色站在完全均匀的纯绿色单色背景前，失去力气缓缓向后倒地瘫坐，最终静止在坐倒姿势不动。动作缓慢自然连贯，只发生一次，无弹跳无重复。角色外观、服装、颜色与首帧图片完全一致，不新增任何元素。背景无渐变、无阴影、无反光。全程无烟尘、无粒子、无闪光、无任何特效。无文字，无水印。

生成验收要点（收到视频后先查）：背景是否均匀单色、有无特效残留、角色是否位移、首尾帧是否回位（idle/hit/attack）、外观与立绘是否一致。

### M2 重做完成：四套素材提取（2026-12-12 18:50，豆包新视频 v2 提示词）

- 来源：用户豆包重新生成的 4 条视频（720×960 24fps，绿幕背景，存放 `D:\STS2Mods\_video\new_20261212\`）：
  v1=idle 15.07s、v2=attack 10.08s、v3=hit 15.07s、v4=die 15.07s。
- 分段：idle 0–3.25s（40 帧 ping-pong 78）、attack 0.5–3.0s 第一摆（31 帧 ping-pong 60；AI 挥了两次，6.25s 弃用）、
  hit 0.25–3.0s（34 帧正向一次 2.83s，受击点 0.75–1.0s，f63-73 补抠）、
  **attack/hit 改正向一次播放**（用户反馈 ping-pong 观感"播两次"；游戏侧播完自动回 idle）、
  **die 5.5–8.5s（37 帧正向 3.08s，两轮剪短：6s→4.1s→3.1s）**。idle 保持 ping-pong（呼吸循环语义正确）。
- 流水线：isnetis.onnx 神经抠像 + 运动门控时序池化 + **绿幕去污**（绿主导像素清除 thr12 + 软边去绿溢）
  + 形态清理 + 统一 bbox x[33,719] y[15,949] scale 0.655，单帧 448×612，四套配准一致。
- 交付：`D:\STS2Mods\_video\new_20261212\out\` — 四套 `*_lumia_sheet.png/.json` + 唯一帧序列 + 深灰底 GIF 预览。
  QC（qc_new3.jpg）：绿幕无残留、attack 放大镜镜片完好、die 地面投影清除、白发白袜实心。
- 注意：v2 attack 的 AI 违反提示词加了蓝色魔法粒子（1.25s 附近），粒子本体随抠像保留在 glass 附近，
  面积小；如不要可换 6.25s 第二摆重切。接入仍冻结。

### M2 绿幕残留修复（2026-12-12 19:10，用户反馈头发有绿残留，三轮收敛）

- 问题层层揭示：①发丝边缘半透明绿晕（池化把邻帧 max 后固化 alpha，软边去污碰不到）→ 全像素去污染
  `img_c=(img-(1-a)bg)/a`（每视频二次多项式拟合绿幕背景平面）；
- ②帽檐上方发丝束间的绿斑被抠像判为实心 → 头部区(y<460)全局绿清除，但误伤青色放大镜镜片 →
  加 `G-B>5` 区分绿幕(G>B)与青镜片(B≥G)，镜片恢复；
- ③裙下/腿间绿幕地面投影（暗绿 gdom~18）在头部区之外 → 改**全局绿清除**（角色无绿主导色，奶油斗篷
  gdom≤7、金饰 R>G、镜片 B≥G 均安全）；
- ④清绿产生的内部小洞被"小洞填补"逻辑回填、绿色 RGB 随之复活 → **重排流程**：先补洞后清绿，清绿后
  洞保持透明（洞就是背景）；
- ⑤透明像素 RGB 残留绿色会在缩放采样时混入边缘 → 颜色外渗（最近不透明像素填充透明区）。
- 终态流水线：NN matte → 门控池化 → 闭运算/补洞/羽化 → 全像素去污染 → 全局绿杀 → 软边羽化+去绿溢 →
  颜色外渗 → 统一 bbox 缩放出图。残留量化（精修指标，排除金饰/镜片）：idle 610、attack 626、hit 790、
  die 2569（原 1-9 万），视觉不可见。qc_final2.jpg 全帧通过。

### M2 接入实施（2026-12-12 23:11，用户授权后按灰度纪律执行）

- **方案**：`Visuals` 从 Sprite2D 换成 **AnimatedSprite2D**（SpriteFrames 单资源：idle 78f loop /
  attack 31f / hit 34f / die 37f，全部 12fps，AtlasTexture 切 448×612 图集）。
  触发链零自写代码：BaseLib `CustomAnimationPatch.SearchRecursive<AnimatedSprite2D>` 自动发现并
  按触发名播放（Attack→attack、Hit→hit、Dead→Die→die）；Cast/PowerUp/revive 无动画安全跳过。
- **回 idle**：`MyCharacter/scripts/anim_return_to_idle.gd` 挂在 Visuals 上——非循环动画播完自动回
  idle，die 例外（保持坐姿终帧）。autoplay=idle 开机自播。
- **对齐**：静态立绘 1184×1792 内容脚底 y1637、屏显角色高 313px → 新帧角色高 601px →
  scale=0.52、position=(5,-159.1)，脚底精确落回原点（±3px）。
- **DeathAnimTime**：`MyCharacter.cs` override 3.2f（die 3.08s + 余量，BaseLib 死亡等待上限 5s）。
- **构建器/验证器**：`tools/build_anim_spriteframes.gd`（可重跑）、`tools/verify_anim_integration.gd`
  （磁盘场景 30+ 断言 PASS）、`tools/verify_deployed_anim.gd`（**已部署 PCK 17/17 PASS**）。
- **部署**：PCK 190,366,272B（+26MB 图集数据）GDPC ✓，SHA-256 前缀 `16d17240e652e566`，
  DLL `851d98faeaf0ed93`（含 DeathAnimTime）。
- **与 M1 黑剪影事故的区别**：本次不含 AnimationTree/AnimationPlayer（M1 事故嫌疑组件全部缺席），
  结构复杂度大幅降低；仍属灰度验证——**待用户实机确认**。若再现黑剪影：恢复纯静态 tscn 重发布即可回滚。

## 四、交互动画挂点全量审计（2026-12-11 晚，基于反编译源码）

`NCreatureVisuals._Ready()`（L252-274）确认可选节点契约：`%PhobiaModeVisuals`/%FormVfx/`%OrbPos`/`%TalkPos` 缺省均有安全回退（OrbPos 缺省→IntentPosition，TalkPos 缺省→null+气泡按 hitbox 偏移，PhobiaMode 仅怪物用）。

| 交互/动画挂点 | 触发方式 | 现状 | 判定 |
|---|---|---|---|
| idle 循环 | 状态机初始态 | 静态单帧 | **M1/M2 计划内** |
| attack/cast/hit/die/revive | `SetAnimationTrigger` → BaseLib 转发 | no-op | **M1/M3 计划内** |
| PowerUp（部分卡/遗物触发） | 同上，尝试 `PowerUp`/`powerup` 名 | no-op，安全 | 可选：状态机加 PowerUp 状态（可复用 cast clip） |
| 低血量 low_health_loop | Spine animator 内部 `IsLowHealth` 条件切换，**不走 SetAnimationTrigger** | 无表现，不崩溃 | BaseLib 转发覆盖不到；要做需自写监听 patch，**暂不建议** |
| Relaxed | 全代码库无触发点（死功能） | — | 忽略 |
| 意图图标、受击 VFX、hover 提示、点击 Bounds | 游戏通用系统 | 已工作 | 无需素材 |
| 对话/思考气泡锚点 `%TalkPos` | `NSpeechBubbleVfx`/`NThoughtBubbleVfx`（TalkCmd/ThinkCmd） | 缺省回退 hitbox 偏移，不崩 | 可选：加 `%TalkPos` Marker2D 在头顶，气泡位置更准 |
| OrbPos | 充能球角色专用 | 回退 IntentPosition | 本角色无充能球机制，不需要 |
| PhobiaModeVisuals | 怪物专用 | — | 不需要 |
| FormVfx（形态卡 VFX 挂点） | 游戏通用 | 已有 `%FormVfx` | 已覆盖 |
| 篝火/商店 idle 微动 | 场景内 AnimationPlayer（`TransferAndCreateNodes` 保留子节点） | 静态帧已接入 | 可选增强，在篝火实测（待办 11）之后再做 |
| 选人图标/地图标记/头像 | 游戏本身静态 PNG | 已覆盖/占位正常 | 无动画槽，不需要 |
| 选人转场、卡牌拖尾 | silent 占位 | 运行正常 | 上轮已复核，待用户确认需求 |
| 猜拳手势 | 游戏只做贴图切换，无过渡动画 | 已发布待实测 | 无额外动画槽 |

**结论**：必做的就是 ANIM_PLAN 主线的战斗四件套（idle/attack/hit/die）+ revive；真正值得考虑的可选项只有三个——①PowerUp 状态（低成本，复用 cast）②`%TalkPos` 锚点（一行节点）③篝火/商店 idle 微动（等实测后）。低血量姿态需额外 patch，性价比低，暂缓。

## 五、风险清单

- 抠像边缘（白发浅色系）质量不达标 → 换深色背景重生成再抠。
- 帧间抖动 → 精灵闪烁；需筛帧或光流稳定，宁可减帧数。
- 多轮生成角色外观漂移 → 尽量一次生成一段内选够所有帧；外观以定稿 PNG 为准校验。
- PCK 体积增长 → 图集压缩，控制帧数上限。
- AnimationTree 状态机初始自启与游戏 `NCreatureVisualsFactory` 场景转换的时序 → **需实机验证**（M1 验证项）。
- 动画名大小写：BaseLib 同时尝试原名与小写，命名统一用 `idle/attack/hit/cast/die` 即可全部命中。
