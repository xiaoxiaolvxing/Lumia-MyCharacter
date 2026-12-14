using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #82《祟影随行》：每当一名敌人死亡时，若其身上带有【灵祟】，
/// 对所有敌人施加 <see cref="PowerModel.Amount"/> 层灵祟（可连续触发）。
/// 升级后每次触发额外获得 <c>Spirit</c> 点灵能。
///
/// 连续触发靠递归深度保护：每次施加后重新检查存活敌人的即死条件，
/// 死亡的敌人会再次进入本钩子，直到没有新的死亡为止。
/// </summary>
public sealed class HauntingShadowPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Spirit", 0)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "祟影随行",
            "每当一名敌人死亡时，若其身上带有灵祟，对所有敌人施加 {Amount} 层灵祟，并获得 {Spirit} 点灵能。",
            "每当一名敌人死亡时，若其身上带有灵祟，对所有敌人施加 {Amount} 层灵祟，并获得 {Spirit} 点灵能。"),
        _ => new PowerLoc(
            "Haunting Shadow",
            "Whenever an enemy dies with Haunting, apply {Amount} Haunting to ALL enemies and gain {Spirit} Spirit.",
            "Whenever an enemy dies with Haunting, apply {Amount} Haunting to ALL enemies and gain {Spirit} Spirit.")
    };

    public override async Task AfterDeath(
        PlayerChoiceContext choiceContext,
        Creature creature,
        CardModel? source,
        bool wasRemovalPrevented,
        float deathAnimLength)
    {
        if (wasRemovalPrevented)
        {
            return;
        }

        if (creature.Side != CombatSide.Enemy)
        {
            return;
        }

        var haunting = creature.GetPower<HauntingPower>();
        if (haunting is null || haunting.Amount <= 0)
        {
            return;
        }

        var combatState = Owner.CombatState;
        if (combatState is null)
        {
            return;
        }

        var targets = combatState.Enemies.Where(e => e.IsAlive).ToList();
        if (targets.Count == 0)
        {
            return;
        }

        await MyCharacterMechanics.ApplyHauntingToAll(
            choiceContext,
            targets,
            Amount,
            Owner,
            source);

        var spirit = DynamicVars["Spirit"].IntValue;
        if (spirit > 0 && Owner.Player is { } player)
        {
            MyCharacterMechanics.GainSpirit(player, spirit);
        }
    }
}
