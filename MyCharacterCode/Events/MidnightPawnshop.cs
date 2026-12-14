using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using MyCharacter.MyCharacterCode.Extensions;

namespace MyCharacter.MyCharacterCode.Events;

/// <summary>
/// E05《裂隙当铺的午夜典当》
///
/// 1) 典当旧案底片：从牌组移除 1 张非基础牌，获得 1 件随机罕见遗物
/// 2) 请掌柜打磨装备：随机升级牌组中 2 张牌，失去 8 点生命
/// 3) 喝杯热茶就告辞：回复 10 点生命
///
/// 选项键由「方法名 Slugify」推导：<c>PawnOldFilm</c> -> <c>PAWN_OLD_FILM</c>。
/// </summary>
public sealed class MidnightPawnshop : CustomEventModel
{
    // AARTPORTRAIT event illustration
    public override string? CustomInitialPortraitPath =>
        "events/midnight_pawnshop.png".ImagePath();

    private string EventId => Id.Entry;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("UpgradeCount", 2),
        new DynamicVar("HpLoss", 8),
        new DynamicVar("TeaHeal", 10)
    ];

    public override bool IsAllowed(IRunState runState) => true;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new EventLoc(
            "裂隙当铺的午夜典当",
            new EventPageLoc(
                "INITIAL",
                "一扇写着「只收奇闻，不收铜板」的木门虚掩在雾气里，柜台后的猫妖掌柜正用天平称量几缕发光的记忆与半截断掉的红粉笔。「小侦探，要典当点昨晚的离奇经历，还是换件顺手的家伙？」",
                new EventOptionLoc("PAWN_OLD_FILM", "典当旧案底片", "从牌组中移除 1 张非基础牌，获得 1 件随机罕见遗物。"),
                new EventOptionLoc("POLISH_GEAR", "请掌柜打磨装备", "随机升级牌组中 2 张牌，失去 8 点生命。"),
                new EventOptionLoc("DRINK_TEA", "喝杯热茶就告辞", "回复 10 点生命。")),
            new EventPageLoc(
                "PAWN_OLD_FILM",
                "掌柜眯着眼把那页卷宗收进抽屉，叮当一声推来一只镶着铜边的旧匣子。"),
            new EventPageLoc(
                "POLISH_GEAR",
                "猫妖掌柜伸出爪子在她的纸符与手杖上划了几道火星，代价比她预想的稍微扎手了那么一点。"),
            new EventPageLoc(
                "DRINK_TEA",
                "「今天案子还没收尾，下次再带猛料来照顾您生意！」喝完最后一口乌龙茶，露弥娅挥挥手钻回了走廊。")),
        _ => new EventLoc(
            "The Rift Pawnshop at Midnight",
            new EventPageLoc(
                "INITIAL",
                "A wooden door reads \"We buy strange tales, not copper coins.\" Behind the counter a cat-spirit proprietor weighs a few glowing memories and half a snapped red chalk. \"Little detective — pawn last night's strangeness, or trade for something handy?\"",
                new EventOptionLoc("PAWN_OLD_FILM", "Pawn Old Case Film", "Remove 1 non-Basic card from your deck. Gain 1 random Uncommon relic."),
                new EventOptionLoc("POLISH_GEAR", "Ask for a Polish", "Upgrade 2 random cards in your deck. Lose 8 HP."),
                new EventOptionLoc("DRINK_TEA", "Just Have Some Tea", "Heal 10 HP.")),
            new EventPageLoc(
                "PAWN_OLD_FILM",
                "The proprietor squints, tucks the page into a drawer, and slides over a copper-banded old box with a chime."),
            new EventPageLoc(
                "POLISH_GEAR",
                "The cat-spirit draws sparks across her talismans and cane. The price stings a little more than she expected."),
            new EventPageLoc(
                "DRINK_TEA",
                "\"The case isn't closed yet — next time I'll bring you something juicy!\" She finishes her oolong and slips back into the corridor."))
    };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Option(PawnOldFilm),
        Option(PolishGear),
        Option(DrinkTea)
    ];

    /// <summary>
    /// 事件只会在玩家上下文里触发；基类 <see cref="CustomEventModel.Owner"/> 声明为可空，
    /// 这里显式收窄一次，避免到处 <c>!</c> 或引入可空性警告。
    /// </summary>
    private Player P => Owner ?? throw new InvalidOperationException("Event owner is null.");

    private async Task PawnOldFilm()
    {
        var player = P;

        // 「非基础牌」= 稀有度不是 Basic（打击/防御），诅咒牌同样不可移除，交给原生过滤。
        var removed = (await CardSelectCmd.FromDeckForRemoval(
            player,
            new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1),
            c => c.Rarity != CardRarity.Basic)).ToList();

        if (removed.Count > 0)
        {
            await CardPileCmd.RemoveFromDeck(removed);
        }

        await RewardsCmd.OfferCustom(player, new List<Reward>
        {
            new RelicReward(RelicRarity.Uncommon, player)
        });

        SetEventFinished(L10NLookup($"{EventId}.pages.PAWN_OLD_FILM.description"));
    }

    private async Task PolishGear()
    {
        var player = P;

        // 随机升级牌组中 2 张：先筛出可升级的牌，再随机取。
        var upgradable = PileType.Deck.GetPile(player).Cards
            .Where(c => c.IsUpgradable)
            .OrderBy(c => c.Id.ToString(), StringComparer.Ordinal)
            .ToList();

        var count = Math.Min(DynamicVars["UpgradeCount"].IntValue, upgradable.Count);
        var picks = new List<CardModel>();
        for (var i = 0; i < count; i++)
        {
            var pick = player.PlayerRng.NonCombatGeneration.NextItem(upgradable);
            if (pick is null)
            {
                break;
            }

            upgradable.Remove(pick);
            picks.Add(pick);
        }

        if (picks.Count > 0)
        {
            CardCmd.Upgrade(picks, CardPreviewStyle.EventLayout);
        }

        await CreatureCmd.Damage(
            new ThrowingPlayerChoiceContext(),
            player.Creature,
            DynamicVars["HpLoss"].BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            null,
            null);

        SetEventFinished(L10NLookup($"{EventId}.pages.POLISH_GEAR.description"));
    }

    private async Task DrinkTea()
    {
        await CreatureCmd.Heal(P.Creature, DynamicVars["TeaHeal"].BaseValue);
        SetEventFinished(L10NLookup($"{EventId}.pages.DRINK_TEA.description"));
    }
}
