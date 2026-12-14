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
/// #68《万灵归宗》：
/// 1) 每回合开始时获得灵能与灵障；
/// 2) 处于【降灵】期间，每打出一张带【灵术】的牌，对所有敌人施加灵祟。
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
            "每回合开始时获得 {Spirit} 点灵能与 {Barrier} 层灵障；处于降灵期间，你每打出一张带灵术的牌，对所有敌人施加 {Haunting} 层灵祟。",
            "每回合开始时获得 {Spirit} 点灵能与 {Barrier} 层灵障；处于降灵期间，你每打出一张带灵术的牌，对所有敌人施加 {Haunting} 层灵祟。"),
        _ => new PowerLoc(
            "All Spirits Return",
            "At the start of each turn, gain {Spirit} Spirit and {Barrier} Spirit Barrier. While in Seance, playing a Spiritcraft card applies {Haunting} Haunting to ALL enemies.",
            "At the start of each turn, gain {Spirit} Spirit and {Barrier} Spirit Barrier. While in Seance, playing a Spiritcraft card applies {Haunting} Haunting to ALL enemies.")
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

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (!ReferenceEquals(cardPlay.Player.Creature, Owner))
        {
            return;
        }

        if (cardPlay.Card is not ISpiritSkillCard)
        {
            return;
        }

        if (!LumiaStance.InSeance(cardPlay.Player))
        {
            return;
        }

        var combatState = cardPlay.Card.CombatState;
        if (combatState is null)
        {
            return;
        }

        await MyCharacterMechanics.ApplyHauntingToAll(
            choiceContext,
            combatState.Enemies.ToList(),
            DynamicVars["Haunting"].IntValue,
            Owner,
            cardPlay.Card);
    }
}
