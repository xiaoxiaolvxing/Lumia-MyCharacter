using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;

namespace MyCharacter.MyCharacterCode.Mechanics;

/// <summary>
/// 【推演】与【灵术】的悬停说明。
///
/// 这两个是本职业的自定义关键字，没有对应的 <see cref="MegaCrit.Sts2.Core.Entities.Cards.CardKeyword"/> 枚举值，
/// 所以不能像【易伤】【虚弱】那样自动生成提示。这里手工构造
/// <see cref="HoverTip"/>，文案走 <c>static_hover_tips</c> 本地化表
/// （与【线索】【灵能】资源提示同一张表，见 localization/&lt;lang&gt;/static_hover_tips.json）。
///
/// 缓存成静态字段：HoverTip 是 struct，但每次悬停都重新构造并查表没必要，
/// 且同一张提示复用同一个 Id 还能让引擎的 <c>RemoveDupes</c> 正确去重。
/// </summary>
public static class LumiaKeywordTips
{
    /// <summary>【推演 X】：线索够才扣点并结算后续。</summary>
    public static IHoverTip Predict { get; } = new HoverTip(
        new LocString("static_hover_tips", "MYCHARACTER-PREDICT.title"),
        new LocString("static_hover_tips", "MYCHARACTER-PREDICT.description"));

    /// <summary>【灵术 X】：灵能够才扣点并结算后续。</summary>
    public static IHoverTip Spiritcraft { get; } = new HoverTip(
        new LocString("static_hover_tips", "MYCHARACTER-SPIRITCRAFT.title"),
        new LocString("static_hover_tips", "MYCHARACTER-SPIRITCRAFT.description"));

    /// <summary>【明察】：进入条件与每回合一次的限制。</summary>
    public static IHoverTip Insight { get; } = new HoverTip(
        new LocString("static_hover_tips", "MYCHARACTER-INSIGHT.title"),
        new LocString("static_hover_tips", "MYCHARACTER-INSIGHT.description"));

    /// <summary>【降灵】：进入规则与每回合一次的限制。</summary>
    public static IHoverTip Seance { get; } = new HoverTip(
        new LocString("static_hover_tips", "MYCHARACTER-SEANCE.title"),
        new LocString("static_hover_tips", "MYCHARACTER-SEANCE.description"));

    /// <summary>【新手路线】：初始基础牌上的第一局玩法提示。</summary>
    public static IHoverTip Beginner { get; } = new HoverTip(
        new LocString("static_hover_tips", "MYCHARACTER-BEGINNER.title"),
        new LocString("static_hover_tips", "MYCHARACTER-BEGINNER.description"));
}
