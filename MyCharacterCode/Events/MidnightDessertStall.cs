using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Character;
using MyCharacter.MyCharacterCode.Potions;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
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
/// E03《幽界深夜甜品摊》（规范 五.3 E03）。
///
/// 1) 点一份灵界特饮：失去 35 金币 -> 获得 1 瓶随机专属药水，回复 8 点生命
/// 2) 帮忙写招牌广告：选择牌组中 1 张牌，变化为 1 张随机职业牌并自动升级
/// 3) 偷尝一口鬼火布丁：回复 20 点生命，最大生命 -4
/// </summary>
public sealed class MidnightDessertStall : CustomEventModel
{
    // AARTPORTRAIT event illustration
    public override string? CustomInitialPortraitPath =>
        "events/midnight_dessert_stall.png".ImagePath();

    private string EventId => Id.Entry;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("GoldCost", 35),
        new HealVar("DrinkHeal", 8),
        new HealVar("PuddingHeal", 20),
        new MaxHpVar("PuddingMaxHpLoss", 4)
    ];

    public override bool IsAllowed(IRunState runState) => true;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => Zh,
        _ => En
    };

    /// <summary>
    /// 手写键值列表而非 <see cref="EventLoc"/>：因为还需要
    /// <c>pages.AD_WRITING.selectionScreenPrompt</c>（选牌界面标题），
    /// 而 <see cref="EventPageLoc"/> 只会生成 description 与 options 键。
    /// </summary>
    private static readonly List<(string, string)> Zh =
    [
        ("title", "幽界深夜甜品摊"),
        ("pages.INITIAL.description",
            "人界与灵界交叠的雾气里支着一顶小布棚，两个半透明的小念灵正戴着厨师帽翻烤散发紫光的焦糖布丁。露弥娅的眼睛瞬间亮成了星星：「哇！老板，这单算在侦探经费里能打折吗？」"),
        ("pages.INITIAL.options.SPECIAL_DRINK.title", "点一份灵界特饮"),
        ("pages.INITIAL.options.SPECIAL_DRINK.description", "失去 35 金币，获得 1 瓶随机专属药水，回复 8 点生命。"),
        ("pages.INITIAL.options.WRITE_SIGN.title", "帮忙写招牌广告"),
        ("pages.INITIAL.options.WRITE_SIGN.description", "选择牌组中 1 张牌，将其变化为 1 张随机职业牌并自动升级。"),
        ("pages.INITIAL.options.STEAL_PUDDING.title", "偷尝一口鬼火布丁"),
        ("pages.INITIAL.options.STEAL_PUDDING.description", "回复 20 点生命，最大生命 -4。"),
        ("pages.WRITE_SIGN.selectionScreenPrompt", "选择一张牌变化并升级"),
        ("pages.SPECIAL_DRINK.description",
            "冰凉冒气的甜品下肚，连灵力都跟着欢快地冒泡，小幽灵还附赠了一小瓶外带药水。"),
        ("pages.WRITE_SIGN.description",
            "露弥娅把原本的草稿纸改成「买布丁送免费驱鬼咨询」，摊主高兴得把她手里一张旧牌顺手重绘成了精装版。"),
        ("pages.STEAL_PUDDING.description",
            "味道好到差点咬掉舌头！只是胃里凉飕飕地飘了一整夜——看来免费的东西果然最贵。")
    ];

    private static readonly List<(string, string)> En =
    [
        ("title", "Midnight Dessert Stall"),
        ("pages.INITIAL.description",
            "A little cloth stall stands in the mist where the mortal and spirit realms overlap, two translucent thought-spirits in chef hats turning glowing purple caramel pudding. Lumia's eyes turn into stars: \"Whoa! Boss, does the detective budget get a discount?\""),
        ("pages.INITIAL.options.SPECIAL_DRINK.title", "Order a Spirit Special"),
        ("pages.INITIAL.options.SPECIAL_DRINK.description", "Lose 35 Gold. Gain 1 random character potion and heal 8 HP."),
        ("pages.INITIAL.options.WRITE_SIGN.title", "Write the Sign"),
        ("pages.INITIAL.options.WRITE_SIGN.description", "Choose 1 card in your deck. Transform it into a random character card and upgrade it."),
        ("pages.INITIAL.options.STEAL_PUDDING.title", "Sneak a Bite of Ghostfire Pudding"),
        ("pages.INITIAL.options.STEAL_PUDDING.description", "Heal 20 HP. Lose 4 Max HP."),
        ("pages.WRITE_SIGN.selectionScreenPrompt", "Choose a card to transform and upgrade"),
        ("pages.SPECIAL_DRINK.description",
            "The icy, fizzing dessert warms her spirit. A little ghost even throws in a takeaway bottle."),
        ("pages.WRITE_SIGN.description",
            "Lumia rewrites the draft sign to \"Free exorcism with every pudding\" — delighted, the stallkeeper redraws an old card into a deluxe edition."),
        ("pages.STEAL_PUDDING.description",
            "So good she nearly bites her tongue off! But her stomach chills all night — free things are the most expensive.")
    ];

    protected override IReadOnlyList<EventOption> GenerateInitialOptions()
    {
        var options = new List<EventOption>();

        // 金币不足时不显示付费选项（参照原版 TeaMaster 的处理）；
        // 其余两个选项免费，事件永远可正常结算。
        if ((decimal)(Owner?.Gold ?? 0) >= DynamicVars["GoldCost"].BaseValue)
        {
            options.Add(Option(SpecialDrink));
        }

        options.Add(Option(WriteSign));
        options.Add(Option(StealPudding));
        return options;
    }

    private async Task SpecialDrink()
    {
        await PlayerCmd.LoseGold(DynamicVars["GoldCost"].BaseValue, Owner, GoldLossType.Spent);
        await CreatureCmd.Heal(Owner.Creature, DynamicVars["DrinkHeal"].BaseValue);

        // 专属药水池（只含露弥娅自己的药水，不含通用药水池）内随机取一瓶。
        // GetUnlockedPotions 返回固定顺序列表，必须显式随机，不能用 FirstOrDefault。
        var potions = ModelDb.PotionPool<MyCharacterPotionPool>()
            .GetUnlockedPotions(Owner.UnlockState)
            .ToList();

        var potion = potions.Count > 0
            ? Owner.PlayerRng.NonCombatGeneration.NextItem(potions)
            : null;

        if (potion is not null)
        {
            await RewardsCmd.OfferCustom(Owner, new List<Reward>
            {
                new PotionReward(potion.ToMutable(), Owner)
            });
        }

        SetEventFinished(L10NLookup($"{EventId}.pages.SPECIAL_DRINK.description"));
    }

    private async Task WriteSign()
    {
        var chosen = (await CardSelectCmd.FromDeckForTransformation(
            Owner,
            new CardSelectorPrefs(
                L10NLookup($"{EventId}.pages.WRITE_SIGN.selectionScreenPrompt"),
                1))).FirstOrDefault();

        if (chosen is not null)
        {
            // TransformToRandom 会把旧牌移出牌组并插入新牌，必须升级返回结果里的
            // 新牌（cardAdded）；升级旧模型是无效操作。
            var result = await CardCmd.TransformToRandom(chosen, Rng, CardPreviewStyle.EventLayout);
            if (result.cardAdded is not null)
            {
                CardCmd.Upgrade(result.cardAdded);
            }
        }

        SetEventFinished(L10NLookup($"{EventId}.pages.WRITE_SIGN.description"));
    }

    private async Task StealPudding()
    {
        await CreatureCmd.Heal(Owner.Creature, DynamicVars["PuddingHeal"].BaseValue);
        await CreatureCmd.LoseMaxHp(
            new ThrowingPlayerChoiceContext(),
            Owner.Creature,
            DynamicVars["PuddingMaxHpLoss"].BaseValue,
            null);

        SetEventFinished(L10NLookup($"{EventId}.pages.STEAL_PUDDING.description"));
    }
}
