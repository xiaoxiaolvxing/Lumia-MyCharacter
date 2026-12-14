using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #59《怪谈专栏》：每当你进入【明察】或【降灵】时，
/// 对所有敌人造成伤害并施加灵祟。
///
/// 由 <see cref="MyCharacterMechanics.EnterInsight"/> 与
/// <see cref="MyCharacterMechanics.EnterSeance"/> 主动调用 <see cref="Trigger"/>。
/// </summary>
public sealed class GhostStoryColumnPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Damage", 5),
        new DynamicVar("Haunting", 3)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "怪谈专栏",
            "每当你进入明察或降灵时，对所有敌人造成 {Damage} 点伤害并施加 {Haunting} 层灵祟。",
            "每当你进入明察或降灵时，对所有敌人造成 {Damage} 点伤害并施加 {Haunting} 层灵祟。"),
        _ => new PowerLoc(
            "Ghost Story Column",
            "Whenever you enter Insight or Seance, deal {Damage} damage to ALL enemies and apply {Haunting} Haunting.",
            "Whenever you enter Insight or Seance, deal {Damage} damage to ALL enemies and apply {Haunting} Haunting.")
    };

    public static async Task Trigger(PlayerChoiceContext choiceContext, Player player)
    {
        var power = player.Creature.GetPower<GhostStoryColumnPower>();
        if (power is null)
        {
            return;
        }

        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        var enemies = combatState.Enemies.Where(e => e.IsAlive).ToList();
        foreach (var enemy in enemies)
        {
            await CreatureCmd.Damage(
                choiceContext,
                enemy,
                power.DynamicVars["Damage"].BaseValue,
                DamageProps.nonCardUnpowered,
                null,
                null);
        }

        await MyCharacterMechanics.ApplyHauntingToAll(
            choiceContext,
            enemies,
            power.DynamicVars["Haunting"].IntValue,
            player.Creature,
            null);
    }
}
