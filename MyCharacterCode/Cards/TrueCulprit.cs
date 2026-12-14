using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #08 真凶指认：造成 7 (10) 点伤害。
/// 推演 2：获得 3 (5) 层【活力】并给予目标 1 (2) 层【易伤】（若处于【明察】，【活力】翻倍）。
/// 活力为原版行为：打出攻击牌时消耗，未打出则保留。
/// </summary>
public sealed class TrueCulprit() : MyCharacterCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7, DamageProps.card),
        new DynamicVar("Vigor", 3),
        new DynamicVar("Vulnerable", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "真凶指认",
            "造成 {Damage:diff()} 点伤害。推演 2：获得 {Vigor:diff()} 层活力并给予目标 {Vulnerable:diff()} 层易伤（若处于明察，活力翻倍）。",
            ("flavor", "“犯人就是你！”——虽然手指偶尔会不小心指到旁边的柱子。")),
        _ => new CardLoc(
            "True Culprit",
            "Deal {Damage:diff()} damage. Predict 2: Gain {Vigor:diff()} Vigor and apply {Vulnerable:diff()} Vulnerable (double the Vigor if you are in Insight).",
            ("flavor", "\"The culprit is you!\" — though the finger does occasionally land on a nearby pillar."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                var vigor = DynamicVars["Vigor"].IntValue;
                if (LumiaStance.InInsight(cardPlay.Player))
                {
                    vigor *= 2;
                }

                await MyCharacterMechanics.GainVigor(choiceContext, cardPlay.Player, vigor, this);

                await PowerCmd.Apply<VulnerablePower>(
                    choiceContext,
                    target,
                    DynamicVars["Vulnerable"].IntValue,
                    cardPlay.Player.Creature,
                    this);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Vigor"].UpgradeValueBy(2);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}
