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
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #85《灵障反击》：本回合每当灵障抵消伤害时，对攻击者造成 <see cref="PowerModel.Amount"/> 点伤害
/// 并施加 <c>Haunting</c> 层【灵祟】。
/// </summary>
public sealed class BarrierCounterPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Haunting", 2)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "灵障反击",
            "本回合每当你的灵障抵消伤害时，对攻击者造成 {Amount} 点伤害并施加 {Haunting} 层灵祟。",
            "本回合每当你的灵障抵消伤害时，对攻击者造成 {Amount} 点伤害并施加 {Haunting} 层灵祟。"),
        _ => new PowerLoc(
            "Barrier Counter",
            "This turn, whenever your Spirit Barrier prevents damage, deal {Amount} damage to the attacker and apply {Haunting} Haunting.",
            "This turn, whenever your Spirit Barrier prevents damage, deal {Amount} damage to the attacker and apply {Haunting} Haunting.")
    };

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

        // 先施加灵祟，再打反伤伤害：反伤伤害是嵌套在敌人攻击结算管线里的
        // 一次完整伤害流程，若先打伤害、后施加灵祟，施加步骤可能被外层管线
        // 的收尾干扰；先上灵祟可确保两段效果都稳定落地。
        // （反伤若直接击杀攻击者，灵祟随死亡自然无效，无副作用。）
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
