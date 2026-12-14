# ★ 主任务：角色本体资源

> 状态：`PlaceholderID = "silent"` **已生效并发布**（女性占位）。
> 已覆盖：`CustomIcon`、`CustomIconTexturePath`、`CustomCharacterSelectIconPath`、
> `CustomCharacterSelectLockedIconPath`、`CustomMapMarkerPath`、`CustomCharacterSelectBg`、
> `CustomIconOutlineTexturePath`、4× `CustomArm*TexturePath`（后 6 项为 2026-12-10 新接入，**待游戏实测**）。

完整清单与路径方案见 `tools/artgen/CHARACTER_ASSETS_角色本体资源清单.md`
（⚠️ 该文档约 9.5k token，**按章节用 `Select-String` 取，不要整份读**）。

## 未覆盖的资源

状态定义：**文件存在不等于资源完成**。只有素材已落盘、已接入代码/场景、随 PCK 发布并经游戏实测，才算完成。
下表仅记录本轮目录和源码静态核验结果，**未构建、未运行游戏**。

| 项目 | 类型 | 难度 | 素材 | 接入 | 发布/实测 | 说明 |
|---|---|---|---|---|---|---|
| `CustomIconOutlineTexturePath` | PNG | ★ | ✅ 已选定 | ✅ 2026-12-10 已覆盖 | ✅ **游戏实测通过**（顶栏轮廓已换自定义） | BaseLib `IconOutlineTexturePath` 补丁链生效 |
| 4× `CustomArm*TexturePath` | PNG | ★ | ✅ 已选定 | ✅ 2026-12-10 已覆盖 | ⏳ 待多人实测 | 单人局**原版就不渲染**（手势仅出现在多人宝藏房投票/猜拳）。单人调试补丁方案已试过并撤销（Harmony Postfix 参数注入失败，见 `docs/API.md`）。**多人实测要点**：与队友投票同一遗物触发猜拳动画；本地双人可双开游戏 + 控制台 `multiplayer test`（ENet 127.0.0.1:33771） |
| 5× 音效 | FMOD 事件 | ★★ | 未核验 | 未核验 | 未执行 | 选人/攻击/施法/死亡/转场。2026-12-11 复核：`PlaceholderCharacterModel` 让 `CharacterSelectSfx`/`CustomAttackSfx`/`CustomCastSfx`/`CustomDeathSfx`/`CharacterTransitionSfx` 全部走 silent FMOD 事件占位，无崩溃风险；需音频工程 |
| `CustomCharacterSelectTransitionPath` | `.tres` | ★★★ | 2026-12-11 复核：mod 内无转场材质 | ❌ 未 override | 占位 = `res://materials/transitions/silent_transition_mat.tres`（继承 `PlaceholderCharacterModel`，运行正常） | 确认需求后需自建 ShaderMaterial `.tres` + override |
| `CustomTrailPath` | `.tscn` | ★★★ | 2026-12-11 复核：mod 内无拖尾素材 | ❌ 未 override | 占位 = silent 的 `card_trail_silent` 场景（运行正常） | 确认需求后需自建 `.tscn` + override |
| `CustomEnergyCounterPath` | `.tscn` | ★★★★ | 2026-12-11 复核：charui 的 `big_energy.png`/`text_energy.png` **未被任何代码引用**（死素材，仅随 PCK 打包） | ❌ 未 override | 占位 = `res://scenes/combat/energy_counters/silent_energy_counter.tscn`（继承 `PlaceholderCharacterModel`；BaseLib `EnergyCounterPath` prefix 短路原版 getter，不会按本 mod ID 拼不存在路径；战斗已实测无异常） | 确认需求后自建 NEnergyCounter 场景（BaseLib `RegisterSceneForConversion<NEnergyCounter>` 自动转换）+ override，charui 两张 PNG 可作素材 |
| `CustomRestSiteAnimPath` | `.tscn` + PNG | ★★★★ | ✅ `lumia_rest_site.png`（透明坐姿） | ✅ `rest_site_lumia.tscn` / `MyCharacter.cs` override | ✅ 已发布；⏳ 待游戏实测 | BaseLib Sprite2D 自动转换；篝火背景自带木头座位 |
| `CustomMerchantAnimPath` | `.tscn` + PNG | ★★★★ | ✅ 第二批候选 2：`lumia_merchant.png`（透明站姿） | ✅ `merchant_lumia.tscn` / `MyCharacter.cs` override | ✅ 已发布；⏳ 待实机截图复核 | BaseLib Node2D 场景自动转换为 NMerchantCharacter；按原版容器锚点估算，Sprite2D 比例 0.30、脚底落在 y≈766 |
| `CustomIconPath` | `.tscn` | ★★★★ | 2026-12-11 复核：**无需实现** | 不需要 | 不需要 | BaseLib `Icon` prefix 中 `CustomIcon`（本 mod 已 override，返回 TextureRect Control）非空即短路，游戏 `CharacterModel.Icon` 直接消费 `CustomIcon`；`CustomIconPath` 只出现在 `AssetPaths` 预加载清单（指向 silent_icon 场景），永远不会被实例化显示 |
| `CustomVisualPath` | **`.tscn` 场景** | ★★★★★ | ✅ 用户选定第四轮候选 1；定稿纹理 `images/creature_visuals/lumia_combat_side_right.png`，源像素保留并加透明边距 | ✅ `scenes/creature_visuals/mycharacter.tscn` + `MyCharacter.cs` override | ✅ 最新 `scale=0.21` PCK 已部署；ResourceLoader 验证通过。用户实测 `scale=0.1889` 版约 275px 高、头脚完整、hover 显示角色名；`0.21` 是应用户要求再次微调的版本，尚无游戏截图，由用户自行验证。意图位置与通用受击 VFX 也待用户触发确认 | 当前已部署 `scale=0.21`、offset Y `-156.1`；Bounds / IntentPos / CenterPos 保持原值。靴底按透明边界计算对齐根节点原点。`scale=0.1889` 版用户曾实测约 275px 高；`0.21` 版由用户负责实机检查。原版比较来自用户同分辨率截图估算，非 Silent Spine bounds 精确值。当前静态单帧不含受击姿势动画。 |

