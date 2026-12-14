using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #27 平地摔跤：获得 8 (11) 点格挡，随机弃 1 张手牌，抽 1 (2) 张牌。
/// </summary>
public sealed class Faceplant() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(8, ValueProp.Move),
        new CardsVar(1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "平地摔跤",
            "获得 {Block:diff()} 点格挡，随机弃 1 张手牌，抽 {Cards:diff()} 张牌。",
            ("flavor", "那一跤摔得极为标准，恰好躲过了头顶飞过去的大砍刀。")),
        _ => new CardLoc(
            "Faceplant",
            "Gain {Block:diff()} Block. Discard a random card from your hand. Draw {Cards:diff()} cards.",
            ("flavor", "A textbook fall, timed perfectly to dodge the cleaver overhead."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);
        await MyCharacterMechanics.DiscardRandomCard(choiceContext, cardPlay.Player);
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, cardPlay.Player, false);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
