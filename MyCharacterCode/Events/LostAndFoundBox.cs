using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using MyCharacter.MyCharacterCode.Extensions;

namespace MyCharacter.MyCharacterCode.Events;

/// <summary>
/// E01《墙缝里的失物招领箱》
///
/// 选项键由 <see cref="CustomEventModel.Option(Func{Task}?, string, MegaCrit.Sts2.Core.HoverTips.IHoverTip[])"/>
/// 按「方法名 Slugify」推导：<c>PayFee</c> -> <c>PAY_FEE</c>，
/// 因此本地化的 <c>options.PAY_FEE.title/.description</c> 必须与之一致。
/// </summary>
public sealed class LostAndFoundBox : CustomEventModel
{
    // AARTPORTRAIT event illustration
    public override string? CustomInitialPortraitPath =>
        "events/lost_and_found_box.png".ImagePath();

    private string EventId => Id.Entry;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("GoldCost", 45),
        new DynamicVar("GoldGain", 60),
        new DynamicVar("HpLoss", 6)
    ];

    public override bool IsAllowed(IRunState runState) => true;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new EventLoc(
            "墙缝里的失物招领箱",
            new EventPageLoc(
                "INITIAL",
                "走廊砖墙的夹缝里卡着一只贴满封条的铁皮箱，箱盖不停发出「咔哒、咔哒」的敲击声。露弥娅凑近听了听，里面似乎既有半枚生锈的发条，又有几张写错字的灵界欠条。「喂，里面住着的几位，介意本侦探帮你们清点一下库存吗？」",
                new EventOptionLoc("PAY_FEE", "垫付委托费", "失去 45 金币，获得 1 件随机遗物。"),
                new EventOptionLoc("TRACE_RUNES", "临摹箱壁符纹", "选择牌组中 1 张牌进行升级。"),
                new EventOptionLoc("SHAKE_BOX", "摇晃箱子捡漏", "获得 60 金币，失去 6 点生命。")),
            new EventPageLoc(
                "PAY_FEE",
                "露弥娅往缝里塞了几枚金币当作「保管费」，箱盖欢快地弹开，吐出一件亮晶晶的小玩意儿。"),
            new EventPageLoc(
                "TRACE_RUNES",
                "她掏出炭笔飞快把箱子内侧的符文抄进记事本——虽然字迹照例歪歪扭扭，但灵力流通顺畅了不少。"),
            new EventPageLoc(
                "SHAKE_BOX",
                "箱子里哗啦掉出一把硬币，顺便伸出一只冰凉的小手精准弹了一下她的脑门。")),
        _ => new EventLoc(
            "Lost and Found Box",
            new EventPageLoc(
                "INITIAL",
                "An iron box plastered with seals is wedged into a crack in the corridor wall, tapping out a steady click-click. Lumia listens closely: half a rusted spring, a few miswritten spirit IOUs. \"Excuse me, residents, mind if this detective takes inventory?\"",
                new EventOptionLoc("PAY_FEE", "Pay the Fee", "Lose 45 Gold. Gain 1 random relic."),
                new EventOptionLoc("TRACE_RUNES", "Trace the Runes", "Upgrade 1 card in your deck."),
                new EventOptionLoc("SHAKE_BOX", "Shake the Box", "Gain 60 Gold. Lose 6 HP.")),
            new EventPageLoc(
                "PAY_FEE",
                "She stuffs a few coins into the crack as a storage fee. The lid pops open and spits out something shiny."),
            new EventPageLoc(
                "TRACE_RUNES",
                "She copies the runes into her notebook. Crooked as always, but the flow is much smoother now."),
            new EventPageLoc(
                "SHAKE_BOX",
                "Coins spill out, along with a cold little hand that flicks her forehead with perfect aim."))
    };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption>();

        // 金币不足时不显示付费选项（参照原版 TeaMaster 的处理）；
        // 其余两个选项免费，事件永远可正常结算。
        if ((decimal)(Owner?.Gold ?? 0) >= DynamicVars["GoldCost"].BaseValue)
        {
            options.Add(Option(PayFee));
        }

        options.Add(Option(TraceRunes));
        options.Add(Option(ShakeBox));
        return options;
    }

    private async Task PayFee()
    {
        await PlayerCmd.LoseGold(DynamicVars["GoldCost"].BaseValue, Owner, GoldLossType.Spent);
        await RewardsCmd.OfferCustom(Owner, new List<Reward> { new RelicReward(Owner) });
        SetEventFinished(L10NLookup($"{EventId}.pages.PAY_FEE.description"));
    }

    private async Task TraceRunes()
    {
        var card = (await CardSelectCmd.FromDeckForUpgrade(
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.UpgradeSelectionPrompt, 1))).FirstOrDefault();

        if (card is not null)
        {
            CardCmd.Upgrade(card);
        }

        SetEventFinished(L10NLookup($"{EventId}.pages.TRACE_RUNES.description"));
    }

    private async Task ShakeBox()
    {
        await PlayerCmd.GainGold(DynamicVars["GoldGain"].BaseValue, Owner);
        await CreatureCmd.Damage(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            DynamicVars["HpLoss"].BaseValue,
            ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
            null,
            null);

        SetEventFinished(L10NLookup($"{EventId}.pages.SHAKE_BOX.description"));
    }
}
