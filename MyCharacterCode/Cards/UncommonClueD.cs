using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #35 密室拆解：造成 10 (14) 点伤害；击碎目标至多 10 (16) 点格挡，
/// 若成功击碎了任意格挡，获得 3 (4) 点线索并给予 1 层易伤。
/// 结算顺序：先击碎格挡，再结算伤害。
/// </summary>
public sealed class SealedRoomBreaker() : MyCharacterCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(10, DamageProps.card),
        new DynamicVar("Break", 10),
        new DynamicVar("Clue", 3)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "密室拆解",
            "造成 {Damage:diff()} 点伤害；击碎目标至多 {Break:diff()} 点格挡，若成功击碎了任意格挡，获得 {Clue:diff()} 点线索并给予 1 层易伤。",
            ("flavor", "世上没有真正的密室，如果有，那就是撬棍还不够长。")),
        _ => new CardLoc(
            "Sealed Room Breaker",
            "Deal {Damage:diff()} damage. Break up to {Break:diff()} of the target's Block. If any Block was broken, gain {Clue:diff()} Clue and apply 1 Vulnerable.",
            ("flavor", "There is no such thing as a sealed room. If there is, the crowbar is too short."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;

        // 先击碎格挡，再结算伤害（说明书要求）。
        var broken = await MyCharacterMechanics.BreakBlock(
            choiceContext,
            target,
            DynamicVars["Break"].IntValue,
            cardPlay.Player.Creature);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        if (broken > 0)
        {
            await MyCharacterMechanics.GainClue(
                choiceContext,
                cardPlay.Card.CombatState!,
                cardPlay.Player,
                DynamicVars["Clue"].IntValue,
                this);

            if (target.IsAlive)
            {
                await PowerCmd.Apply<VulnerablePower>(
                    choiceContext,
                    target,
                    1,
                    cardPlay.Player.Creature,
                    this);
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Break"].UpgradeValueBy(6);
        DynamicVars["Clue"].UpgradeValueBy(1);
    }
}

/// <summary>
/// #36 结案陈词：造成 14 (18) 点伤害。
/// 推演 2：本场战斗中你每进入过 1 次【明察】，该牌额外造成 6 (9) 点伤害。卡面伤害动态显示总和。
/// </summary>
public sealed class ClosingArgument() : MyCharacterCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        // 卡面伤害动态计算：基础值 + 附加值 × 进入明察次数（仅推演 2 可触发时计入）。
        new CalculationBaseVar(14),
        new ExtraDamageVar(6),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (card, _) =>
            {
                var state = LumiaCombatState.TryGet(card.Owner);
                var entries = state?.InsightEntries ?? 0;
                if (entries <= 0)
                {
                    return 0;
                }

                var affordable = state?.FreeNextPredictOrSpiritcraft == true
                    || MyCharacterMechanics.ClueAmount(card.Owner) >= 2;
                return affordable ? entries : 0;
            })
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "结案陈词",
            "造成 {CalculatedDamage:diff()} 点伤害。推演 2：本场战斗中你每进入过 1 次明察，该牌额外造成 {ExtraDamage:diff()} 点伤害。",
            ("flavor", "「综上所述，你的败因只有一个——惹到了正在长身体的灵隙侦探！」")),
        _ => new CardLoc(
            "Closing Argument",
            "Deal {CalculatedDamage:diff()} damage. Predict 2: Deal {ExtraDamage:diff()} more damage for each time you entered Insight this combat.",
            ("flavor", "In summary, your only mistake was picking a fight with a growing detective."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        // 主伤害用 CalculationBase（= 基础值），推演追加段单独结算；
        // 总和与卡面 {CalculatedDamage} 的公式一致（追加段按命中时线索门槛判定）。
        await DamageCmd.Attack(DynamicVars.CalculationBase.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                var entries = LumiaCombatState.TryGet(cardPlay.Player)?.InsightEntries ?? 0;
                if (entries <= 0 || !target.IsAlive)
                {
                    return;
                }

                await DamageCmd.Attack(DynamicVars.ExtraDamage.IntValue * entries)
                    .FromCard(this, cardPlay)
                    .Targeting(target)
                    .Execute(choiceContext);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(4);
        DynamicVars.ExtraDamage.UpgradeValueBy(3);
    }
}
