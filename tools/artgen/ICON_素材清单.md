# 露弥娅图标素材清单（供 Gemini 生成提示词用）

> 本文件是**数据源**，供「提示词生成会话」读取。
> 所有 slug、中文名、机制效果、风味文案均从工程与说明书**实测导出**，可直接使用。
>
> 配套执行指南：`ICON_多会话操作指南.md`
> 生图阶段请勿修改本文件中的 slug。

---

## 0. 全局美术规范（所有图标共用）

### 0.1 角色与世界观

**露弥娅（Lumia）**，自称「灵隙侦探」。穿梭人界与灵界的古灵精怪少女侦探，
主业调查灵异事件。因年少跳脱少有人光顾。

核心视觉符号：
- 黄铜**双面怀表**（一面停摆表盘，一面灵界符文）
- 发光**放大镜**
- **手杖**、风衣短披肩、侦探帽 + 符纸丝带
- 漂浮的**小念灵**（半透明，可爱）
- 两种资源：**【线索】**（暖橙 `#e79b73`）、**【灵能】**（浅蓝 `#91c6dc`）

### 0.2 风格锚点

```
gothic detective mystery blended with eastern occult folklore,
deep indigo and warm gold contrasting palette,
cel shading with painterly depth, soft rim light,
subtle film grain, crisp clean lineart, vibrant lighting
```

### 0.3 图标通用底座（每个图标都要拼）

```
masterpiece, best quality, 2D game icon, centered composition,
clean silhouette, readable at small size, thick outlines,
flat shading, simple background, no text, no watermark, no frame,
```

### 0.4 图标特殊要求

- **必须小尺寸可读**：能力图标最终只有 64×64，细节会糊成一团
- **统一视角**：正面或 3/4 侧视，不要混用
- **统一光源**：左上打光
- **背景**：纯色或极简，不要复杂场景（图标不是卡图）
- **不要人物**：图标是物件/符号，不画露弥娅本人

### 0.5 通用反向提示词

```
lowres, bad anatomy, blurry, watermark, text, signature, UI frame,
realistic photo, 3d render, complex background, multiple objects,
cluttered composition, tiny details
```

---

## 1. 批次 A：资源图标（2 个）★ 最高优先级

这两个是**战斗界面常驻显示**的资源计数图标，显示在能量球旁边。

| slug | 中文名 | 颜色 | 机制含义 |
|---|---|---|---|
| `resource_clue` | 线索 | `#e79b73` 暖橙 | 调查获得的证据数量，达到 6 点自动进入【明察】 |
| `resource_spirit` | 灵能 | `#91c6dc` 浅蓝 | 灵界能量，用于触发【灵术】 |

### 设计要点

**线索（resource_clue）**
- 核心意象：放大镜 / 指纹 / 卷宗 / 发光线索丝
- 建议：一枚**发光的放大镜**，镜片内有暖橙色的线索光点
- 必须与暖橙主色协调

**灵能（resource_spirit）**
- 核心意象：幽灵火焰 / 灵体 / 幽蓝光点 / 符纸
- 建议：一团**幽蓝色的小灵焰**，带微弱半透明感
- 必须与浅蓝主色协调

### 输出规格

```
images/charui/resource_clue.png     128×128
images/charui/resource_spirit.png   128×128
```

> 这两个需要**改 2 行代码**（见执行指南第 5 节）。

---

## 2. 批次 B：遗物图标（14 个）

### 2.1 完整清单

