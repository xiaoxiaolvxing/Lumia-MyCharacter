using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #22 手忙脚乱：对随机敌人造成 5 (7) 点伤害 2 次。随机弃 1 张手牌；
/// 若成功弃牌，获得 1 (2) 点【线索】与 1 (2) 点【灵能】。
/// </summary>
public sealed class FlailingAbout() : MyCharacterCard(1, CardType.Attack, CardRarity.Common, TargetType.RandomEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5, DamageProps.card),
        new DynamicVar("Hits", 2),
        new DynamicVar("Clue", 1),
        new DynamicVar("Spirit", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "手忙脚乱",
            "对随机敌人造成 {Damage:diff()} 点伤害 {Hits:diff()} 次。随机弃 1 张手牌；若成功弃牌，获得 {Clue:diff()} 点线索与 {Spirit:diff()} 点灵能。",
            ("flavor", "包里的零碎噼里啪啦掉了一地，却刚好砸中了藏在暗处的机关。")),
        _ => new CardLoc(
            "Flailing About",
            "Deal {Damage:diff()} damage to a random enemy {Hits:diff()} times. Discard a random card from your hand. If one was discarded, gain {Clue:diff()} Clue and {Spirit:diff()} Spirit.",
            ("flavor", "The odds and ends in Lumia's bag hit something hiding in the dark."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        for (var hit = 0; hit < DynamicVars["Hits"].IntValue; hit++)
        {
            await MyCharacterMechanics.DamageRandomEnemy(
                choiceContext,
                cardPlay,
                DynamicVars.Damage.BaseValue,
                this);
        }

        // 随机弃牌走助手，正常派发《薄荷提神糖》《神探的奇思妙想》等回调。
        var discarded = await MyCharacterMechanics.DiscardRandomCardWithResult(choiceContext, cardPlay.Player);
        if (discarded is null)
        {
            return;
        }

        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);
        MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Clue"].UpgradeValueBy(1);
        DynamicVars["Spirit"].UpgradeValueBy(1);
    }
}
