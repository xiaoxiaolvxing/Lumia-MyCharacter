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
/// #48 灵障爆破：造成 5 (8) 点伤害，并额外造成等同于你当前灵障层数的伤害（不消耗灵障）。
/// 灵术 3：在计算伤害前先获得 5 (8) 层灵障。卡面伤害动态显示总和。
/// </summary>
public sealed class BarrierDetonation() : MyCharacterCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        // 卡面伤害动态计算：基础值 + 1 × 当前灵障层数（含灵术段将获得的灵障）。
        new CalculationBaseVar(5),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier(
            (card, _) =>
            {
                var player = card.Owner;
                var barrier = player.Creature.GetPower<SpiritBarrierPower>()?.Amount ?? 0;
                var spiritcraftReady = MyCharacterMechanics.SpiritAmount(player) >= 3
                    || LumiaCombatState.TryGet(player)?.FreeNextPredictOrSpiritcraft == true;
                var pending = spiritcraftReady
                    ? MyCharacterMechanics.ScaleSpiritcraft(player, card.DynamicVars["Barrier"].IntValue)
                    : 0;
                return barrier + pending;
            }),
        new DynamicVar("Barrier", 5),
        // 灵术段获得的灵障显示缩放值（降灵中 ×1.5）。
        new SpiritcraftScaledVar("ScaledBarrier", "Barrier",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card.Owner, 3))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "灵障爆破",
            "造成 {CalculatedDamage:diff()} 点伤害（基础伤害加上你当前灵障层数，灵障不消耗）。灵术 3：在计算伤害前先获得 {ScaledBarrier:diff()} 层灵障。",
            ("flavor", "谁说护盾只能用来挨打？推过去撞人明明更疼！")),
        _ => new CardLoc(
            "Barrier Detonation",
            "Deal {CalculatedDamage:diff()} damage (base damage plus your current Spirit Barrier; Barrier is not consumed). Spiritcraft 3: Gain {ScaledBarrier:diff()} Spirit Barrier before dealing damage.",
            ("flavor", "Who says a shield is only for taking hits? Shoving it into someone hurts more."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            () => MyCharacterMechanics.GainSpiritBarrier(
                choiceContext,
                cardPlay.Player,
                MyCharacterMechanics.ScaleSpiritcraft(cardPlay.Player, DynamicVars["Barrier"].IntValue),
                this));

        var target = cardPlay.Target!;
        // 灵术段先获得灵障，再按「基础 + 当前灵障」结算，与卡面 {CalculatedDamage} 公式一致。
        var barrier = cardPlay.Player.Creature.GetPower<SpiritBarrierPower>()?.Amount ?? 0;
        await DamageCmd.Attack(DynamicVars.CalculationBase.BaseValue + barrier)
            .FromCard(this, cardPlay)
            .Targeting(target)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(3);
        DynamicVars["Barrier"].UpgradeValueBy(3);
    }
}

/// <summary>
/// #49 通灵体质：每当你进入【降灵】时，额外获得 1 (2) 点灵能；
/// 你的【灵障】每次抵消伤害时，对攻击者施加 2 (3) 层灵祟。
/// </summary>
public sealed class MediumConstitution() : MyCharacterCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Spirit", 1),
        new DynamicVar("Haunting", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "通灵体质",
            "每当你进入降灵时，额外获得 {Spirit:diff()} 点灵能；你的灵障每次抵消伤害时，对攻击者施加 {Haunting:diff()} 层灵祟。",
            ("flavor", "从小就能看见别人看不见的朋友，虽然代价是经常对着空气说话被当成怪小孩。")),
        _ => new CardLoc(
            "Medium Constitution",
            "Whenever you enter Seance, gain {Spirit:diff()} Spirit. Whenever your Spirit Barrier prevents damage, apply {Haunting:diff()} Haunting to the attacker.",
            ("flavor", "She has always seen friends others cannot, at the cost of talking to empty air."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<MediumConstitutionPower>(
            choiceContext,
            cardPlay.Player.Creature,
            1,
            cardPlay.Player.Creature,
            this);
        if (power is not null)
        {
            power.DynamicVars["Spirit"].BaseValue = DynamicVars["Spirit"].IntValue;
            power.DynamicVars["Haunting"].BaseValue = DynamicVars["Haunting"].IntValue;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Spirit"].UpgradeValueBy(1);
        DynamicVars["Haunting"].UpgradeValueBy(2);
    }
}
