using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #38《逻辑闭环》：本回合打出的下一张攻击牌额外再打出 1 次（额外打出不耗费能量）。
///
/// 用 <see cref="ModifyCardPlayCount"/> 实现。该钩子也会在预览路径被调用，
/// 所以这里**只返回数值、不改状态**；真正的消耗放在
/// <see cref="AfterModifyingCardPlayCount"/>（只在真正打出时派发）。
/// </summary>
public sealed class LogicLoopPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "逻辑闭环",
            "本回合打出的下一张攻击牌会额外再打出 1 次。",
            "本回合打出的下一张攻击牌会额外再打出 1 次。"),
        _ => new PowerLoc(
            "Logic Loop",
            "The next Attack you play this turn is played an additional time.",
            "The next Attack you play this turn is played an additional time.")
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

        if (card.Type != CardType.Attack)
        {
            return playCount;
        }

        return playCount + 1;
    }

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        // 只在攻击牌真正被判定 playCount 时消耗（预览不会走到这里）。
        if (card.Type == CardType.Attack && card.Owner?.Creature == Owner)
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
