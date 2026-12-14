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

/// <summary>#26 随手记号：造成 4 (6) 点伤害，给予 1 (2) 层【易伤】，获得 1 (2) 点【线索】。</summary>
public sealed class CasualMark() : MyCharacterCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4, DamageProps.card),
        new DynamicVar("Vulnerable", 1),
        new DynamicVar("Clue", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "随手记号",
            "造成 {Damage:diff()} 点伤害，给予 {Vulnerable:diff()} 层易伤，获得 {Clue:diff()} 点线索。",
            ("flavor", "用荧光粉笔在怪物背上画了个乌龟，这样它跑到哪儿都看得见。")),
        _ => new CardLoc(
            "Casual Mark",
            "Deal {Damage:diff()} damage. Apply {Vulnerable:diff()} Vulnerable. Gain {Clue:diff()} Clue.",
            ("flavor", "A chalk turtle on its back, so she can spot it wherever it runs."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);
        await PowerCmd.Apply<VulnerablePower>(
            choiceContext,
            target,
            DynamicVars["Vulnerable"].IntValue,
            cardPlay.Player.Creature,
            this);
        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
        DynamicVars["Clue"].UpgradeValueBy(1);
    }
}
