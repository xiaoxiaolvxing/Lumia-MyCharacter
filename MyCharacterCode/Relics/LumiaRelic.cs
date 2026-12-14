using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MyCharacter.MyCharacterCode.Powers;

namespace MyCharacter.MyCharacterCode.Relics;

/// <summary>
/// 本职业遗物基类，提供机制层可查询的修正入口。
///
/// 为什么用虚方法而不是静态事件：机制层（<see cref="MyCharacterMechanics"/>）需要按
/// <b>当前玩家</b> 查询遗物效果。多玩家/读档时静态引用会指向错误的实例，
/// 而 <c>player.Relics</c> 永远是该玩家自己的那一份。
/// </summary>
public abstract class LumiaRelic : MyCharacterRelic
{
    /// <summary>
    /// 【明察】自动进入的线索门槛修正，语义为**增减量**（相对 <c>DefaultInsightThreshold</c>）。
    /// 多个遗物同时生效时由 <see cref="MyCharacterMechanics.InsightThreshold"/> 累加。
    /// 《真理天平》−1、《神探徽章》+2。
    /// </summary>
    public virtual int ModifyInsightThreshold(Player player) => 0;

    /// <summary>【降灵】三选一候选数量修正（《灵界名片》+1）。</summary>
    public virtual int ModifySeanceCandidateCount(Player player, int count) => count;

    /// <summary>【降灵】入场灵障层数修正（《灵界名片》+2）。</summary>
    public virtual int ModifySeanceEntryBarrier(Player player, int barrier) => barrier;

    /// <summary>【降灵】衍生牌是否去掉【虚无】（《幽冥同行》升级版）。</summary>
    public virtual bool SeanceCardsSkipEthereal(Player player) => false;

    /// <summary>处于【明察】时攻击伤害的额外加成（《真理天平》+3）。</summary>
    public virtual int InsightAttackBonus(Player player) => 0;

    /// <summary>消费互生触发时的回调（《阴阳折扇》）。</summary>
    public virtual Task OnMutualConsumption(PlayerChoiceContext choiceContext, Player player) => Task.CompletedTask;

    /// <summary>进入姿态时的回调（《裂纹放大镜》等）。</summary>
    public virtual Task OnStanceEntered(PlayerChoiceContext choiceContext, Player player, bool insight)
        => Task.CompletedTask;

    /// <summary>随机弃牌时的回调（《薄荷提神糖》）。</summary>
    public virtual Task OnRandomDiscard(PlayerChoiceContext choiceContext, Player player)
        => Task.CompletedTask;

    /// <summary>获得灵障时的回调（《除灵贴纸》）。</summary>
    public virtual Task OnSpiritBarrierGained(PlayerChoiceContext choiceContext, Player player, int amount)
        => Task.CompletedTask;

    /// <summary>遍历玩家身上的本职业遗物。</summary>
    public static IEnumerable<LumiaRelic> Of(Player player) =>
        player.Relics.OfType<LumiaRelic>();
}
