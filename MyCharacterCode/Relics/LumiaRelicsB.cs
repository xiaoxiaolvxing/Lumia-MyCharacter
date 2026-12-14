using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Relics;

// ---------------------------------------------------------------------------
// R08 真理天平（稀有）
// 明察门槛 8 -> 7；处于明察期间攻击伤害 +3。
// ---------------------------------------------------------------------------
public sealed class ScalesOfTruth : LumiaRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "真理天平",
            "明察的自动触发门槛降低 1 点（默认 8 → 7）；处于明察期间，你的攻击伤害额外 +3。",
            "一端称量不在场证明，一端称量灵压，但露弥娅经常用它来称布丁的分量。"),
        _ => new RelicLoc(
            "Scales of Truth",
            "Insight's Clue threshold drops by 1 (8 -> 7 by default). While in Insight, your attacks deal 3 additional damage.",
            "One pan weighs alibis, the other spiritual pressure. Lumia mostly uses it for pudding.")
    };

    public override int ModifyInsightThreshold(Player player) => -1;

    public override int InsightAttackBonus(Player player) => 3;
}

// ---------------------------------------------------------------------------
// R09 百鬼夜行灯（稀有）
// 回合结束时：若本回合未曾进入降灵，获得 2 灵能；若进入过，获得 3 层灵障。
// ---------------------------------------------------------------------------
public sealed class NightParadeLantern : LumiaRelic
{
    private bool _enteredSeanceThisTurn;

    public override RelicRarity Rarity => RelicRarity.Rare;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "百鬼夜行灯",
            "你的回合结束时：若本回合未曾进入过降灵，获得 2 点灵能；若本回合进入过降灵，获得 3 层灵障。",
            "提灯一亮，就算主人不喊口令，跟在身后的小灵体们也会自觉排好队伍。"),
        _ => new RelicLoc(
            "Night Parade Lantern",
            "At the end of your turn: if you did not enter Seance this turn, gain 2 Spirit; if you did, gain 3 Spirit Barrier.",
            "Light the lantern and the little spirits line up on their own, no orders needed.")
    };

    public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (ReferenceEquals(player.Creature, Owner.Creature))
        {
            _enteredSeanceThisTurn = false;
        }

        return Task.CompletedTask;
    }

    public override Task OnStanceEntered(PlayerChoiceContext choiceContext, Player player, bool insight)
    {
        if (!insight && ReferenceEquals(player.Creature, Owner.Creature))
        {
            _enteredSeanceThisTurn = true;
        }

        return Task.CompletedTask;
    }

    public override async Task AfterSideTurnEnd(
        PlayerChoiceContext choiceContext,
        MegaCrit.Sts2.Core.Combat.CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != MegaCrit.Sts2.Core.Combat.CombatSide.Player)
        {
            return;
        }

        if (!participants.Any(c => ReferenceEquals(c, Owner.Creature)))
        {
            return;
        }

        Flash();

        if (_enteredSeanceThisTurn)
        {
            await MyCharacterMechanics.GainSpiritBarrier(choiceContext, Owner, 3, null);
        }
        else
        {
            MyCharacterMechanics.GainSpirit(Owner, 2);
        }
    }
}

// ---------------------------------------------------------------------------
// R10 双面怀表·觉醒（Boss，替换 R01）
// 战斗开始获得 4 线索 + 3 灵能；奇数回合 +1 线索，偶数回合 +1 灵能。
//
// 「替换 R01」不是开局自动替换，而是走原版《奥罗巴斯之触》那条**初始遗物升级**通道：
//   TouchOfOrobas.SetupForPlayer  ->  GetUpgradedStarterRelic(starterRelic)
//   BaseLib 的 StarterUpgradePatches 把该方法前缀补丁到
//   CustomRelicModel.GetUpgradeReplacement()，因此本职业的 R01 只要重写该属性即可被
//   《奥罗巴斯之触》识别为「可升级的初始遗物」，玩家在事件中选择后 R10 就会顶替 R01。
// 详见 DoubleFacedWatch.GetUpgradeReplacement。
// ---------------------------------------------------------------------------
public sealed class AwakenedWatch : LumiaRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "双面怀表·觉醒",
            "替换双面怀表。每场战斗开始时获得 4 点线索与 3 点灵能；奇数回合开始获得 1 点线索，偶数回合开始获得 1 点灵能。",
            "表盘彻底裂开又重新拼合，两根指针终于顺着同一条夹缝一起转动。"),
        _ => new RelicLoc(
            "Awakened Pocket Watch",
            "Replaces the Double-Faced Pocket Watch. At the start of each combat, gain 4 Clue and 3 Spirit. On odd turns gain 1 Clue; on even turns gain 1 Spirit.",
            "The dial cracked open and reassembled. Both hands finally turn through the same seam.")
    };

    public override async Task BeforeCombatStart()
    {
        var combatState = Owner.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        MyCharacterMechanics.Clue(Owner)?.ModifyAmount(4);
        MyCharacterMechanics.GainSpirit(Owner, 3);
        await Task.CompletedTask;
    }

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!ReferenceEquals(player.Creature, Owner.Creature))
        {
            return;
        }

        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        var turn = player.PlayerCombatState?.TurnNumber ?? 1;
        if (turn % 2 == 1)
        {
            await MyCharacterMechanics.GainClue(choiceContext, combatState, player, 1, null);
        }
        else
        {
            MyCharacterMechanics.GainSpirit(player, 1);
        }
    }
}

