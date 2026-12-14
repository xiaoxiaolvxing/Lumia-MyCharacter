using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Resources;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Mechanics;

/// <summary>
/// 【降灵】三选一候选牌池的筛选规则。
///
/// 规则（按用户最新要求，取代原先的硬编码白名单）：
///   1. **入池**：需要消耗【灵能】的牌 —— 即「卡牌灵能费用 &gt; 0」**或**「带【灵术】词条」；
///   2. **排除能力牌**（<see cref="CardType.Power"/>）：三选一给的是本回合临时牌，
///      能力牌会永久挂 Power，语义不成立；
///   3. **排除形态切换牌**（<see cref="IStanceSwitcherCard"/>）：切态牌会把刚进入的姿态顶掉。
///
/// 说明：本职业「需要消耗灵能」有两条实现路径——
///   * 卡牌费用：<c>CustomResources&lt;SpiritResource&gt;.SetCanonicalCost</c>（#05、#41）；
///   * 关键词消耗：【灵术 X】判定时才扣灵能（#13、#16 等）。
/// 因此判定条件必须是「两者取或」，只读 canonical cost 会漏掉全部灵术牌。
/// </summary>
internal static class SeanceCandidatePool
{
    /// <summary>该卡是否属于【降灵】三选一候选池。</summary>
    public static bool Contains(CardModel card)
    {
        if (card.Type == CardType.Power)
        {
            return false;
        }

        if (card is IStanceSwitcherCard)
        {
            return false;
        }

        return CostsSpirit(card) || card is ISpiritSkillCard;
    }

    /// <summary>卡牌是否设置了大于 0 的灵能费用（未设置时为 -1）。</summary>
    private static bool CostsSpirit(CardModel card) =>
        CustomResources<SpiritResource>.CanonicalCost(card) > 0;
}
