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
/// #11 交叉盘问：造成 4 (6) 点伤害 2 次。
/// 推演 2：本牌每段攻击命中时额外抽 1 张牌（最多 2 张），
/// 并在目标仍存活时给予 1 层【虚弱】。
/// 命中数按 DamageCmd 返回结果中 Receiver 为目标的记录数计算；抽牌数不超过固定上限 2。
/// </summary>
public sealed class CrossExamination() : MyCharacterCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    /// <summary>本牌固定 2 段伤害（说明书未提供可升级段数）。</summary>
    private const int HitCount = 2;
    private const int DrawCap = 2;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4, DamageProps.card)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "交叉盘问",
            "造成 {Damage:diff()} 点伤害 2 次。推演 2：本牌每命中 1 次，抽 1 张牌（最多 2 张）；若目标仍存活，给予其 1 层虚弱。",
            ("flavor", "「你刚才说你在睡觉，那你鞋底的夜光苔藓是怎么回事？说！」")),
        _ => new CardLoc(
            "Cross-Examination",
            "Deal {Damage:diff()} damage 2 times. Predict 2: Draw 1 card per hit of this card (up to 2). If the target is still alive, apply 1 Weak.",
            ("flavor", "You said you were asleep. Then explain the glow moss on your boots!"))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;

        var command = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .WithHitCount(HitCount)
            .Execute(choiceContext);

        // 实际命中段数：目标中途死亡时引擎会截断后续段。
        var hits = command.Results.SelectMany(r => r).Count(r => r.Receiver == target);
        var draw = Math.Min(hits, DrawCap);

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                if (draw > 0)
                {
                    await CardPileCmd.Draw(choiceContext, draw, cardPlay.Player, false);
                }

                if (target.IsAlive)
                {
                    await PowerCmd.Apply<WeakPower>(
                        choiceContext,
                        target,
                        1,
                        cardPlay.Player.Creature,
                        this);
                }
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
    }
}