| # | slug | 中文名 | 稀有度 | 效果 | 风味文案（视觉线索来源） |
|---|---|---|---|---|---|
| R01 | `double_faced_watch` | 双面怀表 | 初始 | 每场战斗开始获得 2 线索 + 1 灵能 | 表盘背面刻着早已停摆的指针，另一面却总在靠近怪异之物时微微发烫。露弥娅说这是祖传法器，虽然她其实是在跳蚤市场花了三枚铜板淘来的。 |
| R02 | `glow_chalk` | 荧光粉笔 | 普通 | 开战给所有敌人 3 层灵祟 + 1 线索 | 既能勾勒倒下的轮廓，也能在上面多添两笔变成除灵涂鸦。 |
| R03 | `mint_candy` | 薄荷提神糖 | 普通 | 首次随机弃牌时抽 1 张 + 1 灵能 | 露弥娅每次翻箱倒柜把牌扔飞时，总能从口袋深处摸出半颗沾着绒毛的薄荷糖。 |
| R04 | `exorcism_sticker` | 除灵贴纸 | 普通 | 首次获得灵障时额外 +3 层 | 印着Ｑ版小幽灵图案的便利贴，不知道为什么真的能挡住飞刀。 |
| R05 | `cracked_magnifier` | 裂纹放大镜 | 罕见 | 首次进入明察/降灵时各抽 1 张 | 镜片上有一道细细的裂痕，在特定角度下刚好能把人界与灵界拼在同一块玻璃里。 |
| R06 | `yin_yang_fan` | 阴阳折扇 | 罕见 | 消费互生返还时对随机敌人造成 4 伤害 | 左手推理扇风，右手摇扇招鬼，扇骨敲在妖怪脑门上声音格外清脆。 |
| R07 | `spirit_realm_card` | 灵界名片 | 罕见 | 降灵三选一候选 3→4 张，入场灵障 +2 | 烫金纸面上印着「急事请烧两炷香，加急请直接往空中丢硬币」。 |
| R08 | `scales_of_truth` | 真理天平 | 稀有 | 明察门槛 6→5；明察期间攻击 +3 | 一端称量不在场证明，一端称量灵压，但露弥娅经常用它来称布丁的分量。 |
| R09 | `night_parade_lantern` | 百鬼夜行灯 | 稀有 | 回合结束：未进降灵得 2 灵能，进过得 3 灵障 | 提灯一亮，就算主人不喊口令，跟在身后的小灵体们也会自觉排好队伍。 |
| R10 | `awakened_watch` | 双面怀表·觉醒 | Boss | 替换 R01。开战 4 线索 + 3 灵能；奇偶回合各给 1 | 表盘彻底裂开又重新拼合，两根指针终于顺着同一条夹缝一起转动。 |
| R11 | `detective_badge` | 神探徽章 | Boss | 每回合 +1 能量；明察门槛 +2 | 亮晶晶的铜质徽章，戴上以后干劲十足，就是老想把案子查得太精细反而拖慢脚步。 |
| R12 | `all_weather_warrant` | 全天候搜查证 | Boss | 进明察抽 2 张；进降灵得 4 灵障 + 1 能量 | 无视管辖范围的万能通行证，不管活人还是地缚灵都得乖乖配合盘问。 |
| R13 | `spare_inkwell` | 备用墨水瓶 | 商店 | 手牌上限 +2；前 2 次随机弃牌改为手动选 | 只要把墨水瓶盖子拧紧，露弥娅至少在前三分钟里能保持绝对专业。 |
| R14 | `special_teapot` | 特制红茶壶 | 商店 | 开战 6 灵障；胜利时若灵障 ≥10 回 4 血 | 侦探在收工前总要喝口热茶，前提是护身符没被怪物全拍碎。 |

### 2.2 视觉设计要点

- **R01 / R10 是一对**：必须能看出「同一件物品的普通版 vs 觉醒版」。
  R10 应更华丽、有裂纹重组感、光效更强。
- **稀有度要有视觉层级**：
  - 初始/普通：朴素、日常小物
  - 罕见：有灵力光效
  - 稀有：精致、有明显魔法感
  - Boss：华丽、有威严感
  - 商店：实用感、商品感
- **统一载体**：建议都做成「物件特写」，不要人物手持
- **材质感**：黄铜、玻璃、纸张、布料的区分要清晰

### 2.3 输出规格

```
images/relics/<slug>.png            94×94
images/relics/<slug>_outline.png    94×94   （白剪影，脚本自动生成）
images/relics/big/<slug>.png        94×94
```

