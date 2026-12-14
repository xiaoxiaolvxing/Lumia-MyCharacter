using MegaCrit.Sts2.Core.Entities.Players;

namespace MyCharacter.MyCharacterCode.Mechanics;

/// <summary>
/// 露弥娅的双姿态查询入口。
///
/// 【明察】= <see cref="Powers.InsightPower"/>，【降灵】= <see cref="Powers.SeancePower"/>。
/// 两者默认互斥，但《表里双生》/《昼夜连勤》可以临时解除互斥。
/// 所有"是否处于某姿态"的判断都应走这里，不要直接 GetPower，否则解除互斥的牌会失效。
/// </summary>
public static class LumiaStance
{
    public static bool InInsight(Player player) =>
        player.Creature.GetPower<Powers.InsightPower>() is not null;

    public static bool InSeance(Player player) =>
        player.Creature.GetPower<Powers.SeancePower>() is not null;

    public static bool InAnyStance(Player player) => InInsight(player) || InSeance(player);
}
