using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;

namespace MyCharacter.MyCharacterCode.Potions;

/// <summary>
/// P01 线索显影水（普通）：立即获得 4 点【线索】并抽 1 张牌。
/// 若线索达到当前门槛则照常自动进入【明察】（由 <see cref="MyCharacterMechanics.GainClue"/> 处理）。
/// </summary>
public sealed class ClueRevealingWater() : MyCharacterPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PotionLoc(
            "线索显影水",
            "获得 4 点线索，并抽 1 张牌。",
            ("flavor", "闻起来像柠檬汽水，泼在空气里能让看不见的脚印亮得像霓虹灯。")),
        _ => new PotionLoc(
            "Clue Revealing Water",
            "Gain 4 Clue and draw 1 card.",
            ("flavor", "Smells like lemon soda. Splashed in the air, invisible footprints glow like neon."))
    };

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        var player = Owner;
        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        await MyCharacterMechanics.GainClue(choiceContext, combatState, player, 4, this);
        await CardPileCmd.Draw(choiceContext, 1, player, false);
    }
}

/// <summary>P02 浓缩灵能露（普通）：立即获得 5 点【灵能】与 5 层【灵障】。</summary>
public sealed class ConcentratedSpiritDew() : MyCharacterPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PotionLoc(
            "浓缩灵能露",
            "获得 5 点灵能与 5 层灵障。",
            ("flavor", "喝完以后头发会噼里啪啦地往天上飘，小幽灵们最喜欢凑近吸一口。")),
        _ => new PotionLoc(
            "Concentrated Spirit Dew",
            "Gain 5 Spirit and 5 Spirit Barrier.",
            ("flavor", "After drinking it her hair crackles upward. Little ghosts love to drift close and take a sniff."))
    };

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        var player = Owner;
        MyCharacterMechanics.GainSpirit(player, 5);
        await MyCharacterMechanics.GainSpiritBarrier(choiceContext, player, 5, null);
    }
}

/// <summary>
/// P03 降灵香丸（罕见）：立即进入【降灵】
/// （完整触发三选一 0 费免灵能衍生牌；机制调整后入场不再附带灵障）。
/// </summary>
public sealed class SeanceIncensePill() : MyCharacterPotion
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PotionLoc(
            "降灵香丸",
            "进入降灵（含三选一灵术衍生牌）。",
            ("flavor", "咬碎了有点辣嗓子，但能一秒把幽界专线直接拉满格。")),
        _ => new PotionLoc(
            "Seance Incense Pill",
            "Enter Seance, including the 3-card Spiritcraft choice.",
            ("flavor", "A bit harsh on the throat, but it maxes out the spirit hotline in one second."))
    };

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        await MyCharacterMechanics.EnterSeance(choiceContext, Owner, this);
    }
}