---

## 3. 批次 C：能力/状态图标（27 个）

### 3.1 完整清单（slug ↔ 中文名已核对）

| slug | 中文名 | 机制含义 | 视觉建议 |
|---|---|---|---|
| `haunting_power` | **灵祟** | 核心状态：被灵体缠身，可被引爆 | 缠绕的怨灵/鬼火，紫黑色，必辨识度极高 |
| `insight_power` | **明察** | 核心姿态：看穿真相，攻击无视格挡 | 睁开的眼睛/放大镜聚焦光，暖橙金色 |
| `seance_power` | **降灵** | 核心姿态：与灵界连通，灵术增强 | 幽蓝灵体光环/门扉，浅蓝色 |
| `spirit_barrier_power` | **灵障** | 核心防御：护盾层数 | 符纸屏障/半透明护罩，青白色 |
| `case_files_power` | 通宵档案 | 进入明察时给格挡与抽牌 | 堆叠的档案夹/卷宗 |
| `ghost_story_column_power` | 怪谈专栏 | 进入姿态时触发 | 报纸专栏/羽毛笔 |
| `perfect_recreation_power` | 完美重现 | 推演额外效果 | 倒带符号/时之沙漏 |
| `spirit_detective_agency_power` | 灵界侦探社 | 每回合给线索灵能，触发给灵障 | 侦探社招牌/门牌 |
| `spirit_replay_power` | 重放 | 攻击额外打出一次 | 循环箭头/双影 |
| `logic_loop_power` | 逻辑闭环 | 下张攻击额外打出 | 闭合的推理环 |
| `dual_nature_power` | 表里双生 | 允许双姿态共存 | 黑白分裂太极 |
| `dual_world_echo_power` | 双界回响 | 抽牌触发 | 两个世界的回声波纹 |
| `barrier_counter_power` | 灵障反击 | 灵障抵消伤害时反击 | 破碎护盾 + 反击箭头 |
| `bitter_coffee_power` | 苦咖啡提神 | 能量相关 | 冒热气的咖啡杯 |
| `clumsy_assistant_power` | 迷糊助手 | 辅助效果 | 手忙脚乱的小念灵 |
| `detectives_whim_power` | 神探的奇思妙想 | 随机效果 | 问号/灵感灯泡 |
| `footprint_tracing_power` | 足迹拓印 | 追踪相关 | 发光脚印 |
| `haunting_shadow_power` | 祟影随行 | 灵祟连锁 | 跟随的影子 |
| `immortal_spirit_domain_power` | 不灭灵域 | 领域效果 | 结界/领域光环 |
| `medium_constitution_power` | 通灵体质 | 体质加成 | 灵体化的人形轮廓 |
| `medium_marathon_power` | 通灵马拉松 | 持续增益 | 奔跑的灵体/接力 |
| `all_spirits_return_power` | 万灵归宗 | 大招效果 | 汇聚的万千灵体 |
| `agency_strength_power` | 临时力量 | 属性增益（内部类） | 拳头 + 灵光 |
| `exorcist_blow_strength_power` | 临时力量 | 属性增益（内部类） | 拳头 + 灵光 |
| `paper_talisman_dexterity_power` | 临时敏捷 | 属性增益（内部类） | 符纸 + 轻灵 |
| `shikigami_guard_power` | 式神护法 | 守护效果 | 式神/纸人守卫 |
| `temporary_strength_down_power` | 力量下降 | 减益（内部类） | 破碎的拳头/向下箭头 |

### 3.2 视觉设计要点

**四个核心状态必须最高优先级设计**（玩家全程可见）：

| 状态 | 主色 | 必须一眼认出 |
|---|---|---|
| 灵祟 | 紫黑 | 被缠身/诅咒感 |
| 明察 | 暖橙金 | 洞察/看穿 |
| 降灵 | 浅蓝 | 通灵/另一世界 |
| 灵障 | 青白 | 护盾/防护 |

