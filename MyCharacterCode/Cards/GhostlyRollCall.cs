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
/// #13 幽冥点名：造成 6 (9) 点伤害。
/// 灵术 3：施加 7 (10) 层【灵祟】；若目标已有【灵祟】，额外给予 1 层【易伤】。
///
/// 「已有【灵祟】」按施加**之前**的层数判定，避免本次施加把自己算成「已有」。
/// </summary>
public sealed class GhostlyRollCall() : MyCharacterCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(6, DamageProps.card),
        new DynamicVar("Haunting", 7),
        // 卡面显示灵术段缩放值（降灵中 ×1.5）。
        new SpiritcraftScaledVar("ScaledHaunting", "Haunting",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card.Owner, 3))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "幽冥点名",
            "造成 {Damage:diff()} 点伤害。灵术 3：施加 {ScaledHaunting:diff()} 层灵祟；若目标已有灵祟，额外给予 1 层易伤。",
            ("flavor", "念出它在灵界真正的名字，它的影子就会开始一步步倒数。")),
        _ => new CardLoc(
            "Ghostly Roll Call",
            "Deal {Damage:diff()} damage. Spiritcraft 3: Apply {ScaledHaunting:diff()} Haunting. If the target already had Haunting, apply 1 Vulnerable.",
            ("flavor", "Speak its true name from the spirit realm, and its shadow begins to count down."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            async () =>
            {
                var alreadyHaunted = target.GetPower<HauntingPower>() is { Amount: > 0 };

                await MyCharacterMechanics.ApplyHaunting(
                    choiceContext,
                    target,
                    MyCharacterMechanics.ScaleSpiritcraft(cardPlay.Player, DynamicVars["Haunting"].IntValue),
                    cardPlay.Player.Creature,
                    this);

                if (alreadyHaunted && target.IsAlive)
                {
                    await PowerCmd.Apply<VulnerablePower>(
                        choiceContext,
                        target,
                        1,
                        cardPlay.Player.Creature,
                        this);
                }
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Haunting"].UpgradeValueBy(3);
    }
}
