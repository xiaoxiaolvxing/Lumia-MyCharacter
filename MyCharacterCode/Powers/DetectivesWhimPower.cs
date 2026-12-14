using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #73《神探的奇思妙想》：每回合最多两次将随机弃牌放到抽牌堆顶，并使其本场战斗费用 -1、获得线索与灵能。
///
/// 原版钩子 <c>AfterCardDiscarded</c> 无法区分「随机弃牌」与「玩家主动弃牌」，
/// 因此由 <see cref="MyCharacterMechanics.DiscardRandomCard"/> 在弃牌前主动查询本 Power。
/// </summary>
public sealed class DetectivesWhimPower : MyCharacterPower
{
    private int _redirectsThisTurn;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "神探的奇思妙想",
            "每回合最多两次：随机弃掉一张牌时，改为将其置于抽牌堆顶，使其本场战斗费用 -1，并获得 1 点线索与 1 点灵能。",
            "每回合最多两次：随机弃掉一张牌时，改为将其置于抽牌堆顶，使其本场战斗费用 -1，并获得 1 点线索与 1 点灵能。"),
        _ => new PowerLoc(
            "Detective's Whim",
            "Up to twice per turn, when you would discard a card at random, put it on top of your draw pile instead, reduce its cost by 1 this combat, and gain 1 Clue and 1 Spirit.",
            "Up to twice per turn, when you would discard a card at random, put it on top of your draw pile instead, reduce its cost by 1 this combat, and gain 1 Clue and 1 Spirit.")
    };

    public static bool IsActive(Player player)
    {
        var power = player.Creature.GetPower<DetectivesWhimPower>();
        return power is not null && power._redirectsThisTurn < 2;
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (ReferenceEquals(player.Creature, Owner))
        {
            _redirectsThisTurn = 0;
        }

        return Task.CompletedTask;
    }

    /// <summary>随机弃牌被《神探的奇思妙想》改写时调用。</summary>
    public static async Task RedirectDiscard(PlayerChoiceContext choiceContext, Player player, CardModel card)
    {
        var power = player.Creature.GetPower<DetectivesWhimPower>();
        if (power is null || power._redirectsThisTurn >= 2
            || player.PlayerCombatState is null || card.Pile != player.PlayerCombatState.Hand)
        {
            return;
        }

        power._redirectsThisTurn++;
        await CardPileCmd.Add(card, PileType.Draw, CardPilePosition.Top);
        card.EnergyCost.AddThisCombat(-1, reduceOnly: true);

        await MyCharacterMechanics.GainClue(
            choiceContext,
            card.CombatState ?? player.Creature.CombatState!,
            player,
            1,
            null);
        MyCharacterMechanics.GainSpirit(player, 1);
    }
}