其余 23 个是能力牌附属状态，可复用对应能力牌卡图的**核心元素特写**，
保持与卡图一致，降低玩家认知成本。

**属性增减益类**（`*_strength_power`、`*_dexterity_power`、`temporary_strength_down_power`）
建议用统一模板 + 不同颜色/箭头方向，便于快速识别。

### 3.3 输出规格

```
images/powers/<slug>.png        64×64
images/powers/big/<slug>.png    64×64（或更高）
```

> ⚠️ 64×64 极小，务必**只保留一个主形体**，不要堆细节。

---

## 4. 批次 D：药水图标（4 个）

| slug | 中文名 | 稀有度 | 效果 | 风味文案 |
|---|---|---|---|---|
| `clue_revealing_water` | 线索显影水 | 普通 | 获得 4 线索 + 抽 1 张 | 闻起来像柠檬汽水，泼在空气里能让看不见的脚印亮得像霓虹灯。 |
| `concentrated_spirit_dew` | 浓缩灵能露 | 普通 | 获得 5 灵能 + 5 层灵障 | 喝完以后头发会噼里啪啦地往天上飘，小幽灵们最喜欢凑近吸一口。 |
| `seance_incense_pill` | 降灵香丸 | 罕见 | 立即进入降灵 | 咬碎了有点辣嗓子，但能一秒把幽界专线直接拉满格。 |
| `truth_elixir` | 真相秘药 | 稀有 | 解除姿态互斥，同时进入明察与降灵 | 「表与里的味道混在一起是什么味？大概是跳跳糖配薄荷茶吧！」 |

### 设计要点

- 统一为**玻璃瓶/药丸**的物件特写
- 液体颜色要与效果对应：
  - 线索 → 淡黄柠檬色
  - 灵能 → 幽蓝发光
  - 降灵 → 紫烟
  - 真相 → 金色 + 紫，最华丽（稀有）
- 稀有度越高，瓶身越华丽、装饰越多

### 输出规格

```
images/potions/<slug>.png           256×256
images/potions/outline/<slug>.png   256×256（白剪影，脚本生成）
```

---

## 5. 批次 E：6 张 Token 卡图

这 6 张是选择界面的选项牌，属于《灵光一闪》《急转直下》《等价交换》三张卡。

| slug | 中文名 | 说明 |
|---|---|---|
| `bright_idea_clue_option` | 线索 | 选择「获得线索」 |
| `bright_idea_spirit_option` | 灵能 | 选择「获得灵能」 |
| `sudden_turn_clue_option` | 线索 → 灵能 | 将线索转化为灵能 |
| `sudden_turn_spirit_option` | 灵能 → 线索 | 将灵能转化为线索 |
| `equivalent_exchange_barrier_option` | 灵障 → 灵能 | 将灵障转化为灵能 |
| `equivalent_exchange_spirit_option` | 灵能 → 灵障 | 将灵能转化为灵障 |

### 设计要点

Token 牌在**选择界面是大尺寸显示**的，是玩家做决策时的唯一视觉依据。
建议用**简洁的符号化构图**：

- 只画资源图标 + 转化箭头（如「橙色放大镜 → 蓝色灵焰」）
- 与批次 A 的资源图标**保持完全一致**的造型语言
- 不要画人物，不要复杂场景

### 输出规格

```
images/card_portraits/<slug>.png        250×190
images/card_portraits/big/<slug>.png    1000×760
```

---

## 6. 批次 F：事件配图（5 个）

