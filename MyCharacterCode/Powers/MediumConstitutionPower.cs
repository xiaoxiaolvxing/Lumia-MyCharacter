using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #49《通灵体质》：
/// 1) 每当你进入【降灵】时，额外获得 {Spirit} 点灵能；
/// 2) 你的【灵障】每次抵消伤害时，对攻击者施加 {Haunting} 层灵祟。
///
/// 第 2 条依赖 <see cref="SpiritBarrierPower"/> 在抵消伤害后上报，
/// 这里只负责按配置值施加灵祟。
/// </summary>
public sealed class MediumConstitutionPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Spirit", 1),
        new DynamicVar("Haunting", 2)
    ];

    public int SpiritOnSeance => DynamicVars["Spirit"].IntValue;

    public int HauntingOnBarrier => DynamicVars["Haunting"].IntValue;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "通灵体质",
            "每当你进入降灵时，额外获得 {Spirit} 点灵能；你的灵障每次抵消伤害时，对攻击者施加 {Haunting} 层灵祟。",
            "每当你进入降灵时，额外获得 {Spirit} 点灵能；你的灵障每次抵消伤害时，对攻击者施加 {Haunting} 层灵祟。"),
        _ => new PowerLoc(
            "Medium Constitution",
            "Whenever you enter Seance, gain {Spirit} Spirit. Whenever your Spirit Barrier prevents damage, apply {Haunting} Haunting to the attacker.",
            "Whenever you enter Seance, gain {Spirit} Spirit. Whenever your Spirit Barrier prevents damage, apply {Haunting} Haunting to the attacker.")
    };

    /// <summary>进入【降灵】时的额外灵能。由 <see cref="MyCharacterMechanics.EnterSeance"/> 调用。</summary>
    public static async Task OnSeanceEntered(PlayerChoiceContext choiceContext, Player player)
    {
        var power = player.Creature.GetPower<MediumConstitutionPower>();
        if (power is null)
        {
            return;
        }

        MyCharacterMechanics.GainSpirit(player, power.SpiritOnSeance);
        await Task.CompletedTask;
    }

    /// <summary>灵障抵消伤害后，对攻击者施加灵祟。</summary>
    public static async Task OnBarrierAbsorbed(
        PlayerChoiceContext choiceContext,
        Player player,
        Creature? attacker)
    {
        var power = player.Creature.GetPower<MediumConstitutionPower>();
        if (power is null || attacker is null || !attacker.IsAlive)
        {
            return;
        }

        await MyCharacterMechanics.ApplyHaunting(
            choiceContext,
            attacker,
            power.HauntingOnBarrier,
            player.Creature,
            null);
    }
}
