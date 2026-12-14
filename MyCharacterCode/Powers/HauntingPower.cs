using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Powers;

public sealed class HauntingPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Debuff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "灵祟",
            "若生命值不高于灵祟层数，则立即死亡。",
            "若生命值不高于灵祟层数，则立即死亡。"),
        _ => new PowerLoc(
            "Haunting",
            "If HP is less than or equal to Haunting, die immediately.",
            "If HP is less than or equal to Haunting, die immediately.")
    };

    public override Task AfterPowerAmountChanged(
        PlayerChoiceContext choiceContext,
        PowerModel power,
        decimal amount,
        Creature? target,
        CardModel? cardSource)
    {
        return ReferenceEquals(power, this) && ReferenceEquals(target, Owner)
            ? KillIfHaunted(cardSource)
            : Task.CompletedTask;
    }

    public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
    {
        return ReferenceEquals(creature, Owner) && delta < 0
            ? KillIfHaunted(null)
            : Task.CompletedTask;
    }

    private Task KillIfHaunted(CardModel? cardSource)
    {
        if (!Owner.IsAlive || Amount <= 0 || Owner.CurrentHp > Amount)
        {
            return Task.CompletedTask;
        }

        return CreatureCmd.Kill(Owner, cardSource);
    }
}
