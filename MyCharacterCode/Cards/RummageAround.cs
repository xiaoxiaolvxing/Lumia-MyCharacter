using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #23 翻箱倒柜：抽 3 (4) 张牌，然后随机弃 1 张手牌；
/// 若弃掉攻击牌则获得 1 (2) 点【灵能】，若弃掉技能或能力牌则获得 2 (3) 点【线索】。
/// </summary>
public sealed class RummageAround() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(3),
        new DynamicVar("SpiritGain", 1),
        new DynamicVar("ClueGain", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "翻箱倒柜",
            "抽 {Cards:diff()} 张牌，然后随机弃 1 张手牌；若弃掉攻击牌则获得 {SpiritGain:diff()} 点灵能，若弃掉技能或能力牌则获得 {ClueGain:diff()} 点线索。",
            ("flavor", "“奇怪，昨晚画好的符纸明明就夹在委托书里面啊……”")),
        _ => new CardLoc(
            "Rummage Around",
            "Draw {Cards:diff()} cards, then discard a random card from your hand. If it was an Attack, gain {SpiritGain:diff()} Spirit. If it was a Skill or Power, gain {ClueGain:diff()} Clue.",
            ("flavor", "Strange, I'm sure I put those talismans in the commission folder..."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, cardPlay.Player, false);

        var discarded = await MyCharacterMechanics.DiscardRandomCardWithResult(choiceContext, cardPlay.Player);
        if (discarded is null)
        {
            return;
        }

        var discardedType = discarded.Type;

        switch (discardedType)
        {
            case CardType.Attack:
                MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["SpiritGain"].IntValue);
                break;
            case CardType.Skill or CardType.Power:
                await MyCharacterMechanics.GainClue(
                    choiceContext,
                    cardPlay.Card.CombatState!,
                    cardPlay.Player,
                    DynamicVars["ClueGain"].IntValue,
                    this);
                break;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
        DynamicVars["SpiritGain"].UpgradeValueBy(1);
        DynamicVars["ClueGain"].UpgradeValueBy(1);
    }
}