> 2026-12-09 清理核验：仅确认 PNG 文件存在及 `MyCharacterCode/Character/MyCharacter.cs` 未覆盖头像轮廓、手势属性；没有改动任何资源或代码。

## 关键事实（已核实）

- **`CustomVisualPath` 是 `.tscn` 场景，不是 PNG**：
  `SceneHelper.GetScenePath("creature_visuals/" + PlaceholderID)`。
  战斗立绘是**分部件 + 骨骼动画**，不是静态图。
- **`.tscn` 能进 PCK**：`export_presets.cfg` 里 `export_filter="all_resources"`
  → 所有可导入资源都打包。**打包层面没有障碍**，剩下是「谁来做场景」。
- 原版可选角色：`Ironclad` `Silent` `Defect` `Regent` `Necrobinder` `Deprived` `Fool`。
  **`Silent` 是女性**，当前占位就是它。
- 立绘提示词素材在 `tools/artgen/character.json` 的 `anchor` / `manual_anchor`
  字段（白毛异色瞳、侦探帽等锚点）。**提示词策略：按需挑 2~3 个锚点，不要全量堆。**

## creature_visuals 场景合同（2026-12-10 已核实，组装场景前必读）

加载链路：`CharacterModel.CreateVisuals()` → `VisualsPath`（BaseLib 补丁重定向到 `CustomVisualPath`）
→ `PreloadManager.Cache.GetScene(路径).Instantiate<NCreatureVisuals>()`。
参照样本 `silent.tscn` 已提取到 `_pck_out/scenes/creature_visuals/silent.tscn`（工具 `tools/extract_visuals.gd`，
用法见文件头注释；项目 Python 损坏，`pck_extract.py` 不可用）。

**根节点**：Node2D，挂游戏脚本 `res://src/Core/Nodes/Combat/NCreatureVisuals.cs`
（C# 脚本按 `[ScriptPath]` 特性解析，mod PCK 里可直接引用；BaseLib 的场景自动转换只是兜底，
根类型已对时跳过）。**必需节点**（`unique_name_in_owner = true`，缺一必崩）：

