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
/// #73《神探的奇思妙想》：每当随机弃掉一张牌时，不送入弃牌堆，
/// 而是洗回抽牌堆顶、本场战斗费用永久 -1，并获得 1 点线索与 1 点灵能。
///
/// 原版钩子 <c>AfterCardDiscarded</c> 无法区分「随机弃牌」与「玩家主动弃牌」，
/// 因此由 <see cref="MyCharacterMechanics.DiscardRandomCard"/> 在弃牌前主动查询本 Power。
/// </summary>
public sealed class DetectivesWhimPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "神探的奇思妙想",
            "每当你随机弃掉一张牌时，改为洗回抽牌堆顶并使其本场战斗费用永久 -1，同时获得 1 点线索与 1 点灵能。",
            "每当你随机弃掉一张牌时，改为洗回抽牌堆顶并使其本场战斗费用永久 -1，同时获得 1 点线索与 1 点灵能。"),
        _ => new PowerLoc(
            "Detective's Whim",
            "Whenever you discard a card at random, put it on top of your draw pile instead, permanently reduce its cost by 1 this combat, and gain 1 Clue and 1 Spirit.",
            "Whenever you discard a card at random, put it on top of your draw pile instead, permanently reduce its cost by 1 this combat, and gain 1 Clue and 1 Spirit.")
    };

    public static bool IsActive(Player player) =>
        player.Creature.GetPower<DetectivesWhimPower>() is not null;

    /// <summary>随机弃牌被《神探的奇思妙想》改写时调用。</summary>
    public static async Task RedirectDiscard(PlayerChoiceContext choiceContext, Player player, CardModel card)
    {
        if (player.PlayerCombatState is null || card.Pile != player.PlayerCombatState.Hand)
        {
            return;
        }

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
