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
/// #04 冒失追踪：造成 8 (11) 点伤害，随机弃 1 张手牌，获得 2 (3) 点【灵能】。
/// 随机弃牌走 <see cref="MyCharacterMechanics.DiscardRandomCard"/>，
/// 以便正确触发《备用墨水瓶》《神探的奇思妙想》《薄荷提神糖》。
/// </summary>
public sealed class CarelessPursuit() : MyCharacterCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8, DamageProps.card),
        new DynamicVar("Spirit", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "冒失追踪",
            "造成 {Damage:diff()} 点伤害，随机弃 1 张手牌，获得 {Spirit:diff()} 点灵能。",
            ("flavor", "“抓住你了——哎呀我的怀表和手电筒怎么飞出去了？！”")),
        _ => new CardLoc(
            "Careless Pursuit",
            "Deal {Damage:diff()} damage. Discard a random card from your hand. Gain {Spirit:diff()} Spirit.",
            ("flavor", "Got you! Wait. Why did my watch and flashlight just fly out of my pockets?!"))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target!).Execute(choiceContext);

        await MyCharacterMechanics.DiscardRandomCard(choiceContext, cardPlay.Player);

        MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Spirit"].UpgradeValueBy(1);
    }
}
