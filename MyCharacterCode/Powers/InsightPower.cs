using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// 【明察】姿态的常驻效果（规范 3.1）：
/// * 玩家打出的攻击伤害无视敌方格挡，直接扣生命；
/// * 玩家打出的攻击伤害不受自身【虚弱】影响。
///
/// 这两条无法用普通 Hook 表达，必须打 Harmony 补丁。补丁在
/// <see cref="MainFile.Initialize"/> 里通过 TryPatchAll 应用
/// （模组带 [ModInitializer] 时游戏不会自动 PatchAll）。
/// </summary>
public sealed class InsightPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "明察",
            "你的攻击无视敌人格挡且不受虚弱影响，回合结束时退出。每回合只能进入一次。",
            "你的攻击无视敌人格挡且不受虚弱影响，回合结束时退出。每回合只能进入一次。"),
        _ => new PowerLoc(
            "Insight",
            "Your attacks ignore enemy Block and Weak. Exits at the end of your turn. Once per turn.",
            "Your attacks ignore enemy Block and Weak. Exits at the end of your turn. Once per turn.")
    };

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != CombatSide.Player || !participants.Any(creature => ReferenceEquals(creature, Owner)))
        {
            return Task.CompletedTask;
        }

        // 《完美重现》：明察不再于回合结束时退出。
        if (PerfectRecreationPower.PreventsInsightExit(Owner))
        {
            return Task.CompletedTask;
        }

        return PowerCmd.Remove(this);
    }

    /// <summary>
    /// 《真理天平》：处于【明察】期间攻击伤害 +3。
    ///
    /// 注意本钩子的返回值语义：它是**要增加的伤害量**，不是修改后的总量
    /// （见 <see cref="AbstractModel.ModifyDamageAdditive"/> 的注释：
    /// "Use this for effects that add amounts to existing damage"）。
    /// 曾误写成 `return amount + bonus`，等于把伤害翻倍再加 3，造成双倍伤害。
    /// </summary>
    public override decimal ModifyDamageAdditive(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (dealer is null || !ReferenceEquals(dealer, Owner) || !dealer.IsPlayer)
        {
            return 0m;
        }

        if (!props.HasFlag(ValueProp.Move))
        {
            return 0m;
        }

        if (Owner.Player is not { } player)
        {
            return 0m;
        }

        var bonus = 0;
        foreach (var relic in MyCharacter.MyCharacterCode.Relics.LumiaRelic.Of(player))
        {
            bonus += relic.InsightAttackBonus(player);
        }

        return bonus;
    }
}

/// <summary>
/// 记录「当前正在计算的这次伤害，是否应该无视目标格挡」。
///
/// <c>CreatureCmd.GetDamageResults</c> 是 private static，签名（反编译确认）：
/// <code>
/// private static DamageResults GetDamageResults(
///     IRunState runState, ICombatState? combatState, Creature target, decimal damage,
///     ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
/// </code>
/// 因此按名字取参：<c>dealer</c> 是施伤者，<c>props</c> 是伤害类型。
/// </summary>
[HarmonyPatch(typeof(CreatureCmd), "GetDamageResults")]
internal static class InsightDamageContextPatch
{
    [ThreadStatic] private static bool _ignoreEnemyBlock;

    private static void Prefix(Creature? dealer, ValueProp props, out bool __state)
    {
        __state = _ignoreEnemyBlock;
        _ignoreEnemyBlock = dealer is not null
                            && dealer.IsPlayer
                            && dealer.GetPower<InsightPower>() is not null
                            && props.HasFlag(ValueProp.Move);
    }

    private static Exception? Finalizer(Exception? __exception, bool __state)
    {
        _ignoreEnemyBlock = __state;
        return __exception;
    }

    public static bool ShouldIgnoreEnemyBlock(Creature target) =>
        _ignoreEnemyBlock && target.IsEnemy;
}

/// <summary>
/// 让【明察】期间的攻击把敌方格挡当作 0。
/// </summary>
[HarmonyPatch(typeof(Creature), nameof(Creature.DamageBlockInternal))]
internal static class InsightIgnoresEnemyBlockPatch
{
    private static bool Prefix(Creature __instance, ref decimal __result)
    {
        if (!InsightDamageContextPatch.ShouldIgnoreEnemyBlock(__instance))
        {
            return true;
        }

        __result = 0m;
        return false;
    }
}

/// <summary>
/// 让【明察】期间的攻击无视自身【虚弱】的伤害削减。
///
/// 反编译确认签名：<c>ModifyDamageMultiplicative(Creature? target, decimal amount,
/// ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)</c>
/// —— 注意第一个参数叫 <c>target</c>，施伤者是 <c>dealer</c>。
/// </summary>
[HarmonyPatch(typeof(WeakPower), nameof(WeakPower.ModifyDamageMultiplicative))]
internal static class InsightIgnoresWeakPatch
{
    private static bool Prefix(Creature? dealer, ValueProp props, ref decimal __result)
    {
        if (dealer is null || !dealer.IsPlayer)
        {
            return true;
        }

        if (dealer.GetPower<InsightPower>() is null)
        {
            return true;
        }

        if (!props.HasFlag(ValueProp.Move))
        {
            return true;
        }

        __result = 1m;
        return false;
    }
}
