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
/// #60 唯一真相：造成 18 (24) 点伤害。若处于【明察】，基础伤害改为 22 (28) 点，
/// 且若击杀目标则获得 2 点能量与 4 点【线索】。
/// 推演 3：本回合你的攻击伤害翻倍（Double Damage）。
/// </summary>
public sealed class SoleTruth() : MyCharacterCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(18, DamageProps.card),
        new DynamicVar("InsightDamage", 22)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "唯一真相",
            "造成 {Damage:diff()} 点伤害。若处于明察，基础伤害改为 {InsightDamage:diff()} 点，且若击杀目标则获得 2 点能量与 4 点线索。推演 3：本回合你的攻击伤害翻倍。",
            ("flavor", "“迷雾散尽之后，留在原地的就是无可辩驳的唯一真相！”")),
        _ => new CardLoc(
            "Sole Truth",
            "Deal {Damage:diff()} damage. If in Insight, deal {InsightDamage:diff()} base damage instead, and if this kills the target gain 2 Energy and 4 Clue. Predict 3: Double your Attack damage this turn.",
            ("flavor", "\"When the fog clears, what remains is the one truth that cannot be argued.\""))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        var inInsight = LumiaStance.InInsight(cardPlay.Player);
        var amount = inInsight
            ? DynamicVars["InsightDamage"].IntValue
            : DynamicVars.Damage.BaseValue;

        // 快照打出前的线索：推演判定只认快照，
        // 击杀奖励产出的线索不喂给推演门槛。
        var clueBefore = MyCharacterMechanics.ClueAmount(cardPlay.Player);

        var wasAlive = target.IsAlive;
        await DamageCmd.Attack(amount).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        // 击杀奖励只在【明察】下提供。
        if (inInsight && wasAlive && !target.IsAlive)
        {
            await PlayerCmd.GainEnergy(2, cardPlay.Player);
            await MyCharacterMechanics.GainClue(
                choiceContext,
                cardPlay.Card.CombatState!,
                cardPlay.Player,
                4,
                this);
        }

        // 推演 3：翻倍在本次伤害之后生效，服务本回合后续攻击。
        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            3,
            () => MyCharacterMechanics.GainDoubleDamage(choiceContext, cardPlay.Player),
            availableClue: clueBefore);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(6);
        DynamicVars["InsightDamage"].UpgradeValueBy(6);
    }
}

/// <summary>
/// #61 全知推理：获得 6 (8) 点【线索】，并使本回合内所有【推演 X】触发的效果结算 2 次
/// （仅结算两次效果，不重复扣费）。消耗。
/// </summary>
public sealed class OmniscientDeduction : MyCharacterCard
{
    public OmniscientDeduction() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Clue", 6)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "全知推理",
            "获得 {Clue:diff()} 点线索，并使本回合内所有推演 X 触发的效果结算 2 次（仅结算两次效果，不重复扣费）。消耗。",
            ("flavor", "脑海里的齿轮咔哒咔哒转成残影，连敌人三步之后的呼吸都被算准了。")),
        _ => new CardLoc(
            "Omniscient Deduction",
            "Gain {Clue:diff()} Clue. All Predict X effects resolve twice this turn (the effect resolves twice, the cost is paid only once). Exhaust.",
            ("flavor", "The gears in her head spin into a blur, down to the enemy's third breath from now."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);

        var state = LumiaCombatState.TryGet(cardPlay.Player);
        if (state is not null)
        {
            // TryPredict 每次触发消耗 1 点待结算次数并把效果跑两遍；
            // 用一个大数字代表「本回合剩余的所有推演都双结算」，
            // 回合级标记会在下一回合自动清零（LumiaCombatState.EnsureTurn）。
            state.DoubleNextPredict = 99;
        }
    }

    protected override void OnUpgrade() => DynamicVars["Clue"].UpgradeValueBy(2);
}
