using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// 【灵障】（规范 4.2）。
///
/// 承伤顺序：普通格挡 -> 灵障 -> 生命。灵障用 <see cref="ModifyHpLostBeforeOsty"/> 实现，
/// 该钩子在「格挡结算之后」被调用，天然满足顺序要求。
///
/// 关键约束（HANDOFF §5.3）：<c>GetDamageResults</c> 是纯计算函数（内部 dryRun），
/// 鼠标悬停看伤害预览也会走这里。所以**绝不能在这个钩子里修改状态**，
/// 否则预览一次就扣一次层数，实际受伤时还会再扣一次。
///
/// 因此：钩子只记录「打算抵消多少 + 攻击者是谁」，真正的扣层放到
/// <see cref="AfterModifyingHpLostBeforeOsty"/> —— 它只在伤害真正结算后派发。
/// </summary>
public sealed class SpiritBarrierPower : MyCharacterPower
{
    private int _pendingAbsorb;
    private Creature? _pendingAttacker;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "灵障",
            "受到常规伤害时，在格挡之后按 1:1 抵消伤害。回合结束不清零。",
            "受到常规伤害时，在格挡之后按 1:1 抵消伤害。回合结束不清零。"),
        _ => new PowerLoc(
            "Spirit Barrier",
            "When taking normal damage, prevents damage 1:1 after Block. Not cleared at end of turn.",
            "When taking normal damage, prevents damage 1:1 after Block. Not cleared at end of turn.")
    };

    public override decimal ModifyHpLostBeforeOsty(
        Creature target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        DamagePreviewTiming timing)
    {
        // 纯计算：只记录，不改状态。
        if (!ReferenceEquals(target, Owner) || amount <= 0)
        {
            return amount;
        }

        if (props.HasFlag(ValueProp.Unblockable))
        {
            return amount;
        }

        var absorbed = Math.Min(Amount, (int)Math.Ceiling(amount));
        if (absorbed <= 0)
        {
            return amount;
        }

        if (timing == DamagePreviewTiming.None)
        {
            _pendingAbsorb = absorbed;
            _pendingAttacker = dealer;
        }

        return Math.Max(0m, amount - absorbed);
    }

    /// <summary>伤害真正结算后才会派发：此时才扣层并上报「灵障抵消伤害」事件。</summary>
    public override async Task AfterModifyingHpLostBeforeOsty()
    {
        var absorbed = _pendingAbsorb;
        var attacker = _pendingAttacker;
        _pendingAbsorb = 0;
        _pendingAttacker = null;

        if (absorbed <= 0)
        {
            return;
        }

        Flash();
        SetAmount(Amount - absorbed, silent: false);

        if (Owner.Player is not { } player)
        {
            return;
        }

        LumiaCombatState.TryGet(player)?.RegisterBarrierAbsorb();

        if (attacker is not null && attacker.IsAlive)
        {
            await MediumConstitutionPower.OnBarrierAbsorbed(
                new ThrowingPlayerChoiceContext(),
                player,
                attacker);

            await BarrierCounterPower.OnBarrierAbsorbed(
                new ThrowingPlayerChoiceContext(),
                player.Creature,
                attacker);
        }
    }
}
