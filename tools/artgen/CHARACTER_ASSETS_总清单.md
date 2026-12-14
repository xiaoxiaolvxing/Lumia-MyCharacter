# 角色本体资源总清单（2026-12-11 更新版）

> 取代 `CHARACTER_ASSETS_角色本体资源清单.md` 的进度部分。
> 本清单 = 2026-12-11 的历史状态记录；角色本体当前状态以用户修订稿 `CHARACTER_ASSETS_总清单_修订稿.md` 及 `docs/ASSETS.md` 为准。
> 注意：下方原 B1 Tripo/绿幕视频流程已废弃；不得将缺失的 `lumia_visual_3.png`、旧 B 方案图稿/视频流程或旧处理脚本当作战斗立绘输入。

---

## A. 已完成 ✅（不用再碰）

| 项目 | 承载方式 | 素材 | 备注 |
|---|---|---|---|
| 顶栏头像纹理 | `CustomIconTexturePath` | `charui/character_icon_char_name.png` | |
| 顶栏头像描边 | `CustomIconOutlineTexturePath` | `charui/character_icon_char_name_outline.png` | 清单旧版说没做，实际已做 |
| 选人立绘（普通/锁定） | 2 个 override | `char_select_char_name*.png` | |
| 地图标记 | `CustomMapMarkerPath` | `map_marker_char_name.png` | |
| 选人背景（视频） | `CustomCharacterSelectBg` | `select_bg_video.ogv` + 场景 | 8s 无缝循环 |
| 能量计数器 | `big_energy.png` / `text_energy.png` | 已在 charui | |
| 占位角色 | `PlaceholderID = "silent"` | — | 女性，观感合格 |
| 卡图 / 全部图标 | 90 张 + 遗物/药水/能力 | art/build | 早已完成 |
| 卡牌拖尾 | 未覆盖 | — | 占位即可，低优先 |

## B. 进行中 🔨（当前主任务）

### B1. 战斗立绘 `CustomVisualPath` —— 核心任务
| 子项 | 状态 | 负责 |
|---|---|---|
| 全新战斗静态立绘候选 | ✅ 用户选择第四轮候选 1；源 1024×1536 RGBA | 用户 |
| 定稿 PNG、透明边距和锚点 | ✅ `MyCharacter/images/creature_visuals/lumia_combat_side_right.png`；源图像素原样保留并补透明边距。用户实测 `scale=0.1889` 高约 275px、头脚完整、hover 正常；后按用户反馈先调 `0.20`，再调到最新 `scale=0.21`、Y offset `-156.1` 保持靴底锚点，Bounds 不变；最新倍率由用户负责实测 | AI / 用户验证 |
| `creature_visuals` 静态 Sprite2D 场景 | ✅ `MyCharacter/scenes/creature_visuals/mycharacter.tscn`；BaseLib factory 自动转为 `NCreatureVisuals`，节点及 PCK 加载已验 | AI |
| `MyCharacter.cs` 加 `CustomVisualPath` override | ✅ 已添加并编译 | AI |
| 构建与 PCK 核验 / 游戏实测 | ✅ 最新 `scale=0.21` GDPC PCK 已部署且 ResourceLoader 验证通过；首场战斗实测的是前版 `0.1889`，约 275px、头脚完整、hover 名称出现。用户要求助手不再操作游戏；最新倍率由用户自行验证，意图位置由用户触发确认，受击无姿势动画，仅有通用 VFX | 双方 |

### B2. 战斗动画（攻击/受击/死亡）
历史草案，尚未核实运行时事件入口或实现需求，不作为当前执行方案。静态立绘实机确认后，按权威修订稿第 7 项核实 BaseLib 支持及事件入口，再确定范围。

### B3. 篝火 / 商店
| 子项 | 方案 | 状态 |
|---|---|---|
| `CustomRestSiteAnimPath` | `scenes/rest_site_lumia.tscn` → `lumia_rest_site.png` | ✅ 已接入并发布；待游戏实测坐姿 |
| `CustomMerchantAnimPath` | `scenes/merchant_lumia.tscn` → 第二批候选 2 `lumia_merchant.png` | ✅ 已替换、接入、发布并经游戏截图确认大小和位置 |

## C. 专项状态

### C1. 多人猜拳手势 4 张 —— ✅ **素材修复并已打包**
`MyCharacter.cs` 87-94 行显式引用 `MyCharacter/images/ui/hands/multiplayer_hand_mycharacter-my_character_*.png`（point/rock/paper/scissors）。已将完整版本恢复到实际资源目录：4 张均为 424×1200 RGBA，主体左右留白，底边统一对齐到 y=1108。

已运行 `dotnet publish .\MyCharacter.csproj`；PCK 文件头为 `GDPC`，包内包含 4 个手势资源路径。**待实机确认**：多人模式的 READY/猜拳界面显示及姿势切换。此前“文件不存在”和“内容被裁切”的记录已过期。

### C2. 音效（5 项）
| 项 | 低成本方案 |
|---|---|
| `CharacterSelectSfx` / `CustomAttackSfx` / `CustomCastSfx` / `CustomDeathSfx` / `CharacterTransitionSfx` | `PlaceholderID="silent"` 已借女性音效，**不覆盖就自动用 silent 的**——可以一直不覆盖。等有音频素材再说 |
→ 结论：**不列为待办**，占位已合格。

## D. 当前执行清单

> 权威顺序见 `CHARACTER_ASSETS_总清单_修订稿.md`；只在产物或运行结果经核验后勾选。

1. [x] 补齐多人猜拳手势图并发布到 PCK；多人 READY/猜拳实测仍待完成。
2. [x] 接入篝火立绘、场景及 override 并发布；坐姿/缩放实测仍待完成。
3. [x] 接入商店立绘、场景及 override 并发布；游戏截图已确认大小和位置。
4. [x] 全新来源生成四批候选；采用第四轮候选 1（1024×1536 RGBA、人物整体朝右、含核心道具）。
5. [x] 创建定稿纹理 `MyCharacter/images/creature_visuals/lumia_combat_side_right.png`；增加透明留白，源图区域逐像素保留。
6. [x] 按 `docs/ASSETS.md` 合同创建静态 `creature_visuals` 并添加 `CustomVisualPath` override；BaseLib 自动转换合同已核实。
7. [x] 构建并部署最新 `scale=0.21` 版；PCK 为 `GDPC` 且部署哈希与暂存一致，ResourceLoader 确认贴图、场景和五个唯一节点。该倍率尚未游戏实测；`0.1889` 前版的首场战斗显示约 275px、头脚完整、hover 名称出现。用户要求助手不再操作游戏，由用户自行验证 `0.21`。
8. [ ] 实测篝火坐姿/缩放及多人 READY/猜拳显示和切换。
9. [ ] 静态立绘实机确认后再评估 idle；核实攻击/受击/死亡事件入口及其他资源需求。

> 不得复用旧 B 方案图稿、Tripo 输出、旧视频/绿幕处理假设或商店/篝火 PNG 作为战斗素材。
