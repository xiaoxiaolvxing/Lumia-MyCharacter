using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Relics;

// ---------------------------------------------------------------------------
// R02 荧光粉笔（普通）
// ---------------------------------------------------------------------------
public sealed class GlowChalk : LumiaRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "荧光粉笔",
            "每场战斗开始时，给予所有敌人 3 层灵祟，并获得 1 点线索。",
            "既能勾勒倒下的轮廓，也能在上面多添两笔变成除灵涂鸦。"),
        _ => new RelicLoc(
            "Glow Chalk",
            "At the start of each combat, apply 3 Haunting to ALL enemies and gain 1 Clue.",
            "Good for outlining the fallen, and for adding doodles that turn it into an exorcism.")
    };

    public override async Task BeforeCombatStart()
    {
        var combatState = Owner.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        var context = new ThrowingPlayerChoiceContext();
        await MyCharacterMechanics.ApplyHauntingToAll(
            context,
            combatState.Enemies.ToList(),
            3,
            Owner.Creature,
            null);

        await MyCharacterMechanics.GainClue(context, combatState, Owner, 1, this);
    }
}

// ---------------------------------------------------------------------------
// R03 薄荷提神糖（普通）
// 每场战斗中，每当你首次通过卡牌效果随机弃掉一张牌时，抽 1 张牌并获得 1 点灵能。
// ---------------------------------------------------------------------------
public sealed class MintCandy : LumiaRelic
{
    private bool _usedThisCombat;

    public override RelicRarity Rarity => RelicRarity.Common;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "薄荷提神糖",
            "每场战斗中，每当你首次通过卡牌效果随机弃掉一张牌时，抽 1 张牌并获得 1 点灵能。",
            "露弥娅每次翻箱倒柜把牌扔飞时，总能从口袋深处摸出半颗沾着绒毛的薄荷糖。"),
        _ => new RelicLoc(
            "Mint Candy",
            "The first time you discard a card at random each combat, draw 1 card and gain 1 Spirit.",
            "Every time she flings her cards around, she finds half a fuzzy mint candy deep in a pocket.")
    };

    public override Task BeforeCombatStart()
    {
        _usedThisCombat = false;
        return Task.CompletedTask;
    }

    public override async Task OnRandomDiscard(PlayerChoiceContext choiceContext, Player player)
    {
        if (_usedThisCombat)
        {
            return;
        }

        _usedThisCombat = true;
        Flash();
        await CardPileCmd.Draw(choiceContext, 1, player, false);
        MyCharacterMechanics.GainSpirit(player, 1);
    }
}

// ---------------------------------------------------------------------------
// R04 除灵贴纸（普通）
// ---------------------------------------------------------------------------
public sealed class ExorcismSticker : LumiaRelic
{
    private bool _usedThisCombat;

    public override RelicRarity Rarity => RelicRarity.Common;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "除灵贴纸",
            "每场战斗中，你第 1 次获得灵障时，额外多获得 3 层灵障。",
            "印着Ｑ版小幽灵图案的便利贴，不知道为什么真的能挡住飞刀。"),
        _ => new RelicLoc(
            "Exorcism Sticker",
            "The first time you gain Spirit Barrier each combat, gain 3 additional Spirit Barrier.",
            "A sticky note with a chibi ghost on it. Nobody knows why it stops knives.")
    };

    public override Task BeforeCombatStart()
    {
        _usedThisCombat = false;
        return Task.CompletedTask;
    }

    public override async Task OnSpiritBarrierGained(
        PlayerChoiceContext choiceContext,
        Player player,
        int amount)
    {
        if (_usedThisCombat || amount <= 0)
        {
            return;
        }

        _usedThisCombat = true;
        Flash();
        await MyCharacterMechanics.GainSpiritBarrier(choiceContext, player, 3, null);
    }
}

// ---------------------------------------------------------------------------
// R05 裂纹放大镜（罕见）
// ---------------------------------------------------------------------------
public sealed class CrackedMagnifier : LumiaRelic
{
    private bool _insightUsed;
    private bool _seanceUsed;

    public override RelicRarity Rarity => RelicRarity.Uncommon;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "裂纹放大镜",
            "每场战斗中，你首次进入明察时抽 1 张牌；首次进入降灵时也抽 1 张牌。",
            "镜片上有一道细细的裂痕，在特定角度下刚好能把人界与灵界拼在同一块玻璃里。"),
        _ => new RelicLoc(
            "Cracked Magnifier",
            "The first time you enter Insight each combat, draw 1 card. The first time you enter Seance, draw 1 card.",
            "A hairline crack that, at the right angle, frames both worlds in one glass.")
    };

    public override Task BeforeCombatStart()
    {
        _insightUsed = false;
        _seanceUsed = false;
        return Task.CompletedTask;
    }

    public override async Task OnStanceEntered(
        PlayerChoiceContext choiceContext,
        Player player,
        bool insight)
    {
        if (insight)
        {
            if (_insightUsed)
            {
                return;
            }

            _insightUsed = true;
        }
        else
        {
            if (_seanceUsed)
            {
                return;
            }

            _seanceUsed = true;
        }

        Flash();
        await CardPileCmd.Draw(choiceContext, 1, player, false);
    }
}

// ---------------------------------------------------------------------------
// R06 阴阳折扇（罕见）
// ---------------------------------------------------------------------------
public sealed class YinYangFan : LumiaRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "阴阳折扇",
            "每当你触发一次消费互生时，对随机敌人造成 4 点伤害。",
            "左手推理扇风，右手摇扇招鬼，扇骨敲在妖怪脑门上声音格外清脆。"),
        _ => new RelicLoc(
            "Yin-Yang Fan",
            "Whenever mutual consumption triggers, deal 4 damage to a random enemy.",
            "One hand fans the reasoning, the other fans up ghosts. The ribs crack nicely on a yokai's skull.")
    };

    public override async Task OnMutualConsumption(PlayerChoiceContext choiceContext, Player player)
    {
        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        var living = combatState.Enemies.Where(e => e.IsAlive).ToList();
        var target = player.RunState.Rng.CombatTargets.NextItem(living);
        if (target is null)
        {
            return;
        }

        Flash();
        await CreatureCmd.Damage(choiceContext, target, 4, DamageProps.nonCardUnpowered, null, null);
    }
}

// ---------------------------------------------------------------------------
// R07 灵界名片（罕见）
// ---------------------------------------------------------------------------
public sealed class SpiritRealmCard : LumiaRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new RelicLoc(
            "灵界名片",
            "降灵入场三选一衍生牌时，候选数量由 3 张提升为 4 张。",
            "烫金纸面上印着「急事请烧两炷香，加急请直接往空中丢硬币」。"),
        _ => new RelicLoc(
            "Spirit Realm Card",
            "The Seance entry choice offers 4 candidates instead of 3.",
            "Gold-stamped: for urgent matters burn two incense sticks. For rush jobs, toss a coin.")
    };

    public override int ModifySeanceCandidateCount(Player player, int count) => count + 1;

    // 2026-12-14 起【降灵】入场灵障基础恢复为 4；本遗物的 +2 维持取消（2026-12-13），不再覆写 ModifySeanceEntryBarrier。
}
