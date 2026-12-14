using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #64 福尔摩斯之眼：获得 4 (5) 点【线索】，抽 3 (4) 张牌；
/// 本回合你手牌中所有牌（升级前：攻击牌）费用减少 1 点。消耗。
/// </summary>
public sealed class HolmesEye : MyCharacterCard
{
    public HolmesEye() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Clue", 4),
        new CardsVar(3)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "福尔摩斯之眼",
            "获得 {Clue:diff()} 点线索，抽 {Cards:diff()} 张牌；本回合你手牌中所有{IfUpgraded:show:牌|攻击牌}费用减少 1 点。消耗。",
            ("flavor", "“致敬前辈的最佳方式，就是比前辈破案更快一点点！”")),
        _ => new CardLoc(
            "Eye of Holmes",
            "Gain {Clue:diff()} Clue. Draw {Cards:diff()} cards. All {IfUpgraded:show:cards|Attacks} in your hand cost 1 less this turn. Exhaust.",
            ("flavor", "\"The best tribute to the master is solving it a little faster.\""))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, cardPlay.Player, false);

        var hand = cardPlay.Player.PlayerCombatState?.Hand.Cards;
        if (hand is null)
        {
            return;
        }

        // 未升级只减攻击牌，升级后手牌全减。
        var targets = IsUpgraded
            ? hand.ToList()
            : hand.Where(c => c.Type == CardType.Attack).ToList();

        foreach (var card in targets)
        {
            card.EnergyCost.AddThisTurn(-1, reduceOnly: true);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Clue"].UpgradeValueBy(1);
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}

/// <summary>
/// #66 黄泉敕判：造成 15 (20) 点伤害。
/// 灵术 4：施加 14 (20) 层【灵祟】，并给予目标 2 层【脆弱化】
/// （使易伤与虚弱效果翻倍 2 回合）。
/// </summary>
public sealed class YomiVerdict() : MyCharacterCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(15, DamageProps.card),
        new DynamicVar("Haunting", 14),
        new DynamicVar("Debilitate", 2),
        // 灵祟获得量吃降灵倍率，显示缩放值；脆弱化不吃倍率，保持静态。
        new SpiritcraftScaledVar("ScaledHaunting", "Haunting",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card.Owner, 4))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "黄泉敕判",
            "造成 {Damage:diff()} 点伤害。灵术 4：施加 {ScaledHaunting:diff()} 层灵祟，并给予目标 {Debilitate:diff()} 层脆弱化（使易伤与虚弱效果翻倍 2 回合）。",
            ("flavor", "当怀表的反面指针走完最后一格，连死神都得按她的卷宗签字画押。")),
        _ => new CardLoc(
            "Yomi Verdict",
            "Deal {Damage:diff()} damage. Spiritcraft 4: Apply {ScaledHaunting:diff()} Haunting and {Debilitate:diff()} Debilitate (doubles Vulnerable and Weak for 2 turns).",
            ("flavor", "When the watch's reverse hand finishes its last tick, even Death signs her file."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            4,
            async () =>
            {
                // 【灵祟】获得量吃【降灵】倍率；脆弱化不吃倍率。
                await MyCharacterMechanics.ApplyHaunting(
                    choiceContext,
                    target,
                    MyCharacterMechanics.ScaleSpiritcraft(cardPlay.Player, DynamicVars["Haunting"].IntValue),
                    cardPlay.Player.Creature,
                    this);

                await MyCharacterMechanics.ApplyDebilitate(
                    choiceContext,
                    target,
                    DynamicVars["Debilitate"].IntValue,
                    cardPlay.Player.Creature,
                    this);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5);
        DynamicVars["Haunting"].UpgradeValueBy(6);
    }
}
