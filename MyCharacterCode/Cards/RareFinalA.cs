using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #73 神探的奇思妙想：每当你随机弃掉一张牌时，改为将其置于抽牌堆顶，使其本场战斗费用减少 1，
/// 并获得 1 点【线索】与 1 点【灵能】。
/// </summary>
public sealed class DetectivesWhim() : MyCharacterCard(1, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "神探的奇思妙想",
            "每当你随机弃掉一张牌时，改为将其置于抽牌堆顶，使其本场战斗费用减少 1，并获得 1 点线索与 1 点灵能。",
            ("flavor", "别人眼里的冒失意外，全都是露弥娅早就计算好的（她自己死不承认是蒙的）。")),
        _ => new CardLoc(
            "Detective's Whim",
            "Whenever you discard a card at random, put it on top of your draw pile instead, reduce its cost by 1 for this combat, and gain 1 Clue and 1 Spirit.",
            ("flavor", "Every accident is planned, insists Lumia, who absolutely did not just get lucky."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DetectivesWhimPower>(
            choiceContext,
            cardPlay.Player.Creature,
            1,
            cardPlay.Player.Creature,
            this);
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>
/// #74 双界大搜查：造成 7 (9) 点伤害 3 次。
/// 灵术 3：每个实际命中段获得 2 (3) 层【灵障】（包括击杀目标的命中段）；目标存活时，按命中段数施加 3 (4) 层【灵祟】。
/// 推演 2：再攻击 1 次并抽 2 张牌。
/// </summary>
public sealed class DualWorldSweep() : MyCharacterCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7, DamageProps.card),
        new DynamicVar("Hits", 3),
        new DynamicVar("Haunting", 3),
        new DynamicVar("Barrier", 2),
        // 卡面显示灵术段每段灵祟/灵障缩放值（降灵中 ×1.5）。
        new SpiritcraftScaledVar("ScaledHaunting", "Haunting",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card, 3)),
        new SpiritcraftScaledVar("ScaledBarrier", "Barrier",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card, 3))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "双界大搜查",
            "造成 {Damage:diff()} 点伤害 {Hits} 次。灵术 3：每个命中段获得 {ScaledBarrier:diff()} 层灵障（包括击杀目标的命中段）；若目标存活，则按命中段数施加 {ScaledHaunting:diff()} 层灵祟。推演 2：再攻击 1 次并抽 2 张牌。（先判定灵术，再判定推演。）",
            ("flavor", "人界警察局和灵界审判司联合执法——哪怕钻进地缝里也把你揪出来！")),
        _ => new CardLoc(
            "Dual-World Sweep",
            "Deal {Damage:diff()} damage {Hits} times. Spiritcraft 3: Each landed hit grants {ScaledBarrier:diff()} Spirit Barrier, including a hit that kills the target. If the target survives, apply {ScaledHaunting:diff()} Haunting per landed hit. Predict 2: Attack once more and draw 2 cards. (Spiritcraft resolves first.)",
            ("flavor", "Mortal police and spirit judges, working together. Not even a crack in the floor will hide you."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;

        // 同牌双关键字：先判定【灵术】，再判定【推演】。
        var spiritcraftMultiplier = 1m;
        var spiritcraftActive = await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            () => Task.CompletedTask,
            onSuccess: multiplier => spiritcraftMultiplier = multiplier);

        await Attack(target, DynamicVars["Hits"].IntValue, spiritcraftActive);

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                await Attack(target, 1, spiritcraftActive);
                await CardPileCmd.Draw(choiceContext, 2, cardPlay.Player, false);
            });

        async Task Attack(Creature enemy, int count, bool withSpiritcraft)
        {
            var command = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                .FromCard(this, cardPlay)
                .Targeting(enemy)
                .WithHitCount(count)
                .Execute(choiceContext);

            if (!withSpiritcraft)
            {
                return;
            }

            // 各次攻击后按其结果计段；即使命中段中的最后一击击杀目标，仍发放对应灵障。
            var landed = command.Results.SelectMany(r => r).Count(r => r.Receiver == enemy);
            if (landed <= 0)
            {
                return;
            }

            if (enemy.IsAlive)
            {
                await MyCharacterMechanics.ApplyHaunting(
                    choiceContext,
                    enemy,
                    landed * MyCharacterMechanics.ScaleSpiritcraft(
                        cardPlay.Player,
                        DynamicVars["Haunting"].IntValue,
                        spiritcraftMultiplier),
                    cardPlay.Player.Creature,
                    this);
            }

            await MyCharacterMechanics.GainSpiritBarrier(
                choiceContext,
                cardPlay.Player,
                landed * MyCharacterMechanics.ScaleSpiritcraft(
                    cardPlay.Player,
                    DynamicVars["Barrier"].IntValue,
                    spiritcraftMultiplier),
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Haunting"].UpgradeValueBy(1);
        DynamicVars["Barrier"].UpgradeValueBy(1);
    }
}

/// <summary>
/// #75 真相与怪谈的终幕：造成 22 (30) 点伤害；
/// 本场战斗累计消耗的每点【线索】或【灵能】使伤害增加 2 (3) 点；打出时按累计消耗点数获得【灵障】，最多 20 (30) 层。
/// </summary>
public sealed class FinaleOfTruthAndTales() : MyCharacterCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        // 卡面伤害动态计算：基础值 + 附加值 × 本场已消耗资源数（同原版《完美一击》模式）。
        new CalculationBaseVar(22),
        new ExtraDamageVar(2),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (card, _) => LumiaCombatState.TryGet(card.Owner)?.TotalResourcesSpent ?? 0),
        new DynamicVar("BarrierCap", 20)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "真相与怪谈的终幕",
            "造成 {CalculatedDamage:diff()} 点伤害。本场战斗每消耗 1 点线索或灵能，伤害增加 {ExtraDamage:diff()} 点；打出时，按累计消耗点数获得灵障（上限 {BarrierCap:diff()} 层）。",
            ("flavor", "“委托圆满解决！那么——尾款是用金币结，还是用灵界布丁结呢？”")),
        _ => new CardLoc(
            "Finale of Truth and Tales",
            "Deal {CalculatedDamage:diff()} damage. For each Clue or Spirit spent this combat, this deals {ExtraDamage:diff()} more damage. When played, gain Spirit Barrier equal to the total spent (max {BarrierCap:diff()}).",
            ("flavor", "\"Case closed! So, will you pay in gold, or in spirit-realm pudding?\""))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var spent = LumiaCombatState.TryGet(cardPlay.Player)?.TotalResourcesSpent ?? 0;

        // 打出时按公式取数（基础 + 已消耗资源 × 附加值），不依赖卡面预览值，
        // 与 {CalculatedDamage} 显示公式完全一致；力量等钩子由伤害管线另行结算。
        await DamageCmd.Attack(DynamicVars.CalculationBase.BaseValue + DynamicVars.ExtraDamage.BaseValue * spent)
            .FromCard(this, cardPlay)
            .Targeting(cardPlay.Target!)
            .Execute(choiceContext);

        var barrier = Math.Min(spent, DynamicVars["BarrierCap"].IntValue);
        if (barrier > 0)
        {
            await MyCharacterMechanics.GainSpiritBarrier(choiceContext, cardPlay.Player, barrier, this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(8);
        DynamicVars.ExtraDamage.UpgradeValueBy(1);
        DynamicVars["BarrierCap"].UpgradeValueBy(10);
    }
}
