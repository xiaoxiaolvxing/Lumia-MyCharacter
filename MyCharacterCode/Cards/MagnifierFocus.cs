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
/// #09 放大镜聚焦：造成 7 (9) 点伤害，获得 2 (3) 点【线索】；
/// 若你处于【明察】，额外给予目标 1 (2) 层【易伤】。
/// 明察判定放在获得线索之后：本次获得线索若刚好触发自动进入【明察】，易伤同样生效。
/// </summary>
public sealed class MagnifierFocus() : MyCharacterCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7, DamageProps.card),
        new DynamicVar("Clue", 2),
        new DynamicVar("Vulnerable", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "放大镜聚焦",
            "造成 {Damage:diff()} 点伤害，获得 {Clue:diff()} 点线索；获得线索后，若你处于明察，额外给予目标 {Vulnerable:diff()} 层易伤。",
            ("flavor", "不仅能看清指纹，太阳大的时候还能顺便把怨灵的衣角烤焦。")),
        _ => new CardLoc(
            "Magnifier Focus",
            "Deal {Damage:diff()} damage and gain {Clue:diff()} Clue. After gaining Clue, if you are in Insight, also apply {Vulnerable:diff()} Vulnerable.",
            ("flavor", "Great for fingerprints. On a sunny day, also great for singeing a spirit's hem."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);

        if (LumiaStance.InInsight(cardPlay.Player))
        {
            await PowerCmd.Apply<VulnerablePower>(
                choiceContext,
                target,
                DynamicVars["Vulnerable"].IntValue,
                cardPlay.Player.Creature,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Clue"].UpgradeValueBy(1);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}
