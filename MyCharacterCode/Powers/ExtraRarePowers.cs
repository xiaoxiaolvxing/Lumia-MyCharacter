using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #88《通灵马拉松》：每回合开始时获得 2 点灵能。
/// 灵术 3：再获得 X 层灵障并抽 1 张牌（X = 本能力层数，即 6 或升级后 8）。
/// 先给灵能，再判定灵术，所以自身产出的灵能可用于本次判定。
/// </summary>
public sealed class MediumMarathonPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "通灵马拉松",
            "每回合开始时，先检查灵术 3（不计随后获得的 2 点灵能）：成功则获得 {Amount} 层灵障并抽 1 张牌；不足则跳过。然后获得 2 点灵能。",
            "每回合开始时，先检查灵术 3（不计随后获得的 2 点灵能）：成功则获得 {Amount} 层灵障并抽 1 张牌；不足则跳过。然后获得 2 点灵能。"),
        _ => new PowerLoc(
            "Medium Marathon",
            "At the start of each turn, first check Spiritcraft 3 (not counting the 2 Spirit gained afterward): if successful, gain {Amount} Spirit Barrier and draw 1 card; otherwise skip. Then gain 2 Spirit.",
            "At the start of each turn, first check Spiritcraft 3 (not counting the 2 Spirit gained afterward): if successful, gain {Amount} Spirit Barrier and draw 1 card; otherwise skip. Then gain 2 Spirit.")
    };

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!ReferenceEquals(player.Creature, Owner))
        {
            return;
        }

        // 先判定灵术（只认回合开始时已有的灵能），再发放 2 点灵能。
        // 本能力自己产出的灵能不抵扣自己的灵术门槛，与卡牌通用口径一致。
        var barrier = Math.Max(6, (int)Amount);
        await MyCharacterMechanics.TrySpendSpiritForPower(
            choiceContext,
            player,
            3,
            barrier,
            async scaledBarrier =>
            {
                await MyCharacterMechanics.GainSpiritBarrier(choiceContext, player, scaledBarrier, null);
                await CardPileCmd.Draw(choiceContext, 1, player, false);
            });

        MyCharacterMechanics.GainSpirit(player, 2);
    }
}

/// <summary>
/// #90《灵界侦探社》：每回合开始时获得 1 点线索与 1 点灵能；
/// 每当你触发【推演】或【灵术】时，获得 <c>Barrier</c> 层灵障，
/// 且每回合首次触发时额外获得 <c>Strength</c> 点力量（仅本回合）。
///
/// 触发点由 <see cref="MyCharacterMechanics"/> 在推演/灵术成功后调用。
/// </summary>
public sealed class SpiritDetectiveAgencyPower : MyCharacterPower
{
    private bool _strengthUsedThisTurn;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Barrier", 2),
        new DynamicVar("Strength", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "灵界侦探社",
            "每回合开始时，获得 1 点线索与 1 点灵能；每当你触发推演或灵术时，获得 {Barrier} 层灵障，每回合首次触发时额外获得 {Strength} 点力量（仅本回合）。",
            "每回合开始时，获得 1 点线索与 1 点灵能；每当你触发推演或灵术时，获得 {Barrier} 层灵障，每回合首次触发时额外获得 {Strength} 点力量（仅本回合）。"),
        _ => new PowerLoc(
            "Spirit Detective Agency",
            "At the start of each turn, gain 1 Clue and 1 Spirit. Whenever you trigger Predict or Spiritcraft, gain {Barrier} Spirit Barrier, and the first time each turn also gain {Strength} Strength this turn.",
            "At the start of each turn, gain 1 Clue and 1 Spirit. Whenever you trigger Predict or Spiritcraft, gain {Barrier} Spirit Barrier, and the first time each turn also gain {Strength} Strength this turn.")
    };

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!ReferenceEquals(player.Creature, Owner))
        {
            return;
        }

        _strengthUsedThisTurn = false;

        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        await MyCharacterMechanics.GainClue(choiceContext, combatState, player, 1, null);
        MyCharacterMechanics.GainSpirit(player, 1);
    }

    public static async Task OnTriggered(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature.GetPower<SpiritDetectiveAgencyPower>() is not { } power)
        {
            return;
        }

        await MyCharacterMechanics.GainSpiritBarrier(
            choiceContext,
            player,
            power.DynamicVars["Barrier"].IntValue,
            null);

        if (power._strengthUsedThisTurn)
        {
            return;
        }

        power._strengthUsedThisTurn = true;
        var strength = power.DynamicVars["Strength"].IntValue;
        await PowerCmd.Apply<StrengthPower>(
            choiceContext,
            player.Creature,
            strength,
            player.Creature,
            null);
        await PowerCmd.Apply<TempStrengthSweepPower>(
            choiceContext,
            player.Creature,
            strength,
            player.Creature,
            null);
    }
}
