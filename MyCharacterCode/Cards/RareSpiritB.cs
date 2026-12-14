using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #69 破障天罚：对所有敌人造成 11 (15) 点伤害。
/// 灵术 4：对每名敌人额外造成等同于其当前【灵祟】层数 1 (1.5) 倍的伤害
/// （附加伤害不吃【降灵】倍率——倍率只作用于灵障/灵祟获得量；结算后再检查【灵祟】即死）。
/// 卡面数字按灵祟最高的敌人动态预览总伤。
/// </summary>
public sealed class BarrierBreakingJudgment() : MyCharacterCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        // 卡面 {CalculatedDamage} = 基础伤害 + 目标灵祟 × (升级 1.5)；
        // 无悬停目标（AOE 预览）时按灵祟最高的敌人计。
        new CalculationBaseVar(11),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (card, target) =>
            {
                if (!MyCharacterMechanics.SpiritcraftReadyForDisplay(card.Owner, 4))
                {
                    return 0m;
                }

                var factor = card.IsUpgraded ? 1.5m : 1m;
                var haunting = target is not null
                    ? target.GetPower<HauntingPower>()?.Amount ?? 0
                    : card.CombatState?.Enemies
                        .Where(e => e.IsAlive)
                        .Select(e => e.GetPower<HauntingPower>()?.Amount ?? 0)
                        .DefaultIfEmpty(0)
                        .Max()
                      ?? 0;
                return decimal.Floor(haunting * factor);
            })
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "破障天罚",
            "对所有敌人造成 {CalculationBase:diff()} 点伤害。灵术 4：再对每名敌人额外造成等同于其当前灵祟层数 {IfUpgraded:show:1.5|1} 倍的伤害（卡面数字按灵祟最高的敌人预览总伤，结算后再检查灵祟即死）。",
            ("flavor", "攒了整整一记事本的怨气账单，今天连本带利一起结清！")),
        _ => new CardLoc(
            "Barrier-Breaking Judgment",
            "Deal {CalculationBase:diff()} damage to ALL enemies. Spiritcraft 4: Deal additional damage to each enemy equal to {IfUpgraded:show:1.5|1}× its Haunting (the card number previews the total for the highest-Haunting enemy, then check Haunting death).",
            ("flavor", "A whole notebook of grudges, settled today with interest."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combatState = cardPlay.Card.CombatState!;

        await MyCharacterMechanics.DamageAllEnemies(
            choiceContext,
            cardPlay,
            DynamicVars.CalculationBase.IntValue,
            this);

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            4,
            async () =>
            {
                foreach (var enemy in combatState.Enemies.Where(e => e.IsAlive).ToList())
                {
                    var haunting = enemy.GetPower<HauntingPower>()?.Amount ?? 0;
                    if (haunting <= 0)
                    {
                        continue;
                    }

                    // 附加伤害不吃【降灵】倍率；升级版按 1.5 倍（向下取整）。
                    var extra = (int)decimal.Floor(haunting * (IsUpgraded ? 1.5m : 1m));
                    if (extra <= 0)
                    {
                        continue;
                    }

                    await CreatureCmd.Damage(
                        choiceContext,
                        enemy,
                        extra,
                        DamageProps.nonCardUnpowered,
                        this,
                        cardPlay);
                }

                // 结算完额外伤害后再统一做【灵祟】即死判定。
                foreach (var enemy in combatState.Enemies.Where(e => e.IsAlive).ToList())
                {
                    await MyCharacterMechanics.CheckHauntingDeath(choiceContext, enemy, this);
                }
            });
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(4);
}

/// <summary>
/// #71 表里双生：解除【明察】与【降灵】的互斥 —— 若在一种姿态中触发/进入另一种姿态，
/// 不再顶掉旧姿态，而是同时保有两者的全部常驻效果（回合结束时常规姿态仍按各自规则退出）。
/// </summary>
public sealed class DualNature() : MyCharacterCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "表里双生",
            "解除明察与降灵的互斥：若在一种姿态中触发或进入另一种姿态，不再顶掉旧姿态，而是同时保有两者的全部常驻效果（回合结束时常规姿态仍按各自规则退出）。",
            ("flavor", "左眼看穿人界诡计，右眼号令幽冥百鬼——这才是真正的“灵隙侦探”！")),
        _ => new CardLoc(
            "Dual Nature",
            "Insight and Seance no longer exclude each other: entering one while in the other no longer removes the old stance, and you keep both sets of passive effects (each stance still exits by its own rule at end of turn).",
            ("flavor", "One eye sees through mortal tricks, the other commands a hundred ghosts. That is a true Rift Detective."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DualNaturePower>(
            choiceContext,
            cardPlay.Player.Creature,
            1,
            cardPlay.Player.Creature,
            this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>
/// #72 怀表逆转：使你当前的【线索】与【灵能】数量全部翻倍，然后抽 2 (3) 张牌。
/// 升级后额外：获得 1 点能量。消耗。
/// （翻倍后若【线索】>= 6 且未处于【明察】，照常触发进入【明察】。）
/// </summary>
public sealed class WatchReversal : MyCharacterCard
{
    public WatchReversal() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "怀表逆转",
            "使你当前的线索与灵能数量全部翻倍，然后抽 {Cards:diff()} 张牌。{IfUpgraded:show:获得 1 点能量。|}消耗。",
            ("flavor", "把双面怀表的发条一口气拧到底，连时间都得听她指挥倒着走。")),
        _ => new CardLoc(
            "Watch Reversal",
            "Double your current Clue and Spirit, then draw {Cards:diff()} cards. {IfUpgraded:show:Gain 1 Energy.|}Exhaust.",
            ("flavor", "Wind the watch all the way and even time runs backwards on her orders."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var clue = MyCharacterMechanics.Clue(cardPlay.Player);
        var spirit = MyCharacterMechanics.Spirit(cardPlay.Player);

        if (clue is not null)
        {
            clue.ModifyAmount(clue.Amount);
        }

        if (spirit is not null)
        {
            spirit.ModifyAmount(spirit.Amount);
        }

        // 翻倍后可能触发自动进入【明察】。
        await MyCharacterMechanics.TryAutoEnterInsight(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            this);

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, cardPlay.Player, false);

        if (IsUpgraded)
        {
            await PlayerCmd.GainEnergy(1, cardPlay.Player);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}
