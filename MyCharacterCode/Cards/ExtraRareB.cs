using BaseLib.Abstracts;
using BaseLib.Utils;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MyCharacter.MyCharacterCode.Extensions;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #88 通灵马拉松：每回合开始时，先检查灵术 3（不计随后获得的 2 点【灵能】）；成功则获得 6 (8) 层【灵障】并抽 1 张牌，然后获得 2 点【灵能】。
/// </summary>
public sealed class MediumMarathon() : MyCharacterCard(2, CardType.Power, CardRarity.Rare, TargetType.Self), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Barrier", 6)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "通灵马拉松",
            "每回合开始时，先检查灵术 3（不计随后获得的 2 点灵能）；若成功，获得 {Barrier:diff()} 层灵障并抽 1 张牌；然后获得 2 点灵能。",
            ("flavor", "通灵要体力，破案要脑力，所以她两只口袋里装的全是能量饮料。")),
        _ => new CardLoc(
            "Medium Marathon",
            "At the start of each turn, first check Spiritcraft 3 (not counting the 2 Spirit gained afterward). If successful, gain {Barrier:diff()} Spirit Barrier and draw 1 card. Then gain 2 Spirit.",
            ("flavor", "Communing takes stamina, solving takes brains, so both pockets are full of energy drinks."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<MediumMarathonPower>(
            choiceContext,
            cardPlay.Player.Creature,
            DynamicVars["Barrier"].IntValue,
            cardPlay.Player.Creature,
            this);
    }

    protected override void OnUpgrade() => DynamicVars["Barrier"].UpgradeValueBy(2);
}

/// <summary>
/// #89 昼夜连勤：
/// 灵术 3：本回合内解除【明察】与【降灵】的互斥
/// （可同时持有两种姿态及其常驻效果，回合结束时仍按规则退出）。
/// 推演 2：若本回合尚未进入过【明察】，则进入【明察】（不消耗通常所需的 4 点线索，也不获得该次进入的 1 点能量）。
/// 按通用规则先判定【灵术】，再判定【推演】；若本回合已进入【明察】，则跳过推演及其费用。
/// </summary>
public sealed class DayNightShift : MyCharacterCard, ISpiritSkillCard
{
    public DayNightShift() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "昼夜连勤",
            "灵术 3：本回合内，明察与降灵可以共存。推演 2：若本回合尚未进入过明察，则进入明察（不消耗通常所需的 4 点线索，也不获得该次进入的 1 点能量）；若已进入过明察，则跳过推演及其费用。",
            ("flavor", "白班查案，夜班驱魔，中间那杯茶的时间用来写报告。")),
        _ => new CardLoc(
            "Day-Night Shift",
            "Spiritcraft 3: Insight and Seance can coexist this turn. Predict 2: If you have not entered Insight this turn, enter Insight without spending the usual 4 Clue or gaining that entry's 1 Energy. If you already entered Insight this turn, skip Predict and its cost.",
            ("flavor", "Cases by day, exorcisms by night, and the tea break is for paperwork."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 先灵术：解除互斥。
        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            () =>
            {
                var state = LumiaCombatState.TryGet(cardPlay.Player);
                if (state is not null)
                {
                    state.StancesUnrestrictedThisTurn = true;
                }

                return Task.CompletedTask;
            });

        // 灵术的消费互生可能已触发本回合首次明察；此时跳过推演，避免支付其 2 点线索。
        if (LumiaCombatState.TryGet(cardPlay.Player)?.InsightEnteredThisTurn == true)
        {
            return;
        }

        // 再推演：直接赋予明察姿态（不走常规进入流程）。
        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            () => MyCharacterMechanics.GrantInsightStance(choiceContext, cardPlay.Player, this));
    }
}

