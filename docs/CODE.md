# 用户偏好 · 代码结构 · 改卡铁律

## 用户偏好与约束

- **中文优先**。用户提供的中文定稿不得擅自替换或意译。
- 模组内部 ID 必须保持 `MyCharacter`。
- 用户截图是**权威依据**，不要用代码推断推翻用户观察。
- **不要编造不存在的 API** —— 先在 `sts2.xml` / `BaseLib.xml` 或反编译源码确认。
- 说明书是**需求来源**，工程现状是**实现状态**；不一致时以说明书为准修实现。
  **例外**：用户明确要求偏离时以用户指令为准，并同步更新说明书。
- **不要改 C# 类名 / 文件名 / 命名空间**（卡图按类名 snake_case slug 硬绑定）。

## 代码结构速查

```
MyCharacterCode/
├── Cards/                     # 90 张卡 + Token 牌
│   └── MyCharacterCard.cs     # 卡牌基类
├── Character/                 # 角色定义、卡池、遗物池、药水池
├── Events/                    # E01–E05
├── Mechanics/
│   ├── MyCharacterMechanics.cs   # ★ 核心：推演/灵术、消费互生、姿态、灵祟、灵障
│   ├── LumiaCombatState.cs       # 每场战斗私有状态
│   ├── LumiaStance.cs            # 姿态查询
│   ├── SeanceCandidatePool.cs    # 降灵三选一池（规则驱动）
│   ├── SpiritSkillCard.cs        # ISpiritSkillCard
│   ├── StanceSwitcherCard.cs     # IStanceSwitcherCard（切态牌）
│   └── SpiritcraftFreeCast.cs    # 降灵衍生牌免灵能
├── Patches/                   # Harmony 补丁（MapMarkerSizePatch 等）
├── Powers/                    # 能力牌与状态
├── Relics/                    # R01–R14
├── Potions/                   # P01–P04
└── Resources/                 # ClueResource、SpiritResource
```

## 修改卡牌时的铁律

1. **不要改类名 / 文件名 / 命名空间**。
2. 卡面中文文案必须覆盖说明书全部效果，含升级用 `{IfUpgraded:show:...|}`。
3. 灵术段数值用 `ScaleSpiritcraft(player, base)` 包一层；**扣的灵能点数不缩放**。
4. 带【灵术】的攻击/技能牌实现 `ISpiritSkillCard`；纯【推演】牌不要实现。
5. 走卡牌费用扣灵能的牌，记得补 `ApplyCardCostMutualConsumption`。

## 给新会话的建议工作方式

1. **先看日志再动手**。历史 bug 全是 `godot.log` 直接指出的
   （`ObjectDisposedException`、`ArgumentNullException`、图片路径警告刷屏）。
2. **改动前先量化基线**。判断「是不是我引入的」最有效的是比对改动前后日志计数。
3. **UI 类改动风险极高**。卡牌渲染在热路径上，任何每卡每帧开销会被 ×90。
4. **对用户报告的偏差要当真**。「双倍伤害」「升级后不抽牌」「卡牌无效」都是真 bug。
5. **删功能也是修复**。卡面徽标修三轮仍制造新问题，直接删除是正确决策。
6. **大范围改动用并行子代理时，按文件划分互不重叠的范围**，
   否则会互相覆盖（曾因分组边界不清导致部分卡改了两次、部分漏改）。
7. **`.tscn` 场景类工作**先用 `_decomp` 或解包游戏 PCK 确认原版结构，
   不要凭猜写场景路径。