| slug | 中文名 | 场景描述 |
|---|---|---|
| `mycharacter-lost_and_found_box` | 墙缝里的失物招领箱 | 走廊砖墙夹缝里卡着贴满封条的铁皮箱，箱盖不停发出咔哒声，缝隙里透出微光 |
| `mycharacter-headless_knight_case` | 无头骑士的假案委托 | 楼梯口，一名捧着空头盔的幽灵骑士，脖颈上有灰尘 |
| `mycharacter-midnight_dessert_stall` | 幽界深夜甜品摊 | 人界与灵界交叠的雾气里，小布棚，两个戴厨师帽的半透明小念灵翻烤发光焦糖布丁 |
| `mycharacter-notary_typo_docket` | 灵界公证处的错字卷宗 | 高塔转角，橡木办公桌 + 绿色银行台灯，戴老花镜的透明书记官对着一叠冒烟案卷发愁 |
| `mycharacter-midnight_pawnshop` | 裂隙当铺的午夜典当 | 雾气里虚掩的木门，写着「只收奇闻，不收铜板」，柜台后猫妖掌柜用天平称量发光的记忆 |

### 设计要点

- 事件图是**竖版大图**，可以有完整场景与氛围
- 允许出现露弥娅（可用人物锚点）
- 氛围偏「哥特侦探 + 东方灵异」，与整体一致

### 输出规格

```
images/events/<slug>.png    512×512 或更大正方形
```

> ⚠️ 事件图路径规则与图标不同，需先验证（见执行指南第 10 节）。

---

## 7. 提示词生成会话的工作要求

### 7.1 ⚠️ 最重要：必须写入文件

**两个会话之间没有共享记忆。** 提示词会话如果不把结果写成文件，
生图会话就拿不到，整条链会断掉。

提示词会话**必须**把结果保存到：

```
D:\STS2Mods\MyCharacter\tools\artgen\prompts\<批次>.json
```

例如批次 B 保存为：

```
D:\STS2Mods\MyCharacter\tools\artgen\prompts\B.json
```

批次命名：`A.json` / `B.json` / `C.json` / `D.json` / `E.json` / `F.json`

> 如果 Gemini 无法直接写文件，就把 JSON 完整贴在对话里，
> 由你复制保存到上述路径。**但一定要落到磁盘**，否则下一段读不到。

### 7.2 JSON 格式

```json
{
  "batch": "B",
  "generated_at": "2026-12-08T22:00:00+08:00",
  "items": [
    {
      "slug": "double_faced_watch",
      "name": "双面怀表",
      "positive": "<完整正向提示词>",
      "negative": "<反向提示词>",
      "notes": "为何这样设计"
    }
  ]
}
```

### 7.3 约束

1. **slug 必须逐字照抄本文件**，不得改写
2. 每个 `positive` 必须包含：
   - 该图标的具体视觉描述
   - 第 0.3 节的**图标通用底座**
   - 第 0.2 节的**风格锚点**（可精简）
3. 每个 `negative` 使用第 0.5 节通用反向词 + 必要的针对性补充
4. **不要**在图标提示词里加入露弥娅的人物外观锚点（图标不画人）
5. 批次 F 事件图**可以**加人物锚点
6. 输出**只含 JSON**，不要额外解释文字，便于脚本直接读取

### 7.4 验收提示词会话的产出

生成完 `prompts/B.json` 后，检查：

```powershell
cd D:\STS2Mods\MyCharacter\tools\artgen
$env:PYTHONIOENCODING='utf-8'   # 避免控制台中文乱码
$py = 'D:\软件\dsh-data\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe'
& $py .\gen_icons.py B --dry-run
```

`--dry-run` 会列出将生成的 slug 与目标路径，**不调用 API**。
条目数应与本文件该批次的数量一致（A=2、B=14、C=27、D=4、E=6、F=5）。

> ⚠️ **文件编码**：脚本按 `utf-8-sig` 读取，兼容 BOM。
> 如果你用 PowerShell `Set-Content -Encoding UTF8` 保存，
> 会写入 BOM —— 脚本已能正确处理，不必额外转换。

---

## 8. 生图阶段的接口约定

### 8.1 输入

```
tools/artgen/prompts/<批次>.json     ← 提示词会话的产出（已就绪：A-F 六个文件）
```

### 8.2 ★ 预览 → 挑选 → 采用（推荐流程）

**不会直接写进游戏目录**，先生成到预览区，由人挑选后再采用。

