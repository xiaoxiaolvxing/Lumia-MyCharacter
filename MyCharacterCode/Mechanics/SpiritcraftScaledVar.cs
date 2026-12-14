using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Mechanics;

/// <summary>
/// 灵术缩放显示变量：卡面显示「来源变量 × 当前灵术倍率」，
/// 向下取整，与 <see cref="MyCharacterMechanics.ScaleSpiritcraft"/> 的实际结算一致。
/// 公式 = 来源值 + 来源值 × (倍率 - 1)：非战斗/非降灵时倍率为 1 → 显示原始值；
/// 降灵 1.5、百鬼开路回合 2（直接替代 1.5）。
/// <para>
/// 来源变量保留原始值供 OnPlay 计算，本变量只用于显示；
/// 升级后通过 <see cref="CalculatedVar.RecalculateForUpgradeOrEnchant"/> 自动跟随来源变量。
/// </para>
/// </summary>
public sealed class SpiritcraftScaledVar : CalculatedVar
{
    private readonly string _sourceVarName;
    private readonly Func<CardModel, bool>? _ready;

    /// <param name="name">显示变量名（占位符用，如 "ScaledHaunting"）。</param>
    /// <param name="sourceVarName">来源变量名（保留原始值，供 OnPlay 计算）。</param>
    /// <param name="ready">
    /// 可选门控：灵术段数值仅在灵术可触发（灵能足够或下一次免费）时显示放大值，
    /// 通常传 <c>card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card, 灵术门槛)</c>，以识别单牌免费标记。
    /// 不传则始终按当前倍率显示。
    /// </param>
    public SpiritcraftScaledVar(string name, string sourceVarName, Func<CardModel, bool>? ready = null)
        : base(name)
    {
        _sourceVarName = sourceVarName;
        _ready = ready;

        // lambda 捕获 this（DynamicVar，非 AbstractModel），满足 WithMultiplier 的静态要求。
        WithMultiplier((card, _) =>
            (_ready?.Invoke(card) ?? true)
                ? MyCharacterMechanics.SpiritcraftMultiplier(card.Owner) - 1m
                : 0m);
    }

    protected override DynamicVar GetBaseVar() => ((CardModel)_owner!).DynamicVars[_sourceVarName];

    protected override DynamicVar GetExtraVar() => ((CardModel)_owner!).DynamicVars[_sourceVarName];
}
