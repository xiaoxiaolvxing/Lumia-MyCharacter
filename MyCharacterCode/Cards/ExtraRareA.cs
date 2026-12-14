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
/// #85 灵障反击：获得 8 (11) 层【灵障】。
/// 灵术 3 成功后，反击能力持续至敌方回合结束；每次敌方攻击命令中，灵障首次抵消伤害时，对攻击者造成 6 (9) 点伤害并施加 2 (3) 层【灵祟】。
/// </summary>
public sealed class BarrierCounter() : MyCharacterCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Barrier", 8),
        new DynamicVar("Damage", 6),
        new DynamicVar("Haunting", 2),
        // 灵祟获得量吃降灵倍率，显示缩放值；反击伤害不吃倍率，保持静态。
        new SpiritcraftScaledVar("ScaledHaunting", "Haunting",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card, 3))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "灵障反击",
            "获得 {Barrier:diff()} 层灵障。灵术 3：效果持续至敌方回合结束；每次敌方攻击命令中，灵障首次抵消伤害时，对攻击者造成 {Damage:diff()} 点伤害并施加 {ScaledHaunting:diff()} 层灵祟。",
            ("flavor", "撞上符纸墙的倒霉蛋很快会发现：那面墙还会还手。")),
        _ => new CardLoc(
            "Barrier Counter",
            "Gain {Barrier:diff()} Spirit Barrier. Spiritcraft 3: This effect lasts until the end of the enemy turn. During each enemy attack, the first time your Spirit Barrier prevents damage, deal {Damage:diff()} damage to the attacker and apply {ScaledHaunting:diff()} Haunting.",
            ("flavor", "Anyone who hits the talisman wall soon learns the wall hits back."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.GainSpiritBarrier(
            choiceContext,
            cardPlay.Player,
            DynamicVars["Barrier"].IntValue,
            this);

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            async () =>
            {
                var power = await PowerCmd.Apply<BarrierCounterPower>(
                    choiceContext,
                    cardPlay.Player.Creature,
                    DynamicVars["Damage"].IntValue,
                    cardPlay.Player.Creature,
                    this);

                if (power is not null)
                {
                    power.DynamicVars["Haunting"].BaseValue =
                        MyCharacterMechanics.ScaleSpiritcraft(cardPlay.Player, DynamicVars["Haunting"].IntValue);
                }
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Barrier"].UpgradeValueBy(3);
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["Haunting"].UpgradeValueBy(1);
    }
}

/// <summary>
/// #86 等价交换：选择一项：将你当前全部【灵障】转化为等量【灵能】；
/// 或将你当前全部【灵能】转化为等量【灵障】。（转化不触发消费互生。）
/// 升级后额外：抽 1 张牌。消耗。
/// </summary>
public sealed class EquivalentExchange : MyCharacterCard
{
    public EquivalentExchange() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "等价交换",
            "选择一项：将全部灵障转化为等量灵能，或将全部灵能转化为等量灵障。转化不触发消费互生。{IfUpgraded:show:抽 1 张牌。|}消耗。",
            ("flavor", "等价交换是炼金术的规矩；侦探的规矩是——先算清楚哪边更划算。")),
        _ => new CardLoc(
            "Equivalent Exchange",
            "Choose one: convert all Spirit Barrier into an equal amount of Spirit, or all Spirit into an equal amount of Spirit Barrier. Conversion does not trigger mutual consumption. {IfUpgraded:show:Draw 1 card.|}Exhaust.",
            ("flavor", "Alchemy says equal value. The detective's rule: first work out which side is worth more."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var barrier = cardPlay.Player.Creature.GetPower<SpiritBarrierPower>()?.Amount ?? 0;
        var spirit = MyCharacterMechanics.SpiritAmount(cardPlay.Player);

        var options = new List<MegaCrit.Sts2.Core.Models.CardModel>();
        if (barrier > 0)
        {
            options.Add(EquivalentExchangeBarrierOption.Create(cardPlay.Player, barrier));
        }

        if (spirit > 0)
        {
            options.Add(EquivalentExchangeSpiritOption.Create(cardPlay.Player, spirit));
        }

        if (options.Count > 0)
        {
            // 强制选择一项（不可取消），与《灵光一闪》等选择界面一致。
            var selected = await CardSelectCmd.FromChooseACardScreen(choiceContext, options, cardPlay.Player, false);
            switch (selected)
            {
                case EquivalentExchangeBarrierOption:
                {
                    var power = cardPlay.Player.Creature.GetPower<SpiritBarrierPower>();
                    if (power is not null)
                    {
                        await PowerCmd.Remove(power);
                    }

                    MyCharacterMechanics.GainSpirit(cardPlay.Player, barrier);
                    break;
                }
                case EquivalentExchangeSpiritOption:
                {
                    MyCharacterMechanics.Spirit(cardPlay.Player)!.ModifyAmount(-spirit);
                    await MyCharacterMechanics.GainSpiritBarrier(choiceContext, cardPlay.Player, spirit, this);
                    break;
                }
            }
        }

        if (IsUpgraded)
        {
            await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player, false);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>
/// #87 灵障风暴：对所有敌人造成 6 (9) 点伤害。
/// 灵术 4：对所有敌人额外造成等同于你当前【灵障】层数的伤害
/// （附加伤害不吃【降灵】倍率——倍率只作用于灵障/灵祟获得量）。
/// 卡面数字动态计入灵障附加（灵术可触发时）。
/// </summary>
public sealed class BarrierStorm() : MyCharacterCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        // 卡面 {CalculatedDamage} = 基础伤害 + 当前灵障（灵术 4 可触发时计入附加）。
        new CalculationBaseVar(6),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (card, _) => MyCharacterMechanics.SpiritcraftReadyForDisplay(card, 4)
                ? card.Owner.Creature.GetPower<SpiritBarrierPower>()?.Amount ?? 0
                : 0m)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "灵障风暴",
            "对所有敌人造成 {CalculatedDamage:diff()} 点伤害。灵术 4：额外造成等同于当前灵障层数的伤害（已计入卡面总伤）。",
            ("flavor", "她把整面符纸墙推倒，砸向所有还没来得及跑的家伙。")),
        _ => new CardLoc(
            "Barrier Storm",
            "Deal {CalculatedDamage:diff()} damage to ALL enemies. Spiritcraft 4: Deal additional damage equal to your Spirit Barrier (included in the card's total damage).",
            ("flavor", "She pushes the whole talisman wall over onto everything that did not run fast enough."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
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
                var barrier = cardPlay.Player.Creature.GetPower<SpiritBarrierPower>()?.Amount ?? 0;
                if (barrier <= 0)
                {
                    return;
                }

                // 附加伤害是伤害类数值，不吃【降灵】倍率，按当前灵障层数全额结算。
                await MyCharacterMechanics.DamageAllEnemies(
                    choiceContext,
                    cardPlay,
                    barrier,
                    this);
            });
    }

    protected override void OnUpgrade() => DynamicVars.CalculationBase.UpgradeValueBy(3);
}
