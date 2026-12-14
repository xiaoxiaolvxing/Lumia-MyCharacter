using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #50《双界回响》：消费互生触发时额外返还 1 点对应资源，并抽 1 张牌
/// （每回合最多 <see cref="PowerModel.Amount"/> 次抽牌）。
///
/// 挂钩点：由 <see cref="MyCharacterMechanics.DispatchMutualConsumption"/> 统一回调。
///
/// ⚠️ 这里**不能**实现 <c>IAfterSpendResource&lt;T&gt;</c>。
/// 消费互生本身是全局规则（规范 2.2），已在 <see cref="MyCharacterMechanics.SpendClue"/> /
/// <see cref="MyCharacterMechanics.SpendSpirit"/> 里返还过一次；而该接口在**每一次**
/// <c>CustomResource.Spend</c> 之后都会派发，包括卡牌费用结算
/// （<c>CustomResources&lt;T&gt;.Spend</c> → <c>Spend&lt;T&gt;</c> → 派发）与
/// <c>ClueChain</c> / <c>EvidenceLockdown</c> / <c>HypothesisCheck</c> 三张直连卡。
/// 两边各返还一次就是《双面怀表》踩过的「双倍返还」坑（HANDOFF §0-Z 第 5 条）。
/// </summary>
public sealed class DualWorldEchoPower : MyCharacterPower
{
    private int _drawsThisTurn;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "双界回响",
            "每当触发消费互生时，额外多返还 1 点对应资源，并抽 1 张牌（每回合最多 {Amount} 次抽牌）。",
            "每当触发消费互生时，额外多返还 1 点对应资源，并抽 1 张牌（每回合最多 {Amount} 次抽牌）。"),
        _ => new PowerLoc(
            "Dual-World Echo",
            "Whenever mutual consumption triggers, refund 1 extra of that resource and draw 1 card (up to {Amount} draws per turn).",
            "Whenever mutual consumption triggers, refund 1 extra of that resource and draw 1 card (up to {Amount} draws per turn).")
    };

    /// <summary>
    /// 消费互生回调。由 <see cref="MyCharacterMechanics.DispatchMutualConsumption"/> 调用，
    /// 只在**真正触发消费互生**（实际扣点且 >= 2）时执行一次。
    /// </summary>
    public static async Task OnMutualConsumption(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        Player player,
        bool isClue,
        AbstractModel? source)
    {
        if (player.Creature.GetPower<DualWorldEchoPower>() is not { } power)
        {
            return;
        }

        // 额外返还 1 点对应资源：消耗线索返灵能，消耗灵能返线索。
        if (isClue)
        {
            MyCharacterMechanics.GainSpirit(player, 1);
        }
        else
        {
            await MyCharacterMechanics.GainClueFromHook(combatState, player, source ?? power);
        }

        if (power._drawsThisTurn >= power.Amount)
        {
            return;
        }

        power._drawsThisTurn++;
        await CardPileCmd.Draw(choiceContext, 1, player, false);
    }

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (ReferenceEquals(player.Creature, Owner))
        {
            _drawsThisTurn = 0;
        }

        return Task.CompletedTask;
    }
}
