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
/// #16 驱灵符弹：造成 5 (8) 点伤害，获得 1 (2) 点【灵能】。
/// 灵术 3：再造成 6 (9) 点伤害。
/// </summary>
public sealed class SpiritTalismanBolt() : MyCharacterCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5, DamageProps.card),
        new DynamicVar("Spirit", 1),
        new DynamicVar("SpiritDamage", 6)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "驱灵符弹",
            "造成 {Damage:diff()} 点伤害，获得 {Spirit:diff()} 点灵能。灵术 3：再造成 {SpiritDamage:diff()} 点伤害。灵术门槛按本牌获得灵能前的灵能判定；本牌获得的灵能不能支付该门槛。",
            ("flavor", "「biu——！」她每次扔符纸的时候都非要自己配音。")),
        _ => new CardLoc(
            "Spirit Talisman Bolt",
            "Deal {Damage:diff()} damage. Gain {Spirit:diff()} Spirit. Spiritcraft 3: Deal {SpiritDamage:diff()} more damage. The Spiritcraft check uses your Spirit before this card gains Spirit; Spirit gained from this card cannot pay its cost.",
            ("flavor", "Biu! She insists on doing the sound effect herself."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        // 快照打出前的灵能：灵术判定只认快照，本牌自身产出的灵能不喂给灵术门槛。
        var spiritBefore = MyCharacterMechanics.SpiritAmount(cardPlay.Player);
        MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            () => DamageCmd.Attack(DynamicVars["SpiritDamage"].IntValue)
                .FromCard(this, cardPlay)
                .Targeting(target)
                .Execute(choiceContext),
            availableSpirit: spiritBefore);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Spirit"].UpgradeValueBy(1);
        DynamicVars["SpiritDamage"].UpgradeValueBy(3);
    }
}
