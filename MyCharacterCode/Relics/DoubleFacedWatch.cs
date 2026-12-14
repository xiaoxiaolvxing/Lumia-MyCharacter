using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Hooks;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Resources;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MyCharacter.MyCharacterCode.Powers;

namespace MyCharacter.MyCharacterCode.Relics;

/// <summary>
/// 初始遗物《双面怀表》。
///
/// 注意：消费互生（消耗 >= 2 点线索返 1 灵能 / 消耗 >= 2 点灵能返 1 线索）
/// 由 <see cref="MyCharacterMechanics.SpendClue"/> / <see cref="MyCharacterMechanics.SpendSpirit"/>
/// 统一处理，是**全局规则**，不属于本遗物的效果。
///
/// 本遗物最初还额外实现了 <c>IAfterSpendResource&lt;T&gt;</c> 再返还一次，
/// 但那会在全局规则之外**重复返还**（资源扣减后该接口同样会被派发），
/// 等于把消费互生翻倍，违反规范 2.2。因此这里只保留「战斗开始给资源」。
/// </summary>
public sealed class DoubleFacedWatch : MyCharacterRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    /// <summary>
    /// 《双面怀表》的「升级形态」——《双面怀表·觉醒》（R10）。
    ///
    /// 这是 BaseLib 提供的初始遗物升级入口：原版《奥罗巴斯之触》
    /// （<c>TouchOfOrobas.GetUpgradedStarterRelic</c>）被
    /// <c>BaseLib.Patches.Content.StarterUpgradePatches</c> 前缀补丁，
    /// 自定义遗物改走本方法。返回 null 表示「本遗物没有升级形态」，
    /// 原版会回退到《圆环》(Circlet)。
    ///
    /// 因此 R10 的「替换 R01」由事件《奥罗巴斯之触》驱动，不是开局自动替换。
    ///
    /// 返回**规范化模型**而非 <c>ToMutable()</c> 副本：调用方
    /// （<c>TouchOfOrobas.SetupForPlayer</c>）只读取 <c>.Id</c>，
    /// 真正实例化发生在 <c>TouchOfOrobas.AfterObtained</c> 的 <c>ToMutable()</c> 里。
    /// </summary>
    public override RelicModel? GetUpgradeReplacement() =>
        ModelDb.Relic<AwakenedWatch>();

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "双面怀表",
            "每场战斗开始时，获得 2 点线索与 1 点灵能。",
            "表盘背面刻着早已停摆的指针，另一面却总在靠近怪异之物时微微发烫。露弥娅说这是祖传法器，虽然她其实是在跳蚤市场花了三枚铜板淘来的。"),
        _ => new RelicLoc(
            "Double-Faced Pocket Watch",
            "At the start of each combat, gain 2 Clue and 1 Spirit.",
            "One face records the case. The other points toward the spirit realm.",
            ("smartDescription", "At the start of each combat, gain 2 Clue and 1 Spirit."),
            ("flavor", "It grows warm near anything unusual."))
    };

    public override Task BeforeCombatStart()
    {
        var combatState = Owner.PlayerCombatState;
        if (combatState is null)
        {
            return Task.CompletedTask;
        }

        combatState.GetResource<ClueResource>().ModifyAmount(2);
        combatState.GetResource<SpiritResource>().ModifyAmount(1);
        return Task.CompletedTask;
    }
}