// ---------------------------------------------------------------------------
// R11 神探徽章（Boss）
// 每回合 +1 能量；明察门槛 +2（8 → 10）。
// ---------------------------------------------------------------------------
public sealed class DetectiveBadge : LumiaRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "神探徽章",
            "每回合开始时获得 1 点能量；但触发自动明察所需的线索门槛提高 2 点（默认 8 → 10）。",
            "亮晶晶的铜质徽章，戴上以后干劲十足，就是老想把案子查得太精细反而拖慢脚步。"),
        _ => new RelicLoc(
            "Detective Badge",
            "At the start of each turn, gain 1 Energy. Insight's Clue threshold rises by 2 (8 -> 10 by default).",
            "A shiny brass badge. Full of energy, but it makes her over-investigate and fall behind.")
    };

    public override int ModifyInsightThreshold(Player player) => 2;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!ReferenceEquals(player.Creature, Owner.Creature))
        {
            return;
        }

        Flash();
        await PlayerCmd.GainEnergy(1, player);
    }
}

// ---------------------------------------------------------------------------
// R12 全天候搜查证（Boss）
// 进入明察时抽 2 张牌；进入降灵时额外获得 4 层灵障与 1 点能量。
// ---------------------------------------------------------------------------
public sealed class AllWeatherWarrant : LumiaRelic
{
    public override RelicRarity Rarity => RelicRarity.Ancient;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "全天候搜查证",
            "你进入明察时额外抽 2 张牌；你进入降灵时额外获得 4 层灵障与 1 点能量。",
            "无视管辖范围的万能通行证，不管活人还是地缚灵都得乖乖配合盘问。"),
        _ => new RelicLoc(
            "All-Weather Warrant",
            "When you enter Insight, draw 2 cards. When you enter Seance, gain 4 Spirit Barrier and 1 Energy.",
            "A pass that ignores jurisdiction. Mortals and earthbound spirits both submit to questioning.")
    };

    public override async Task OnStanceEntered(
        PlayerChoiceContext choiceContext,
        Player player,
        bool insight)
    {
        if (insight)
        {
            Flash();
            await CardPileCmd.Draw(choiceContext, 2, player, false);
            return;
        }

        Flash();
        await MyCharacterMechanics.GainSpiritBarrier(choiceContext, player, 4, null);
        await PlayerCmd.GainEnergy(1, player);
    }
}

// ---------------------------------------------------------------------------
// R13 备用墨水瓶（商店）
// 手牌上限 +2；每场战斗前 2 次「随机弃牌」改为手动选择。
// ---------------------------------------------------------------------------
public sealed class SpareInkwell : LumiaRelic, BaseLib.Hooks.IMaxHandSizeModifier
{
    private int _chargesUsed;

    public override RelicRarity Rarity => RelicRarity.Shop;

    /// <summary>《备用墨水瓶》：手牌上限 +2。</summary>
    public int ModifyMaxHandSize(Player player, int currentMaxHandSize) => currentMaxHandSize + 2;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "备用墨水瓶",
            "你的手牌上限额外 +2；每场战斗前 2 次「随机弃牌」效果改为由你手动选择弃置。",
            "只要把墨水瓶盖子拧紧，露弥娅至少在前三分钟里能保持绝对专业。"),
        _ => new RelicLoc(
            "Spare Inkwell",
            "Your max hand size is 2 higher. The first 2 random discards each combat become your choice instead.",
            "Keep the lid tight and Lumia stays absolutely professional for at least three minutes.")
    };

    public override Task BeforeCombatStart()
    {
        _chargesUsed = 0;
        return Task.CompletedTask;
    }

    /// <summary>是否还能把这次随机弃牌转成手动选择。</summary>
    public bool TryConsumeCharge()
    {
        if (_chargesUsed >= 2)
        {
            return false;
        }

        _chargesUsed++;
        Flash();
        return true;
    }
}

// ---------------------------------------------------------------------------
// R14 特制红茶壶（商店）
// 战斗开始获得 6 层灵障；战斗胜利时若灵障 >= 10，回复 4 点生命。
// ---------------------------------------------------------------------------
public sealed class SpecialTeapot : LumiaRelic
{
    public override RelicRarity Rarity => RelicRarity.Shop;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "特制红茶壶",
            "每场战斗开始时获得 6 层灵障；每场战斗胜利结束时，若你身上剩余灵障 >= 10 层，回复 4 点生命。",
            "侦探在收工前总要喝口热茶，前提是护身符没被怪物全拍碎。"),
        _ => new RelicLoc(
            "Special Teapot",
            "At the start of each combat, gain 6 Spirit Barrier. At the end of a won combat, if you have at least 10 Spirit Barrier, heal 4 HP.",
            "A detective needs hot tea after a case, assuming the ward survived.")
    };

    public override async Task BeforeCombatStart()
    {
        await MyCharacterMechanics.GainSpiritBarrier(new ThrowingPlayerChoiceContext(), Owner, 6, null);
    }

    public override async Task AfterCombatVictory(CombatRoom room)
    {
        var barrier = Owner.Creature.GetPower<SpiritBarrierPower>()?.Amount ?? 0;
        if (barrier < 10)
        {
            return;
        }

        Flash();
        await CreatureCmd.Heal(Owner.Creature, 4);
    }
}
