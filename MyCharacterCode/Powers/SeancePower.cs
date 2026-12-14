using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace MyCharacter.MyCharacterCode.Powers;

public sealed class SeancePower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "降灵",
            "灵术获得的灵障与灵祟层数提升至 1.5 倍（其余灵术数值不变），回合结束时退出。每回合只能进入一次。",
            "灵术获得的灵障与灵祟层数提升至 1.5 倍（其余灵术数值不变），回合结束时退出。每回合只能进入一次。"),
        _ => new PowerLoc(
            "Seance",
            "Spiritcraft grants 1.5x Spirit Barrier and Haunting (other Spiritcraft values are unchanged). Exits at the end of your turn. Once per turn.",
            "Spiritcraft grants 1.5x Spirit Barrier and Haunting (other Spiritcraft values are unchanged). Exits at the end of your turn. Once per turn.")
    };

    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
    {
        if (side == MegaCrit.Sts2.Core.Combat.CombatSide.Player &&
            participants.Any(creature => creature.IsPlayer && ReferenceEquals(creature, Owner)))
        {
            return PowerCmd.Remove(this);
        }

        return Task.CompletedTask;
    }
}
