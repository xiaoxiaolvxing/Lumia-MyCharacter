using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #18 祟气侵蚀：施加 5 (8) 层【灵祟】，获得 1 (2) 点【灵能】。
/// 升级后额外：给予目标 1 层【易伤】。
/// </summary>
public sealed class HauntingErosion() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Haunting", 5),
        new DynamicVar("Spirit", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "祟气侵蚀",
            "施加 {Haunting:diff()} 层灵祟，获得 {Spirit:diff()} 点灵能。{IfUpgraded:show:给予目标 1 层易伤。|}",
            ("flavor", "一旦沾上灵界的寒气，再强壮的怪物也会觉得骨头缝里在漏风。")),
        _ => new CardLoc(
            "Haunting Erosion",
            "Apply {Haunting:diff()} Haunting. Gain {Spirit:diff()} Spirit. {IfUpgraded:show:Apply 1 Vulnerable to the target.|}",
            ("flavor", "Once the chill of the spirit realm sets in, even a sturdy monster feels the draft in its bones."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;

        await MyCharacterMechanics.ApplyHaunting(
            choiceContext,
            target,
            DynamicVars["Haunting"].IntValue,
            cardPlay.Player.Creature,
            this);

        MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);

        if (IsUpgraded && target.IsAlive)
        {
            await PowerCmd.Apply<VulnerablePower>(
                choiceContext,
                target,
                1,
                cardPlay.Player.Creature,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Haunting"].UpgradeValueBy(3);
        DynamicVars["Spirit"].UpgradeValueBy(1);
    }
}