/// <summary>
/// #90 灵界侦探社：每回合开始时，获得 1 点【线索】与 1 点【灵能】；
/// 每次成功触发【推演】或【灵术】时，获得 2 (3) 层【灵障】，
/// 且本回合首次触发时额外获得 1 点本回合【力量】。
/// </summary>
public sealed class SpiritDetectiveAgency() : MyCharacterCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Barrier", 2)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "灵界侦探社",
            "每回合开始时，获得 1 点线索与 1 点灵能。每次成功触发推演或灵术时，获得 {Barrier:diff()} 层灵障；本回合首次触发时，额外获得 1 点本回合力量。",
            ("flavor", "招牌是露弥娅亲手写的，虽然“灵界”两个字被雨水晕成了“灵异”。")),
        _ => new CardLoc(
            "Spirit Detective Agency",
            "At the start of each turn, gain 1 Clue and 1 Spirit. Whenever Predict or Spiritcraft succeeds, gain {Barrier:diff()} Spirit Barrier. The first such trigger each turn also grants 1 Strength this turn.",
            ("flavor", "She painted the sign herself. The rain blurred one character into something spookier."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<SpiritDetectiveAgencyPower>(
            choiceContext,
            cardPlay.Player.Creature,
            1,
            cardPlay.Player.Creature,
            this);

        if (power is not null)
        {
            power.DynamicVars["Barrier"].BaseValue = DynamicVars["Barrier"].IntValue;
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars["Barrier"].UpgradeValueBy(1);
    }
}

/// <summary>《等价交换》选项：灵障 → 灵能。</summary>
[Pool(typeof(MyCharacter.MyCharacterCode.Character.MyCharacterCardPool))]
public sealed class EquivalentExchangeBarrierOption() : CustomCardModel(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    // AARTPORTRAIT option screen portrait
    public override string? CustomPortraitPath =>
        "card_portraits/equivalent_exchange_barrier_option.png".ImagePath();

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Amount", 0)];

    /// <summary>
    /// 创建用于选择界面的 Token。
    ///
    /// ⚠️ 必须经 <c>RunState.CreateCard</c> 绑定 <paramref name="owner"/>，
    /// **不能**用 <c>ModelDb.Card&lt;T&gt;().ToMutable()</c>：Owner 为 null 时
    /// <c>NChooseACardSelectionScreen._Ready()</c> 的
    /// <c>_combatPiles.Initialize(_cards.First().Owner)</c> 会抛
    /// <c>ArgumentNullException("player")</c>，界面崩溃且永不返回。
    /// </summary>
    public static EquivalentExchangeBarrierOption Create(Player owner, int amount)
    {
        var option = owner.RunState.CreateCard<EquivalentExchangeBarrierOption>(owner);
        option.DynamicVars["Amount"].BaseValue = amount;
        return option;
    }

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc("灵障 → 灵能", "将 {Amount} 层灵障转化为等量灵能。"),
        _ => new CardLoc("Barrier to Spirit", "Convert {Amount} Spirit Barrier into Spirit.")
    };
}

/// <summary>《等价交换》选项：灵能 → 灵障。</summary>
[Pool(typeof(MyCharacter.MyCharacterCode.Character.MyCharacterCardPool))]
public sealed class EquivalentExchangeSpiritOption() : CustomCardModel(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    // AARTPORTRAIT option screen portrait
    public override string? CustomPortraitPath =>
        "card_portraits/equivalent_exchange_spirit_option.png".ImagePath();

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Amount", 0)];

    /// <summary>同 <see cref="EquivalentExchangeBarrierOption.Create"/>：必须绑定 Owner。</summary>
    public static EquivalentExchangeSpiritOption Create(Player owner, int amount)
    {
        var option = owner.RunState.CreateCard<EquivalentExchangeSpiritOption>(owner);
        option.DynamicVars["Amount"].BaseValue = amount;
        return option;
    }

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc("灵能 → 灵障", "将 {Amount} 点灵能转化为等量灵障。"),
        _ => new CardLoc("Spirit to Barrier", "Convert {Amount} Spirit into Spirit Barrier.")
    };
}
