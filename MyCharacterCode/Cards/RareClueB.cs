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
/// #62 完美重现：你的【明察】在回合结束时不再自动退出（仅在切入【降灵】时顶掉）；
/// 每回合首次触发【推演】时获得 1 点能量并抽 0 (1) 张牌。
/// </summary>
public sealed class PerfectRecreation() : MyCharacterCard(2, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "完美重现",
            "你的明察在回合结束时不再自动退出（仅在切入降灵时顶掉）；每回合首次触发推演时获得 1 点能量。{IfUpgraded:show:并且抽 1 张牌。|}",
            ("flavor", "一旦抓住了案件的主线，就算天塌下来也别想打断本侦探的思路！")),
        _ => new CardLoc(
            "Perfect Recreation",
            "Your Insight no longer ends at the end of your turn (only entering Seance removes it). The first time you trigger Predict each turn, gain 1 Energy. {IfUpgraded:show:Draw 1 card.|}",
            ("flavor", "Once she has the main thread, nothing short of the sky falling will interrupt her."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<PerfectRecreationPower>(
            choiceContext,
            cardPlay.Player.Creature,
            1,
            cardPlay.Player.Creature,
            this);

        if (power is not null)
        {
            // 抽牌数挂在能力牌上：未升级 0，升级 1。
            power.DynamicVars["Draw"].BaseValue = IsUpgraded ? 1 : 0;
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>
/// #63 铁证如山：对所有敌人造成 9 (12) 点伤害；
/// 打出时你每拥有 1 点【线索】，本次伤害额外 +2 (+3)，
/// 并获得等同于该额外伤害总量的格挡（每 1 点线索加 2 (3) 格挡）。
/// </summary>
public sealed class IroncladEvidence() : MyCharacterCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        // 卡面伤害动态计算：基础值 + 附加值 × 当前线索数（同原版《完美一击》模式）。
        new CalculationBaseVar(9),
        new ExtraDamageVar(2),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (card, _) => MyCharacterMechanics.ClueAmount(card.Owner))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "铁证如山",
            "对所有敌人造成 {CalculatedDamage:diff()} 点伤害；打出时你每拥有 1 点线索，本次伤害额外 +{ExtraDamage:diff()}，并获得等同于该额外伤害总量的格挡（每 1 点线索加 {ExtraDamage:diff()} 格挡）。",
            ("flavor", "一叠比人还高的案卷直接从半空砸下来，在物理意义上确实“如山”。")),
        _ => new CardLoc(
            "Ironclad Evidence",
            "Deal {CalculatedDamage:diff()} damage to ALL enemies. For each Clue you have, this deals {ExtraDamage:diff()} more damage and you gain that much Block ({ExtraDamage:diff()} Block per Clue).",
            ("flavor", "A stack of case files taller than a person falls from above. Mountainous, literally."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 总伤害 = 基础值 + 当前线索 × 附加值，与卡面 {CalculatedDamage} 公式一致。
        var clue = MyCharacterMechanics.ClueAmount(cardPlay.Player);
        var bonus = clue * DynamicVars.ExtraDamage.IntValue;
        var total = DynamicVars.CalculationBase.BaseValue + bonus;

        await MyCharacterMechanics.DamageAllEnemies(choiceContext, cardPlay, total, this);

        if (bonus > 0)
        {
            await CreatureCmd.GainBlock(
                cardPlay.Player.Creature,
                bonus,
                ValueProp.Unpowered,
                null);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(3);
        DynamicVars.ExtraDamage.UpgradeValueBy(1);
    }
}
