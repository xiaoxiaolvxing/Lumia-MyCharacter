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
/// #43 魂障叠甲：获得 5 (7) 层灵障。
/// 灵术 3：使你当前灵障层数再增加 50%（向上取整，增量上限 12 (16) 层；
/// 受【降灵】×1.5 时增量变成 75%，上限同步为 18 (24)）。
///
/// 实现：先加基础层数，再按「当前层数的百分比」计算增量。
/// 增量上限本身也是灵术数值，因此同样受倍率放大。
/// </summary>
public sealed class SoulBarrierStack() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Barrier", 5),
        new DynamicVar("Cap", 12)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "魂障叠甲",
            "获得 {Barrier:diff()} 层灵障。灵术 3：使你当前灵障层数再增加 50%（向上取整，增量上限 {Cap:diff()} 层；降灵时变为 75%，上限同步 ×1.5）。",
            ("flavor", "一层灵气不够厚，那就把整条街的游魂都叫过来搭人墙！")),
        _ => new CardLoc(
            "Soul Barrier Stack",
            "Gain {Barrier:diff()} Spirit Barrier. Spiritcraft 3: Increase your current Spirit Barrier by another 50% (rounded up, cap {Cap:diff()}; 75% in Seance with the cap ×1.5).",
            ("flavor", "One layer of spirit energy is not enough. Call every wandering soul on the street to form a wall."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.GainSpiritBarrier(
            choiceContext,
            cardPlay.Player,
            DynamicVars["Barrier"].IntValue,
            this);

        var barrierAmount = cardPlay.Player.Creature
            .GetPower<MyCharacter.MyCharacterCode.Powers.SpiritBarrierPower>()?.Amount ?? 0;
        if (barrierAmount <= 0)
        {
            return;
        }

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            async () =>
            {
                var multiplier = MyCharacterMechanics.SpiritcraftMultiplier(cardPlay.Player);
                var percent = 50m * multiplier;
                var cap = (int)decimal.Floor(DynamicVars["Cap"].IntValue * multiplier);

                var increase = (int)Math.Ceiling(barrierAmount * percent / 100m);
                increase = Math.Min(increase, cap);
                if (increase <= 0)
                {
                    return;
                }

                await MyCharacterMechanics.GainSpiritBarrier(choiceContext, cardPlay.Player, increase, this);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Barrier"].UpgradeValueBy(2);
        DynamicVars["Cap"].UpgradeValueBy(4);
    }
}

/// <summary>
/// #44 索命催告：造成 8 (11) 点伤害，施加 4 (6) 层灵祟。
/// 灵术 3：目标立即失去等同于其当前灵祟层数 50% (75%) 的生命
/// （向下取整，不消耗灵祟，并立刻判定灵祟即死）。
/// </summary>
public sealed class DeathWarrant() : MyCharacterCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8, DamageProps.card),
        new DynamicVar("Haunting", 4),
        new DynamicVar("Percent", 50)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "索命催告",
            "造成 {Damage:diff()} 点伤害，施加 {Haunting:diff()} 层灵祟。灵术 3：目标立即失去等同于其当前灵祟层数 {Percent:diff()}% 的生命（向下取整，不消耗灵祟，并立刻判定灵祟即死）。",
            ("flavor", "“灵界物业通知单：您的阳间居留额度即将到期，请尽快办理退房！”")),
        _ => new CardLoc(
            "Death Warrant",
            "Deal {Damage:diff()} damage. Apply {Haunting:diff()} Haunting. Spiritcraft 3: The target immediately loses HP equal to {Percent:diff()}% of its Haunting (rounded down, Haunting is not consumed, then check Haunting death).",
            ("flavor", "Spirit Realm Property Notice: your mortal residency is expiring. Please check out promptly."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);
        await MyCharacterMechanics.ApplyHaunting(
            choiceContext,
            target,
            DynamicVars["Haunting"].IntValue,
            cardPlay.Player.Creature,
            this);

        if (!target.IsAlive)
        {
            return;
        }

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            async () =>
            {
                if (!target.IsAlive)
                {
                    return;
                }

                var haunting = target.GetPower<Powers.HauntingPower>()?.Amount ?? 0;
                if (haunting <= 0)
                {
                    return;
                }

                // 失去生命属于伤害类效果，不吃【降灵】倍率（倍率只作用于灵障/灵祟获得量）。
                var percent = DynamicVars["Percent"].IntValue;
                var loss = (int)Math.Floor(haunting * percent / 100m);
                if (loss <= 0)
                {
                    return;
                }

                await CreatureCmd.SetCurrentHp(target, Math.Max(0m, target.CurrentHp - loss));
                await MyCharacterMechanics.CheckHauntingDeath(choiceContext, target, this);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Haunting"].UpgradeValueBy(2);
        DynamicVars["Percent"].UpgradeValueBy(25);
    }
}
