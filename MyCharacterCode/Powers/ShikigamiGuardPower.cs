using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #45《式神护法》：本回合每当你受到敌人攻击时，
/// 对攻击者施加 <see cref="PowerModel.Amount"/> 层灵祟并反击 <c>Damage</c> 点伤害。
/// 回合结束时移除。
/// </summary>
public sealed class ShikigamiGuardPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Damage", 4)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "式神护法",
            "本回合每当你受到敌人攻击时，对攻击者施加 {Amount} 层灵祟并反击 {Damage} 点伤害。",
            "本回合每当你受到敌人攻击时，对攻击者施加 {Amount} 层灵祟并反击 {Damage} 点伤害。"),
        _ => new PowerLoc(
            "Shikigami Guard",
            "Whenever you are attacked this turn, apply {Amount} Haunting to the attacker and deal {Damage} damage back.",
            "Whenever you are attacked this turn, apply {Amount} Haunting to the attacker and deal {Damage} damage back.")
    };

    public override async Task AfterDamageReceived(
        PlayerChoiceContext choiceContext,
        Creature target,
        MegaCrit.Sts2.Core.Entities.Creatures.DamageResult result,
        ValueProp props,
        Creature? dealer,
        MegaCrit.Sts2.Core.Models.CardModel? cardSource)
    {
        if (!ReferenceEquals(target, Owner) || dealer is null || !dealer.IsAlive)
        {
            return;
        }

        if (!props.HasFlag(ValueProp.Move))
        {
            return;
        }

        await MyCharacterMechanics.ApplyHaunting(choiceContext, dealer, Amount, Owner, null);

        if (dealer.IsAlive)
        {
            await CreatureCmd.Damage(
                choiceContext,
                dealer,
                DynamicVars["Damage"].IntValue,
                DamageProps.nonCardUnpowered,
                null,
                null);
        }
    }

    /// <summary>
    /// 对齐原版火焰屏障的生命周期：敌方回合结束时才移除——
    /// 必须活过怪物的攻击阶段，「本回合每当受到敌人攻击」的反伤才有机会触发。
    /// （此前在玩家回合末就自删，属 bug。）
    /// </summary>
    public override Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        MegaCrit.Sts2.Core.Combat.CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (Owner.Side != side)
        {
            return PowerCmd.Remove(this);
        }

        return Task.CompletedTask;
    }
}
