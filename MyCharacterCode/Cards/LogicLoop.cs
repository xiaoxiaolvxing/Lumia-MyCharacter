using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #38 逻辑闭环：获得 8 (11) 点格挡。
/// 推演 2（或处于【明察】时）：你本回合打出的下一张攻击牌会额外再打出 1 次。
/// 升级后：额外再打出的牌可作用于任意技能或攻击牌。
/// </summary>
public sealed class LogicLoop() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "逻辑闭环",
            "获得 {Block:diff()} 点格挡。{IfUpgraded:show:推演 2（或处于明察时）：你本回合打出的下一张技能或攻击牌会额外再打出 1 次。|推演 2（或处于明察时）：你本回合打出的下一张攻击牌会额外再打出 1 次。}",
            ("flavor", "前因后果严丝合缝，连拳头落下去的回音都是双份的。")),
        _ => new CardLoc(
            "Logic Loop",
            "Gain {Block:diff()} Block. {IfUpgraded:show:Predict 2 (or if you are in Insight): the next Skill or Attack you play this turn is played an additional time.|Predict 2 (or if you are in Insight): the next Attack you play this turn is played an additional time.}",
            ("flavor", "The logic holds so tightly that even the echo of the punch comes back twice."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        async Task ApplyLoop()
        {
            if (IsUpgraded)
            {
                await PowerCmd.Apply<LogicLoopAnyCardPower>(
                    choiceContext,
                    cardPlay.Player.Creature,
                    1,
                    cardPlay.Player.Creature,
                    this);
            }
            else
            {
                await PowerCmd.Apply<LogicLoopPower>(
                    choiceContext,
                    cardPlay.Player.Creature,
                    1,
                    cardPlay.Player.Creature,
                    this);
            }
        }

        // 「推演 2（或处于明察时）」：先看姿态，不满足再尝试推演。
        if (LumiaStance.InInsight(cardPlay.Player))
        {
            await ApplyLoop();
            return;
        }

        await MyCharacterMechanics.TryPredict(choiceContext, cardPlay, 2, ApplyLoop);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>
/// #38《逻辑闭环》升级后的版本：本回合额外再打出的牌可作用于任意技能或攻击牌。
/// 与 <see cref="LogicLoopPower"/> 同构（<c>ModifyCardPlayCount</c> 预览期只读不改状态，
/// 真正的消耗放在 <c>AfterModifyingCardPlayCount</c>），仅把可作用的牌型放宽到技能 + 攻击。
/// </summary>
public sealed class LogicLoopAnyCardPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "逻辑闭环",
            "本回合打出的下一张技能或攻击牌会额外再打出 1 次。",
            "本回合打出的下一张技能或攻击牌会额外再打出 1 次。"),
        _ => new PowerLoc(
            "Logic Loop",
            "The next Skill or Attack you play this turn is played an additional time.",
            "The next Skill or Attack you play this turn is played an additional time.")
    };

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        if (Amount <= 0)
        {
            return playCount;
        }

        if (card.Owner.Creature != Owner)
        {
            return playCount;
        }

        if (card.Type is not (CardType.Attack or CardType.Skill))
        {
            return playCount;
        }

        return playCount + 1;
    }

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (card.Type is (CardType.Attack or CardType.Skill) && card.Owner?.Creature == Owner)
        {
            SetAmount(Math.Max(0, Amount - 1), silent: false);
            if (Amount <= 0)
            {
                return PowerCmd.Remove(this);
            }
        }

        return Task.CompletedTask;
    }

    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side == CombatSide.Player && participants.Any(c => ReferenceEquals(c, Owner)))
        {
            return PowerCmd.Remove(this);
        }

        return Task.CompletedTask;
    }
}