| 节点 | 类型 | silent 参考值 | 用途 |
|---|---|---|---|
| `%Visuals` | Node2D（原版 SpineSprite） | pos(16,-21) scale 0.29 | 身体；静态图用 Sprite2D |
| `%Bounds` | Control | offset(-122,-244)~(122,0)，mouse_filter=2 | 点击/悬停区，**原点=脚底中心** |
| `%IntentPos` | Marker2D | (0,-302) | 意图图标位置 |
| `%CenterPos` | Marker2D | (0,-146) | 受击 VFX 生成点 |
| `%FormVfx` | Control（可选） | 原点 | 形态卡 VFX 挂点，建议保留 |

**静态图路线的运行行为已核实**（2026-12-11 补充游戏侧入口细节）：`NCreatureVisuals` 只有识别到 SpineSprite 才创建 Spine 控制器，`NCreature._Ready()` 也只在存在控制器时调用 `GenerateAnimator`。`SetAnimationTrigger`（入口 `CreatureCmd.TriggerAnim`，触发名 Attack/Cast/PowerUp/Hit/Dead 等）对空 animator 使用空值安全调用，因此不会因缺少骨骼动画而崩溃。

- **音效**：玩家的攻击/施法/蓄力音效（`SfxCmd.Play(character.AttackSfx/CastSfx/PowerUpSfx)`）在 `TriggerAnim` 中位于 Spine 检查之外，静态路线也会播放（当前为 silent 占位 FMOD 事件）；死亡音效在 `StartDeathAnim` 的 `if (_spineAnimator != null)` 分支内，静态路线不播。
- **死亡**：静态路线不播 Dead 姿态、无死亡音效，但 `AnimDie` 淡出仍执行。**复活**：无 animator 时玩家走 `AnimTempRevive` 临时表现，可用。
- **受击**：`Hit` 触发为 no-op；`IsPlayingHurtAnimation`/`IsPlayingIdleAnimation` 为 Spine-only 检查，静态路线恒 false，不影响战斗流程。

**场景内动画可行性（2026-12-11 已核实，晚间更新）**：BaseLib `NodeFactory.TransferAndCreateNodes` 保留源场景全部子节点，`mycharacter.tscn` 内加动画节点可行且无需 C#。**进一步发现**：BaseLib `CustomAnimationPatch` 已为无 Spine 角色接管 `NCreature.SetAnimationTrigger`——在场景里按优先级 AnimationTree(仅状态机)→AnimationPlayer→AnimatedSprite2D 搜节点并按名播放（Hit→`Hit/Hurt/hit/hurt`，Dead→`Dead/Die/dead/die`，其他→原名+小写）；死亡等待时长 = `DeathAnimTime`（可在 MyCharacter.cs override，≤5s）；复活先试 `revive/Revive`。**无需自己写 Harmony patch**。推荐场景内用 `AnimationPlayer + AnimationTree(AnimationNodeStateMachine)`：动作状态播完自动回 `idle`，解决 AnimatedSprite2D"播完停在最后一帧"的问题。完整分析与图生视频素材流水线见 `docs/ANIM_PLAN.md`。动画幅度应按实际显示比例检查后再定。

角色视觉基准（照 silent）：身高约 244 场景单位、宽约 244，脚底在原点。
新验收通过的透明静态战斗 PNG 按此比例摆进 `%Visuals`（Sprite2D offset 让脚底贴原点）。不得复用旧候选、Tripo 输出、商店或篝火 PNG。

## 三条路线（A 已完成；B 静态立绘待生成与验收）

**A：快速可玩（已完成）**
```csharp
public override string PlaceholderID => "silent";
```
→ 立绘/音效/动画/选人背景全部变女性占位。

**B：静态立绘（当前主线，待新素材）**
从全新来源生成全身透明立绘并验收 → 创建**单张精灵**的 `creature_visuals` 场景（无骨骼）。idle 微动仅在基础静态立绘进游戏验证后再评估。

**C：完全原创（高成本）**
骨骼动画 + FMOD 音效 + 专属 UI 场景。需要美术/动画/音频三个专业方向。

## 待验证

1. ~~`PlaceholderID = "silent"` 是否正常加载~~ → ✅ 已确认生效。
2. ~~原版 `creature_visuals` 场景结构~~ → ✅ 已查明并提取样本（见上方「场景合同」）。
3. FMOD 事件能否仅靠 mod 覆盖（可能受音频 bank 限制）。
