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
/// 推演 2：本回合每对敌方造成过一次攻击伤害，额外抽 1 张牌（最多 2 (3) 张），
/// 并给予目标 1 层【虚弱】。
///
/// ⚠️ 近似说明（施工须知指定）：
/// 「本回合对敌方造成过几次攻击伤害」是全局攻击命中计数，
/// 原版没有任何公开 API 能读到，因此这里按「**本牌本次打出的实际命中次数**」近似：
/// 每有一段伤害真正落到存活目标身上就记 1 次，抽牌数 = min(命中次数, 上限)。
/// 上限仍取说明书的 2 (3)。由于本牌只有 2 段，升级后的上限 3 实际不会超过 2 次命中。
/// </summary>
public sealed class CrossExamination() : MyCharacterCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    /// <summary>本牌固定 2 段伤害（说明书未提供可升级段数）。</summary>
    private const int HitCount = 2;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4, DamageProps.card),
        new DynamicVar("DrawCap", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "交叉盘问",
            "造成 {Damage:diff()} 点伤害 2 次。推演 2：本牌每段伤害命中，额外抽 1 张牌（最多抽 {DrawCap:diff()} 张），并给予目标 1 层虚弱。",
            ("flavor", "「你刚才说你在睡觉，那你鞋底的夜光苔藓是怎么回事？说！」")),
        _ => new CardLoc(
            "Cross-Examination",
            "Deal {Damage:diff()} damage 2 times. Predict 2: Draw 1 card for each hit of this card's damage (up to {DrawCap:diff()}), and apply 1 Weak to the target.",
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
        var draw = Math.Min(hits, DynamicVars["DrawCap"].IntValue);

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
        DynamicVars["DrawCap"].UpgradeValueBy(1);
    }
}
