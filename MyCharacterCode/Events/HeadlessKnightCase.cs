using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Character;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MyCharacter.MyCharacterCode.Extensions;

namespace MyCharacter.MyCharacterCode.Events;

/// <summary>
/// E02《无头骑士的假案委托》
///
/// 1) 当场拆穿谎言：获得 1 张随机罕见职业牌 + 40 金币
/// 2) 顺手帮它超度归位：从牌组移除 1 张牌，最大生命 +4
/// 3) 假装没看见溜走：无事发生
/// </summary>
public sealed class HeadlessKnightCase : CustomEventModel
{
    // AARTPORTRAIT event illustration
    public override string? CustomInitialPortraitPath =>
        "events/headless_knight_case.png".ImagePath();

    private string EventId => Id.Entry;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("GoldGain", 40),
        new MaxHpVar(4)
    ];

    public override bool IsAllowed(IRunState runState) => true;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new EventLoc(
            "无头骑士的假案委托",
            new EventPageLoc(
                "INITIAL",
                "一名捧着空头盔的幽灵骑士拦在楼梯口，委屈地比划着自己昨晚丢了脑袋。露弥娅刚掏出放大镜看了一眼它脖颈上的灰尘，嘴角就翘了起来——那分明是它自己拿去当保龄球滚进水沟弄脏的！",
                new EventOptionLoc("EXPOSE_LIE", "当场拆穿谎言", "获得 1 张随机罕见职业牌，并获得 40 金币。"),
                new EventOptionLoc("HELP_PASS_ON", "顺手帮它超度归位", "从牌组中移除 1 张牌，最大生命 +4。"),
                new EventOptionLoc("SLIP_AWAY", "假装没看见溜走", "无事发生。")),
            new EventPageLoc(
                "EXPOSE_LIE",
                "「别装啦，你左靴上的泥巴跟排水沟一模一样！」骑士尴尬地把「封口费」和一张秘技塞给了她。"),
            new EventPageLoc(
                "HELP_PASS_ON",
                "露弥娅抄起手杖把那颗滚落的脑袋一杆敲回骑士肩膀上（力道大到手杖都敲裂了一根），骑士感激地送上一口纯净灵气后消散了。"),
            new EventPageLoc(
                "SLIP_AWAY",
                "「抱歉抱歉，本侦探今天不接情感纠纷也不接找头业务！」她一溜烟拐进了下一层。")),
        _ => new EventLoc(
            "The Headless Knight's False Case",
            new EventPageLoc(
                "INITIAL",
                "A ghostly knight holding an empty helmet blocks the stairwell, gesturing indignantly about losing its head last night. One glance through the magnifier at the dust on its neck and Lumia's mouth curls: it used its own head as a bowling ball and rolled it into a ditch!",
                new EventOptionLoc("EXPOSE_LIE", "Expose the Lie", "Gain 1 random Uncommon character card and 40 Gold."),
                new EventOptionLoc("HELP_PASS_ON", "Help It Pass On", "Remove 1 card from your deck. Gain 4 Max HP."),
                new EventOptionLoc("SLIP_AWAY", "Slip Away", "Nothing happens.")),
            new EventPageLoc(
                "EXPOSE_LIE",
                "\"Don't bother, the mud on your left boot matches the drainage ditch exactly!\" The knight sheepishly hands over hush money and a secret technique."),
            new EventPageLoc(
                "HELP_PASS_ON",
                "Lumia swings her cane and knocks the head back onto its shoulders — hard enough to crack the cane. Grateful, the knight offers a breath of pure spirit energy and fades."),
            new EventPageLoc(
                "SLIP_AWAY",
                "Sorry, no relationship disputes and no lost-head cases today! She slips away to the next floor."))
    };

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        Option(ExposeLie),
        Option(HelpPassOn),
        Option(SlipAway)
    ];

    private async Task ExposeLie()
    {
        var pool = Owner.Character.CardPool
            .GetUnlockedCards(Owner.UnlockState, Owner.RunState.CardMultiplayerConstraint)
            .Where(c => c.Rarity == CardRarity.Uncommon)
            .ToList();

        if (pool.Count > 0)
        {
            var reward = new CardReward(
                CardCreationOptions.ForNonCombatWithDefaultOdds([Owner.Character.CardPool])
                    .WithFlags(CardCreationFlags.NoRarityModification | CardCreationFlags.NoCardPoolModifications)
                    .WithFilter(c => c.Rarity == CardRarity.Uncommon),
                1,
                Owner);

            await RewardsCmd.OfferCustom(Owner, new List<Reward>
            {
                reward,
                new GoldReward((int)DynamicVars["GoldGain"].BaseValue, Owner)
            });
        }
        else
        {
            await PlayerCmd.GainGold(DynamicVars["GoldGain"].BaseValue, Owner);
        }

        SetEventFinished(L10NLookup($"{EventId}.pages.EXPOSE_LIE.description"));
    }

    private async Task HelpPassOn()
    {
        var removed = (await CardSelectCmd.FromDeckForRemoval(
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.RemoveSelectionPrompt, 1))).ToList();

        if (removed.Count > 0)
        {
            await CardPileCmd.RemoveFromDeck(removed);
        }

        await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
        SetEventFinished(L10NLookup($"{EventId}.pages.HELP_PASS_ON.description"));
    }

    private async Task SlipAway()
    {
        SetEventFinished(L10NLookup($"{EventId}.pages.SLIP_AWAY.description"));
        await Task.CompletedTask;
    }
}
