using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #53《迷糊助手》：在你的回合内，每当你弃掉一张牌时，
/// 对随机敌人造成 <see cref="PowerModel.Amount"/> 点伤害（伤害值由 DynamicVars 提供），
/// 并获得灵障。
/// </summary>
public sealed class ClumsyAssistantPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Damage", 4),
        new DynamicVar("Barrier", 3)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "迷糊助手",
            "在你的回合内，每当你弃掉一张牌时，对随机敌人造成 {Damage} 点伤害并获得 {Barrier} 层灵障。",
            "在你的回合内，每当你弃掉一张牌时，对随机敌人造成 {Damage} 点伤害并获得 {Barrier} 层灵障。"),
        _ => new PowerLoc(
            "Clumsy Assistant",
            "Whenever you discard a card during your turn, deal {Damage} damage to a random enemy and gain {Barrier} Spirit Barrier.",
            "Whenever you discard a card during your turn, deal {Damage} damage to a random enemy and gain {Barrier} Spirit Barrier.")
    };

    public override async Task AfterCardDiscarded(PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Models.CardModel card)
    {
        if (Owner.Player is not { } player || player.PlayerCombatState is null)
        {
            return;
        }

        if (player.PlayerCombatState.Phase == MegaCrit.Sts2.Core.Combat.PlayerTurnPhase.None)
        {
            return;
        }

        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        // 先结算自身收益（灵障），再打反伤伤害：与灵障反击同理，
        // 嵌套伤害管线内的后续步骤可能被外层结算收尾干扰，先落稳自身效果。
        await MyCharacterMechanics.GainSpiritBarrier(
            choiceContext,
            player,
            DynamicVars["Barrier"].IntValue,
            null);

        var living = combatState.Enemies.Where(e => e.IsAlive).ToList();
        var target = player.RunState.Rng.CombatTargets.NextItem(living);
        if (target is not null)
        {
            await CreatureCmd.Damage(
                choiceContext,
                target,
                DynamicVars["Damage"].BaseValue,
                DamageProps.nonCardUnpowered,
                null,
                null);
        }
    }
}
