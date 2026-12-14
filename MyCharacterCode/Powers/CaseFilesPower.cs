using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #37《通宵档案》：
/// 1) 每回合开始时获得 1 点线索；
/// 2) 每当你进入【明察】时，获得 <c>Block</c> 点格挡并抽 <c>Draw</c> 张牌。
///
/// 进入姿态的回调由 <see cref="MyCharacterMechanics.EnterInsight"/> 与
/// <see cref="MyCharacterMechanics.GrantInsightStance"/> 主动调用 <see cref="OnInsightEntered"/>。
/// </summary>
public sealed class CaseFilesPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Block", 4),
        new DynamicVar("Draw", 0)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "通宵档案",
            "每回合开始时，获得 1 点线索；每当你进入明察时，获得 {Block} 点格挡并抽 {Draw} 张牌。",
            "每回合开始时，获得 1 点线索；每当你进入明察时，获得 {Block} 点格挡并抽 {Draw} 张牌。"),
        _ => new PowerLoc(
            "Overnight Files",
            "At the start of each turn, gain 1 Clue. Whenever you enter Insight, gain {Block} Block and draw {Draw} cards.",
            "At the start of each turn, gain 1 Clue. Whenever you enter Insight, gain {Block} Block and draw {Draw} cards.")
    };

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!ReferenceEquals(player.Creature, Owner))
        {
            return Task.CompletedTask;
        }

        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return Task.CompletedTask;
        }

        return MyCharacterMechanics.GainClue(
            choiceContext,
            combatState,
            player,
            1,
            this);
    }

    /// <summary>进入【明察】时的回调。</summary>
    public static async Task OnInsightEntered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature.GetPower<CaseFilesPower>() is not { } power)
        {
            return;
        }

        await CreatureCmd.GainBlock(
            player.Creature,
            power.DynamicVars["Block"].IntValue,
            ValueProp.Unpowered,
            null);

        var draw = power.DynamicVars["Draw"].IntValue;
        if (draw > 0)
        {
            await CardPileCmd.Draw(choiceContext, draw, player, false);
        }
    }
}
