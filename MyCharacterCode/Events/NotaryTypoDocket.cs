using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using MyCharacter.MyCharacterCode.Extensions;

namespace MyCharacter.MyCharacterCode.Events;

/// <summary>
/// E04《灵界公证处的错字卷宗》
///
/// 1) 用放大镜查出笔误：选择牌组中 1 张非诅咒牌复制 1 张加入牌组，失去 5 点生命
/// 2) 自掏腰包买灵界装订绳：失去 55 金币，从牌组移除 1 张牌，并选择 1 张牌升级
/// 3) 接过空白结案书：获得 1 张随机稀有职业牌，获得 1 张随机诅咒牌
///
/// 选项键由 <see cref="CustomEventModel.Option(Func{Task}?, string, MegaCrit.Sts2.Core.HoverTips.IHoverTip[])"/>
/// 按「方法名 Slugify」推导：<c>FindTypos</c> -> <c>FIND_TYPOS</c>。
/// </summary>
public sealed class NotaryTypoDocket : CustomEventModel
{
    // AARTPORTRAIT event illustration
    public override string? CustomInitialPortraitPath =>
        "events/notary_typo_docket.png".ImagePath();

    private string EventId => Id.Entry;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("HpLoss", 5),
        new DynamicVar("GoldCost", 55)
    ];

    public override bool IsAllowed(IRunState runState) => true;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new EventLoc(
            "灵界公证处的错字卷宗",
            new EventPageLoc(
                "INITIAL",
                "高塔转角突然冒出一张挂着绿色银行台灯的橡木办公桌，一个戴着老花镜的透明书记官正对着一叠冒烟的案卷愁眉苦脸。「啊，活人侦探！求你帮我核对一下这份笔录，盖错了章我这个月绩效就要扣光了！」",
                new EventOptionLoc("FIND_TYPOS", "用放大镜查出笔误", "选择牌组中 1 张非诅咒牌复制 1 张加入牌组，失去 5 点生命。"),
                new EventOptionLoc("BUY_BINDING", "自掏腰包买灵界装订绳", "失去 55 金币，从牌组中移除 1 张牌，并选择牌组中 1 张牌进行升级。"),
                new EventOptionLoc("TAKE_BLANK", "接过空白结案书", "获得 1 张随机稀有职业牌，获得 1 张随机诅咒牌。")),
            new EventPageLoc(
                "FIND_TYPOS",
                "露弥娅盯着蝇头小字揉了半天天眼睛，总算揪出三个错别字；书记官感激涕零，用灵界复写纸替她拓印了一张心仪的底牌。"),
            new EventPageLoc(
                "BUY_BINDING",
                "她掏出红线和封蜡三下五除二把乱七八糟的案卷归了档，顺便把自己包里过时的旧草稿也一并清理精简掉。"),
            new EventPageLoc(
                "TAKE_BLANK",
                "书记官把「超额结案奖金」和一份盖着催办章的加班通知单一起塞进了她的风衣口袋。")),
        _ => new EventLoc(
            "The Notary's Typo Docket",
            new EventPageLoc(
                "INITIAL",
                "A banker's lamp on an oak desk has sprouted around the corner. A transparent clerk in reading glasses frowns at a stack of smoking dockets. \"Ah, a living detective! Please proofread this transcript — one wrong stamp and my monthly bonus is gone!\"",
                new EventOptionLoc("FIND_TYPOS", "Find the Typos", "Choose 1 non-Curse card in your deck and duplicate it. Lose 5 HP."),
                new EventOptionLoc("BUY_BINDING", "Buy Spirit Binding Cord", "Lose 55 Gold. Remove 1 card from your deck, then choose 1 card to upgrade."),
                new EventOptionLoc("TAKE_BLANK", "Take the Blank Verdict", "Gain 1 random Rare character card and 1 random Curse.")),
            new EventPageLoc(
                "FIND_TYPOS",
                "Lumia squints at the tiny print until her eyes water, but she catches three typos. Overjoyed, the clerk traces a favorite card of hers onto spirit carbon paper."),
            new EventPageLoc(
                "BUY_BINDING",
                "Red thread and sealing wax, and the dockets are filed in no time — along with a few outdated drafts from her own bag."),
            new EventPageLoc(
                "TAKE_BLANK",
                "The clerk stuffs an \"overtime bonus\" and an expedited-overtime notice into her coat pocket."))
    };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption> { Option(FindTypos) };

        // 金币不足时不显示付费选项（参照原版 TeaMaster 的处理）；
        // 其余两个选项免费，事件永远可正常结算。
        if ((decimal)(Owner?.Gold ?? 0) >= DynamicVars["GoldCost"].BaseValue)
        {
            options.Add(Option(BuyBinding));
        }

        options.Add(Option(TakeBlank));
        return options;
    }

    /// <summary>
    /// 事件只会在玩家上下文里触发，<see cref="CustomEventModel.Owner"/> 声明为可空
    /// 是基类签名所限；这里显式收窄一次，避免到处 <c>!</c> 或引入可空性警告。
    /// </summary>
    private Player P => Owner ?? throw new InvalidOperationException("Event owner is null.");

    private async Task FindTypos()
    {
        var player = P;

        // 规格要求「1 张非诅咒牌」：原版没有专门的复制选择入口，
        // 用 FromDeckGeneric + 过滤实现（它同时会隐藏不可复制的牌）。
        var selected = (await CardSelectCmd.FromDeckGeneric(
            player,
            new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1),
            c => c.Type != CardType.Curse)).FirstOrDefault();

        if (selected is not null)
        {
            // 局外（非战斗）复制必须走 RunState.CloneCard（参照原版玩偶的镜子）；
            // CreateClone 仅限战斗牌堆内的卡，否则抛 InvalidOperationException。
            var copy = player.RunState.CloneCard(selected);
            CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(copy, PileType.Deck));
        }

        await CreatureCmd.Damage(
            new ThrowingPlayerChoiceContext(),
            player.Creature,
            DynamicVars["HpLoss"].BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            null,
            null);

        SetEventFinished(L10NLookup($"{EventId}.pages.FIND_TYPOS.description"));
    }

    private async Task BuyBinding()
    {
        var player = P;

        // 先完成两项选择再扣钱：选牌无法完成（无可选牌/玩家取消）时不白扣 55 金币。
        var removed = (await CardSelectCmd.FromDeckForRemoval(
            player,
            new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1))).ToList();

        if (removed.Count > 0)
        {
            await CardPileCmd.RemoveFromDeck(removed);
        }

        var upgraded = (await CardSelectCmd.FromDeckForUpgrade(
            player,
            new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1))).FirstOrDefault();

        if (upgraded is not null)
        {
            CardCmd.Upgrade(upgraded);
        }

        await PlayerCmd.LoseGold(DynamicVars["GoldCost"].BaseValue, player, GoldLossType.Spent);

        SetEventFinished(L10NLookup($"{EventId}.pages.BUY_BINDING.description"));
    }

    private async Task TakeBlank()
    {
        var player = P;

        var rareOptions = CardCreationOptions
            .ForNonCombatWithDefaultOdds([player.Character.CardPool])
            .WithFlags(CardCreationFlags.NoRarityModification | CardCreationFlags.NoCardPoolModifications)
            .WithFilter(c => c.Rarity == CardRarity.Rare);

        // 原版没有 CurseReward：诅咒牌直接进牌组并预览，与《显赫披风》的做法一致。
        var curses = ModelDb.CardPool<CurseCardPool>()
            .GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
            .Where(c => c.CanBeGeneratedByModifiers)
            .OrderBy(c => c.Id)
            .ToList();

        var results = new List<CardPileAddResult>();
        if (curses.Count > 0)
        {
            var chosenCurse = player.PlayerRng.NonCombatGeneration.NextItem(curses);
            if (chosenCurse is not null)
            {
                var curseCard = player.RunState.CreateCard(chosenCurse, player);
                results.Add(await CardPileCmd.Add(curseCard, PileType.Deck));
            }
        }

        await RewardsCmd.OfferCustom(player, new List<Reward>
        {
            new CardReward(rareOptions, 1, player)
        });

        if (results.Count > 0)
        {
            CardCmd.PreviewCardPileAdd(results);
        }

        SetEventFinished(L10NLookup($"{EventId}.pages.TAKE_BLANK.description"));
    }
}
