using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #67《不灭灵域》：本场战斗每回合开始时自动获得 <see cref="PowerModel.Amount"/> 层灵障。
/// </summary>
public sealed class ImmortalSpiritDomainPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "不灭灵域",
            "每回合开始时获得 {Amount} 层灵障。",
            "每回合开始时获得 {Amount} 层灵障。"),
        _ => new PowerLoc(
            "Immortal Spirit Domain",
            "At the start of each turn, gain {Amount} Spirit Barrier.",
            "At the start of each turn, gain {Amount} Spirit Barrier.")
    };

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!ReferenceEquals(player.Creature, Owner))
        {
            return;
        }

        await MyCharacterMechanics.GainSpiritBarrier(choiceContext, player, Amount, null);
    }
}

/// <summary>
/// #68《万灵归宗》：每回合开始时获得灵能与灵障；处于【降灵】时，本回合首次成功灵术后对所有敌人施加灵祟。
/// </summary>
public sealed class AllSpiritsReturnPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Spirit", 2),
        new DynamicVar("Barrier", 3),
        new DynamicVar("Haunting", 4)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "万灵归宗",
            "每回合开始时获得 {Spirit} 点灵能与 {Barrier} 层灵障；每回合首次成功触发灵术时，若当时处于降灵，对所有存活敌人施加 {Haunting} 层灵祟。",
            "每回合开始时获得 {Spirit} 点灵能与 {Barrier} 层灵障；每回合首次成功触发灵术时，若当时处于降灵，对所有存活敌人施加 {Haunting} 层灵祟。"),
        _ => new PowerLoc(
            "All Spirits Return",
            "At the start of each turn, gain {Spirit} Spirit and {Barrier} Spirit Barrier. The first successful Spiritcraft each turn applies {Haunting} Haunting to all living enemies if you were in Seance.",
            "At the start of each turn, gain {Spirit} Spirit and {Barrier} Spirit Barrier. The first successful Spiritcraft each turn applies {Haunting} Haunting to all living enemies if you were in Seance.")
    };

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!ReferenceEquals(player.Creature, Owner))
        {
            return;
        }

        MyCharacterMechanics.GainSpirit(player, DynamicVars["Spirit"].IntValue);
        await MyCharacterMechanics.GainSpiritBarrier(choiceContext, player, DynamicVars["Barrier"].IntValue, null);
    }

    /// <summary>由 TrySpiritcraft 在成功结算后调用，而非仅凭打出带灵术关键词的牌触发。</summary>
    public static async Task OnSpiritcraftSucceeded(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel source,
        bool wasInSeance)
    {
        var power = player.Creature.GetPower<AllSpiritsReturnPower>();
        var state = LumiaCombatState.TryGet(player);
        if (power is null || !wasInSeance || state is null || state.AllSpiritsReturnTriggeredThisTurn)
        {
            return;
        }

        state.AllSpiritsReturnTriggeredThisTurn = true;
        var combatState = source.CombatState;
        if (combatState is null)
        {
            return;
        }

        await MyCharacterMechanics.ApplyHauntingToAll(
            choiceContext,
            combatState.Enemies,
            power.DynamicVars["Haunting"].IntValue,
            power.Owner,
            source);
    }
}
