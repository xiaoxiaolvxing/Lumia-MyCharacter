using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MyCharacter.MyCharacterCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace MyCharacter.MyCharacterCode.Powers;

// 通用临时属性方案（自给增益）：先把真实 StrengthPower / DexterityPower 当正常加成
// 直接加上，再用隐藏的 TempStrengthSweepPower / TempDexteritySweepPower 在回合结束
// 扣除对应点数。临时负力量（对敌）使用原版 DarkShacklesPower，活力使用原版 VigorPower。
// 这里只保留原版没有对应实现的重放标记与重放 Power。

/// <summary>
/// 标记「某张具体卡牌下一次打出时额外重放 1 次」（#77《灵界口供》升级后）。
/// 用 <see cref="SpireField{TKey,TVal}"/> 挂在卡牌实例上，随卡牌生命周期回收。
/// </summary>
public static class ReplayTracker
{
    private static readonly SpireField<CardModel, bool> Marked = new(() => false);

    public static void Mark(CardModel card) => Marked[card] = true;

    public static bool IsMarked(CardModel card) => Marked[card];

    public static void Clear(CardModel card) => Marked[card] = false;
}

/// <summary>
/// 让被 <see cref="ReplayTracker"/> 标记的卡牌下一次打出时额外重放 1 次。
/// 与《逻辑闭环》同款：<c>ModifyCardPlayCount</c> 预览期也会调用，所以只读标记不改状态，
/// 真正的消耗放在 <c>AfterModifyingCardPlayCount</c>。
/// </summary>
public sealed class SpiritReplayPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "重放",
            "被标记的牌下一次打出时额外重放 1 次。",
            "被标记的牌下一次打出时额外重放 1 次。"),
        _ => new PowerLoc(
            "Replay",
            "The marked card is played one additional time.",
            "The marked card is played one additional time.")
    };

    public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
    {
        if (!ReplayTracker.IsMarked(card))
        {
            return playCount;
        }

        if (card.Owner?.Creature != Owner)
        {
            return playCount;
        }

        return playCount + 1;
    }

    public override Task AfterModifyingCardPlayCount(CardModel card)
    {
        if (!ReplayTracker.IsMarked(card))
        {
            return Task.CompletedTask;
        }

        ReplayTracker.Clear(card);
        return PowerCmd.Decrement(this);
    }
}

/// <summary>
/// 临时属性回收标记（不在状态栏显示）。
/// 卡牌先把力量/敏捷当作正常加成直接加上（原版 <see cref="StrengthPower"/> /
/// <see cref="DexterityPower"/>），本标记只负责在本方回合结束时扣除对应点数并自删，
/// 不参与任何数值修改、不显示任何图标。
///
/// 回收路径有两条，互为幂等：
/// ① <see cref="AfterSideTurnEnd"/> 钩子（引擎派发，部分流程可能不送达）；
/// ② <see cref="SweepNow"/>——由 TempPowerSweepPatch 在回合结算入口 /
///    下回合开始直接强制调用，不依赖钩子派发。
/// </summary>
public abstract class TempAttributeSweepPower : MyCharacterPower
{
    /// <summary>摘除/扣回是否已执行过（幂等保护，防止重复扣回）。</summary>
    private bool _swept;

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override string? CustomPackedIconPath => null;
    public override string? CustomBigIconPath => null;
    protected override bool IsVisibleInternal => false;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "临时回收",
            "本回合结束时收回临时获得的属性。",
            "本回合结束时收回临时获得的属性。"),
        _ => new PowerLoc(
            "Temp Sweep",
            "Temporary attributes are reverted at the end of this turn.",
            "Temporary attributes are reverted at the end of this turn.")
    };

    /// <summary>钩子路径：本方回合结束时由引擎派发。</summary>
    public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
        => Owner is not null && participants.Contains(Owner)
            ? SweepNow(choiceContext)
            : Task.CompletedTask;

    /// <summary>
    /// 强制回收入口（Harmony 补丁直接调用）：先同步摘除标记，再异步按
    /// min(标记点数, 当前值) 扣回真实属性，与原版 <c>TemporaryStrengthPower</c> 同序。
    /// 标记摘除即作废，多条路径重复触发只扣一次。
    /// </summary>
    public Task SweepNow(PlayerChoiceContext? choiceContext = null)
    {
        var pending = DetachPending();
        return pending > 0 && Owner is not null
            ? DeductPending(pending, choiceContext)
            : Task.CompletedTask;
    }

    /// <summary>
    /// 同步摘除标记并返回待扣回点数；重复调用幂等（只有首次返回点数）。
    /// 本环境的 Harmony 前缀不支持 Task 返回，因此补丁前缀在同步段先摘除全部标记——
    /// 避免在引擎钩子遍历中移除 Power 导致后续监听者被跳过
    /// （一次挂多个临时 buff 时部分标记漏回收、属性变永久的根因）。
    /// </summary>
    public int DetachPending()
    {
        if (_swept)
        {
            return 0;
        }

        _swept = true;
        var pending = Math.Max(0, Amount);
        try
        {
            if (Owner is not null && Owner.Powers.Contains(this))
            {
                RemoveInternal();
            }
        }
        catch
        {
            // 战斗已结束等场景下模型可能不可变；此时标记已无回收意义。
        }

        return pending;
    }

    /// <summary>摘除标记后异步补做扣回。</summary>
    public Task DeductPending(int pending, PlayerChoiceContext? choiceContext = null)
        => Owner is null || pending <= 0
            ? Task.CompletedTask
            : DoDeduct(pending, choiceContext ?? new ThrowingPlayerChoiceContext());

    /// <summary>具体扣回哪种真实属性，由子类指定。</summary>
    protected abstract Task DoDeduct(int pending, PlayerChoiceContext choiceContext);

    /// <summary>扣回实现：按 min(标记点数, 当前值) 对真实属性 Apply 负值（原版同序）。</summary>
    protected async Task Deduct<TReal>(int pending, PlayerChoiceContext choiceContext)
        where TReal : PowerModel
    {
        if (Owner is null)
        {
            return;
        }

        var real = Owner.GetPower<TReal>();
        if (real is null || real.Amount <= 0)
        {
            return;
        }

        await PowerCmd.Apply<TReal>(choiceContext, Owner, -Math.Min(pending, real.Amount), Owner, null);
    }
}

/// <summary>临时力量的回合结束回收标记（驱邪重击、灵界侦探社）。</summary>
public sealed class TempStrengthSweepPower : TempAttributeSweepPower
{
    protected override Task DoDeduct(int pending, PlayerChoiceContext choiceContext)
        => Deduct<StrengthPower>(pending, choiceContext);
}

/// <summary>临时敏捷的回合结束回收标记（纸符结界）。</summary>
public sealed class TempDexteritySweepPower : TempAttributeSweepPower
{
    protected override Task DoDeduct(int pending, PlayerChoiceContext choiceContext)
        => Deduct<DexterityPower>(pending, choiceContext);
}
