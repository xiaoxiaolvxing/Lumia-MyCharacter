using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #40 驱邪重击：造成 10 (14) 点伤害。
/// 灵术 3：额外造成 9 (12) 点伤害，并获得 2 (3) 点【力量】（仅本回合）。
/// </summary>
public sealed class ExorcistBlow() : MyCharacterCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10, DamageProps.card),
        new DynamicVar("SpiritDamage", 9),
        new DynamicVar("Strength", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "驱邪重击",
            "造成 {Damage:diff()} 点伤害。灵术 3：额外造成 {SpiritDamage:diff()} 点伤害，并获得 {Strength:diff()} 点力量（仅本回合）。",
            ("flavor", "侦探也是讲究以理服人的——如果灵体不讲理，那就用符咒物理超度。")),
        _ => new CardLoc(
            "Exorcist Blow",
            "Deal {Damage:diff()} damage. Spiritcraft 3: Deal {SpiritDamage:diff()} additional damage and gain {Strength:diff()} Strength this turn.",
            ("flavor", "A detective prefers reason. If the spirit refuses, a talisman makes the point."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        var additionalDamage = DynamicVars["SpiritDamage"].IntValue;
        var strength = DynamicVars["Strength"].IntValue;

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            async () =>
            {
                await DamageCmd.Attack(additionalDamage)
                    .FromCard(this, cardPlay)
                    .Targeting(target)
                    .Execute(choiceContext);

                await PowerCmd.Apply<StrengthPower>(
                    choiceContext,
                    cardPlay.Player.Creature,
                    strength,
                    cardPlay.Player.Creature,
                    this);
                await PowerCmd.Apply<TempStrengthSweepPower>(
                    choiceContext,
                    cardPlay.Player.Creature,
                    strength,
                    cardPlay.Player.Creature,
                    this);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["SpiritDamage"].UpgradeValueBy(3);
        DynamicVars["Strength"].UpgradeValueBy(1);
    }
}
