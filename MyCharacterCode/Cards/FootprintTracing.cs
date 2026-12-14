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
/// #10 足迹拓印：获得 6 (8) 点格挡，获得 1 (2) 点【线索】；
/// 下回合开始时获得 1 (2) 点【线索】（延迟部分由 <see cref="FootprintTracingPower"/> 承担）。
/// </summary>
public sealed class FootprintTracing() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(6, ValueProp.Move),
        new DynamicVar("Clue", 1),
        new DynamicVar("NextClue", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "足迹拓印",
            "获得 {Block:diff()} 点格挡，获得 {Clue:diff()} 点线索；下回合开始时获得 {NextClue:diff()} 点线索。",
            ("flavor", "半属于人界、半属于灵界的脚印，踩在石砖上还冒着凉气。")),
        _ => new CardLoc(
            "Footprint Tracing",
            "Gain {Block:diff()} Block and {Clue:diff()} Clue. At the start of your next turn, gain {NextClue:diff()} Clue.",
            ("flavor", "Half in the mortal world, half in the spirit world, the prints still give off cold air."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);

        await PowerCmd.Apply<FootprintTracingPower>(
            choiceContext,
            cardPlay.Player.Creature,
            DynamicVars["NextClue"].IntValue,
            cardPlay.Player.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Clue"].UpgradeValueBy(1);
        DynamicVars["NextClue"].UpgradeValueBy(1);
    }
}