**第 1 步：生成候选（不碰游戏目录）**

```powershell
cd D:\STS2Mods\MyCharacter\tools\artgen
$env:PYTHONIOENCODING='utf-8'
$py = 'D:\软件\dsh-data\dsh-runtimes\dsh-primary-runtime\dependencies\python\python.exe'

# 每个 slug 生成 3 张候选，全部放在 art/preview/<批次>/
& $py .\gen_icons.py B --preview --candidates 3
```

产出：

```
art/preview/B/
├── _contact_sheet.png          ← 联系表，一张图看完全部候选
├── double_faced_watch_1.png
├── double_faced_watch_2.png
├── double_faced_watch_3.png
├── glow_chalk_1.png
└── ...
```

**第 2 步：过目**

先看 `_contact_sheet.png`（每行一个 slug，每列一张候选，缩略图并排）。
看中某张后，再看对应的原尺寸大图确认细节。

**第 3 步：采用**

```powershell
# 全部采用（用每组的第 1 张）
& $py .\gen_icons.py B --accept all

# 只采用部分（先手动删掉不想要的候选，或指定 slug）
& $py .\gen_icons.py B --accept double_faced_watch,glow_chalk
```

> **想采用第 2/3 张候选怎么办？**
> 把选中的那张改名成 `<slug>_1.png`（覆盖原来的 `_1`），再 `--accept`。
> `--accept` 总是取每组的第一张（`_1`）。
>
> 例：想用 `glow_chalk_2.png` →
> ```powershell
> Copy-Item art\preview\B\glow_chalk_2.png art\preview\B\glow_chalk_1.png -Force
> & $py .\gen_icons.py B --accept glow_chalk
> ```

**第 4 步：重画不满意的**

```powershell
# 只重画指定 slug，其他不动
& $py .\gen_icons.py B --preview --only glow_chalk,special_teapot --force --candidates 3
```

### 8.3 直接生成（跳过预览，不推荐）

```powershell
$key = Read-Host 'StarryAPI key' -AsSecureString
$env:RELAY_API_KEY = [System.Net.NetworkCredential]::new('', $key).Password
& $py .\gen_icons.py B
Remove-Item Env:\RELAY_API_KEY
```

这会直接写进 `images/`，没有挑选机会。**只有在你完全信任提示词时才用。**

### 8.4 批次参数对照

| 批次 | 输出目录 | 尺寸 | 轮廓图 | 数量 |
|---|---|---|---|---|
| A | `images/charui/` | 128×128 | 否 | 2 |
| B | `images/relics/` + `big/` | 94×94 | ✅ `_outline.png` | 14 |
| C | `images/powers/` + `big/` | 64×64 | 否 | 27 |
| D | `images/potions/` + `outline/` | 256×256 | ✅ | 4 |
| E | `images/card_portraits/` + `big/` | 250×190 / 1000×760 | 否 | 6 |
| F | `images/events/` | 512×512 | 否 | 5 |

### 8.5 完成后

1. 全部批次采用完后统一 `dotnet publish` 一次（不要多个会话同时发布）
2. 校验 PCK 头部 `GDPC`
3. 查 `godot.log` 确认无 fallback 路径警告

> 生图会话**不要**改本文件、不要改 `cards.json`、不要改 C# 代码
> （唯一例外：批次 A 需要改 `ClueResource.cs` / `SpiritResource.cs` 各一行）。

---

## 9. 优先级建议

| 顺序 | 批次 | 理由 |
|---|---|---|
| 1 | **A** 资源图标 | 战斗常驻显示，你已指出要改 |
| 2 | **C** 能力图标 | 27 个共用一张图，战斗可读性最差 |
| 3 | **B** 遗物图标 | 14 个共用一张图 |
| 4 | **E** Token 卡图 | 刚修好的功能，界面是空图 |
| 5 | **D** 药水图标 | 数量少 |
| 6 | **F** 事件配图 | 需先验证路径 |
