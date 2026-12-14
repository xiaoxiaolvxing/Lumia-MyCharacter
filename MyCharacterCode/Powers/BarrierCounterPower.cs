using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #85《灵障反击》：持续至敌方回合结束；每次敌方攻击命令中，灵障首次抵消伤害时，
/// 对攻击者造成 <see cref="PowerModel.Amount"/> 点伤害并施加 <c>Haunting</c> 层【灵祟】。
/// </summary>
public sealed class BarrierCounterPower : MyCharacterPower
{
    private readonly List<AttackFrame> _attackFrames = new();

    private sealed class AttackFrame(AttackCommand command)
    {
        public AttackCommand Command { get; } = command;
        public Creature Attacker { get; } = command.Attacker!;
        public HashSet<Creature> AbsorbedAttackers { get; } = new();
    }

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Haunting", 2)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "灵障反击",
            "持续至敌方回合结束。每次敌方攻击命令中，灵障首次抵消伤害时，对攻击者造成 {Amount} 点伤害并施加 {Haunting} 层灵祟。",
            "持续至敌方回合结束。每次敌方攻击命令中，灵障首次抵消伤害时，对攻击者造成 {Amount} 点伤害并施加 {Haunting} 层灵祟。"),
        _ => new PowerLoc(
            "Barrier Counter",
            "Until the end of the enemy turn, the first time your Spirit Barrier prevents damage during each enemy attack, deal {Amount} damage to the attacker and apply {Haunting} Haunting.",
            "Until the end of the enemy turn, the first time your Spirit Barrier prevents damage during each enemy attack, deal {Amount} damage to the attacker and apply {Haunting} Haunting.")
    };

    public override Task BeforeAttack(AttackCommand command)
    {
        // Nested counterattacks can run the same hooks before this command finishes; keep a frame per command.
        _attackFrames.Add(new AttackFrame(command));
        return Task.CompletedTask;
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        var index = _attackFrames.FindLastIndex(frame => ReferenceEquals(frame.Command, command));
        if (index < 0)
        {
            return;
        }

        var frame = _attackFrames[index];
        _attackFrames.RemoveAt(index);
        if (frame.Attacker.Side == Owner.Side)
        {
            return;
        }

        foreach (var attacker in frame.AbsorbedAttackers.Where(creature => creature.IsAlive).ToList())
        {
            await ResolveCounter(choiceContext, Owner, this, attacker);
        }
    }

    /// <summary>由 <see cref="SpiritBarrierPower"/> 在抵消伤害后调用。</summary>
    public static async Task OnBarrierAbsorbed(
        PlayerChoiceContext choiceContext,
        Creature owner,
        Creature? attacker)
    {
        var power = owner.GetPower<BarrierCounterPower>();
        if (power is null || attacker is null || !attacker.IsAlive)
        {
            return;
        }

        var frame = power._attackFrames.LastOrDefault(candidate =>
            candidate.Attacker == attacker && candidate.Attacker.Side != owner.Side);
        if (frame is not null)
        {
            frame.AbsorbedAttackers.Add(attacker);
            return;
        }

        await ResolveCounter(choiceContext, owner, power, attacker);
    }

    private static async Task ResolveCounter(
        PlayerChoiceContext choiceContext,
        Creature owner,
        BarrierCounterPower power,
        Creature attacker)
    {
        if (!attacker.IsAlive)
        {
            return;
        }

        await MyCharacterMechanics.ApplyHaunting(
            choiceContext,
            attacker,
            power.DynamicVars["Haunting"].IntValue,
            owner,
            null);

        await CreatureCmd.Damage(
            choiceContext,
            attacker,
            power.Amount,
            DamageProps.nonCardUnpowered,
            null,
            null);
    }

    /// <summary>
    /// 对齐原版 <see cref="MegaCrit.Sts2.Core.Models.Powers.FlameBarrierPower"/> 的生命周期：
    /// 敌方回合结束时才移除——必须活过怪物的攻击阶段，反伤才有机会触发。
    /// （此前在玩家回合末就自删，怪物永远打不到反伤，属 bug。）
    /// </summary>
    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (Owner.Side != side)
        {
            return PowerCmd.Remove(this);
        }

        return Task.CompletedTask;
    }
}
