# 关键 API 事实（踩过的坑，改代码前必读）

## 伤害/减伤钩子返回值语义各不相同

| 钩子 | 返回值含义 | 默认 |
|---|---|---|
| `ModifyDamageAdditive` | 要**增加**的量（**不是**总量） | `0m` |
| `ModifyDamageMultiplicative` | **乘数**（`0.75` 削弱，`1m` 不生效） | `1m` |
| `ModifyHpLostBeforeOsty` | **新的** HP 损失量 | `amount` |

> 曾把 `ModifyDamageAdditive` 写成 `return amount + bonus` → 明察期间全部攻击双倍伤害。

## `ModifyHpLostBeforeOsty` 会在伤害预览中被调用

`GetDamageResults` 是纯计算（内部 `dryRun: true`），鼠标悬停也会走。
**绝不能在钩子里改状态**，否则预览一次扣一次。
`SpiritBarrierPower` 的做法：钩子只记录「打算抵消多少 + 攻击者」，真正扣层放
`AfterModifyingHpLostBeforeOsty`。

## 卡牌费用 vs 关键字消耗是两条路径

- 卡牌费用：`CustomResources<T>.SetCanonicalCost(card, n)`，引擎在 `OnPlay` **之前**结算，
  **绕过** `SpendSpirit`。
- 关键字消耗：【灵术 X】在 `TrySpiritcraft` 里才扣。

**后果**：走卡牌费用的牌必须自己补 `ApplyCardCostMutualConsumption`（#05、#41），
否则消费互生不触发。

## `CustomResource.Spend` 的 optional 语义

```
amount > Amount 时：
  optional == true  → 返回 false，不扣任何资源
  optional == false → 扣光剩余，返回 true
```
规范要求「不足 X 不扣除、不执行、不返还」→ **必须 `optional: true`**。

## 文本与本地化

- 取卡面文本用 `CardModel.GetDescriptionForPile(PileType.None)`，
  **不要**用 `Description.GetFormattedText()`（不注入动态变量，遇 `{Damage:diff()}` 抛异常）。
- 「升级后才显示」用 `{IfUpgraded:show:升级文本|未升级文本}`。
- 选人界面简介在 `localization/<lang>/characters.json` 的
  `MYCHARACTER-MY_CHARACTER.description`，**不在 C# 里**。
- 改完本地化必须重新 `publish`。

## 资源与性能

- `PreloadManager.Cache` 返回的 `Texture2D` / `Asset` **不能存静态字段**：
  `AssetCache` 会释放，静态引用变悬空，`ObjectDisposedException`
  会让整个 `NCard` 构造失败（卡牌不显示）。
- `ResourceLoader.Exists` 是同步磁盘探测，**绝不能放在属性 getter 或**
  **`NCard.Reload` 路径**里（实测触发 8478 次，拖死主线程）。
- `ExtraCardUi.RegisterCreateCardUiElement` 的 `onReload` 每次 `NCard.Reload`
  都同步触发，回调里只能做纯内存操作。

## Harmony 补丁必须手动应用

模组带 `[ModInitializer]` 时，游戏 `ModManager` **不会**执行 `Harmony.PatchAll`。
已在 `MainFile.Initialize` 用 `BaseLib.Extensions.HarmonyExtensions.TryPatchAll` 补上。

> 若 `godot.log` 里看不到 `Applied N patches successfully`，先查这里。

## 选择界面上限 + Token 必须绑定 Owner

- `CardSelectCmd.FromChooseACardScreen` **最多 3 张**，超过抛 `ArgumentException`；
  传 0 张会 `ReportSoftlock()`。>4 张时（装《灵界名片》）必须改走 `FromSimpleGrid`。
- **送进该函数的 Token 必须有 Owner**，否则 `NChooseACardSelectionScreen._Ready` 抛
  `ArgumentNullException("player")`，界面崩、永不返回 → 表现为「这张牌没效果」。
  错误：`ModelDb.Card<T>().ToMutable()`；正确：`player.RunState.CreateCard<T>(player)`。
  排查：日志搜 `ArgumentNullException` + `NChooseACardSelectionScreen._Ready`。

## 遗物替换（初始遗物升级）

