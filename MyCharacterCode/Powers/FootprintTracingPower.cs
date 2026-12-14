using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Entities.Powers;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #10《足迹拓印》的延迟线索：下回合开始时获得 <see cref="Amount"/> 点线索。
/// </summary>
public sealed class FootprintTracingPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "足迹拓印",
            "下回合开始时获得 {Amount} 点线索。",
            "下回合开始时获得 {Amount} 点线索。"),
        _ => new PowerLoc(
            "Footprint Tracing",
            "At the start of your next turn, gain {Amount} Clue.",
            "At the start of your next turn, gain {Amount} Clue.")
    };

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!ReferenceEquals(player.Creature, Owner))
        {
            return;
        }

        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        var amount = Amount;
        await PowerCmd.Remove(this);
        await MyCharacterMechanics.GainClue(choiceContext, combatState, player, amount, this);
    }
}
