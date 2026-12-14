using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #24《苦咖啡提神》的延迟奖励：下回合开始时获得 1 点能量、抽 <c>Draw</c> 张牌
/// 并获得 <see cref="Amount"/> 点线索。
/// </summary>
public sealed class BitterCoffeePower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Draw", 0)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "苦咖啡提神",
            "下回合开始时获得 1 点能量、抽 {Draw} 张牌并获得 {Amount} 点线索。",
            "下回合开始时获得 1 点能量、抽 {Draw} 张牌并获得 {Amount} 点线索。"),
        _ => new PowerLoc(
            "Bitter Coffee",
            "At the start of your next turn, gain 1 Energy, draw {Draw} cards and gain {Amount} Clue.",
            "At the start of your next turn, gain 1 Energy, draw {Draw} cards and gain {Amount} Clue.")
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
        var draw = DynamicVars["Draw"].IntValue;
        await PowerCmd.Remove(this);

        await PlayerCmd.GainEnergy(1, player);
        if (draw > 0)
        {
            await CardPileCmd.Draw(choiceContext, draw, player, false);
        }

        await MyCharacterMechanics.GainClue(choiceContext, combatState, player, amount, this);
    }
}