- **不存在「开局自动替换初始遗物」的机制。** 唯一通道是《奥罗巴斯之触》：
  `SetupForPlayer → GetStarterRelic → GetUpgradedStarterRelic → AfterObtained() 里 RelicCmd.Replace`。
  BaseLib `StarterUpgradePatches` 把自定义遗物引到 `CustomRelicModel.GetUpgradeReplacement()`。
- ⚠️ **不能在 `AfterObtained` 里调 `RelicCmd.Replace`**：
  `FinalizeStartingRelics()` 遍历 `player.Relics` 时改集合抛 `InvalidOperationException`。

## 灵术/推演的判定时机

> 规范写「**每段**都…」→ 灵术必须**提前判定**；
> 写「灵术 X：**额外**造成…/施加…」→ 先打基础伤害是对的。

- 规范 §3.2：只有**【灵术】段产生的数值**吃 1.5 倍，**基础段不吃**。
- 倍率快照：`TrySpiritcraft` 会设 `SpiritcraftMultiplierOverride`，
  使灵术期间不会因线索达门槛触发【明察】而踢掉【降灵】。
  **`TryPredict` 没有这个快照**（隐患）。
- 上限类数值（如「至多增加 X 层」）默认**不**随倍率放大，
  除非规范显式写「上限同步放大」（如 #43）。

## 其他

- `CardModel` / `ModelDb` 在 `MegaCrit.Sts2.Core.Models`（**不在** `Entities.Cards`）。
- `CardSelectCmd.FromHand(context, player, prefs, filter, source)` —— 第 3 参是 `CardSelectorPrefs`。
- `TemporaryStrengthPower` / `TemporaryDexterityPower` **不是** `CustomPowerModel`：
  `OriginModel` 必须是 Card/Potion/Relic，返回 Power 抛 `InvalidOperationException`。
  所以每个来源卡牌单独建子类（见 `Powers/LumiaTemporaryPowers.cs`）。
- `PowerCmd.Apply<T>` 返回实例，可改 `power.DynamicVars["X"].BaseValue` 传升级值。
- `CardModel.CanPlay()` 判可打出；`CardCmd.AutoPlay` 自动打出**不扣费**；
  `TryManualPlay` 走正常队列会扣费。

## 事件加载与楼层规则（2026-12-09 核实）

- **事件必须显式实例化**：`MainFile.Initialize` 里的 `RegisterCustomEvents()` 已 `new` 全部 5 个事件。
  BaseLib 与游戏都不会反射实例化事件类，漏掉这步事件永远不出现（已修，勿回退）。
- **楼层规则**：5 个事件都未定义 `Acts` → 共享事件，打乱后注入**每一幕**；
  同局每个事件只出现一次（`VisitedEventIds` 去重），池子耗尽才允许重复。
- `IsAllowed` 当前恒 `true`。想限定幕数：覆写 `Acts` 返回 `ActModel[]`，或在 `IsAllowed` 加条件。
- 事件配图路径按 `events/<id>.png` 解析（`EventModel.InitialPortraitPath`），
  原版事件图原生 **3440×1613 宽幅**（从游戏 PCK 纹理头验证）。

## Harmony Postfix 参数注入的坑（2026-12-10 实测）

- **Postfix 想拿原方法的私有字段/参数，签名必须让 Harmony 能对上**。
  实测失败案例：`Postfix(NHandImageCollection __instance, IRunState ___runState)`
  → 注册即抛 `HarmonyException: EmitCallParameter`（生成后缀包装器时参数绑定失败）。
  `TryPatchAll` 的逐类 try/catch 会**吞掉这个异常**，mod 其余功能照常，
  只有 `godot.log` 里有一段 `Patching exception` —— 补丁静默失效，极易误判为「逻辑写了但没跑」。
- **排查口诀**：改完补丁后必查 `godot.log`（`C:\Users\<用户>\AppData\Roaming\SlayTheSpire2\logs\`）：
  搜 `Patching exception` / `HarmonyException`；没有异常且目标行为出现才算补丁成功。
- **稳妥写法**：Postfix 只收 `__instance`，私有字段用 `AccessTools.Field(typeof(T), "_fieldName").GetValue(__instance)`
  现取（见 `MapMarkerSizePatch` 的 `_posOffset` 用法），不要依赖 `___field` 注入。
- 游戏日志路径备查：`%APPDATA%\SlayTheSpire2\logs\godot*.log`；
  开发者控制台正式版可用（`` ` `` 键开关），命令如 `room treasure`、`multiplayer test`。
