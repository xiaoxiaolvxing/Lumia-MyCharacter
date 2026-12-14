using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #17 阴风护体：获得 2 (4) 层【灵障】。
/// 灵术 3：给予目标 2 (3) 层【虚弱】并抽 1 张牌。
///
/// 因为灵术段要指定敌人，目标类型由自身改为「任意敌人」。
/// </summary>
public sealed class ChillingWindWard() : MyCharacterCard(0, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Barrier", 2),
        new DynamicVar("Weak", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "阴风护体",
            "获得 {Barrier:diff()} 层灵障。灵术 3：给予目标 {Weak:diff()} 层虚弱并抽 1 张牌。",
            ("flavor", "背后的小念灵帮你挡了一刀，条件是今晚的布丁得分它一半。")),
        _ => new CardLoc(
            "Chilling Wind Ward",
            "Gain {Barrier:diff()} Spirit Barrier. Spiritcraft 3: Apply {Weak:diff()} Weak to the target and draw 1 card.",
            ("flavor", "A little ghost takes the hit for you, in exchange for half tonight's pudding."))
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
                await PowerCmd.Apply<WeakPower>(
                    choiceContext,
                    cardPlay.Target!,
                    DynamicVars["Weak"].IntValue,
                    cardPlay.Player.Creature,
                    this);

                await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player, false);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Barrier"].UpgradeValueBy(2);
        DynamicVars["Weak"].UpgradeValueBy(1);
    }
}
