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
/// #03 现场速写：获得 5 (7) 点格挡，获得 2 点【线索】。
/// 升级后额外：抽 1 张牌。
/// </summary>
public sealed class SceneSketch() : MyCharacterCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(5, ValueProp.Move),
        new DynamicVar("Clue", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "现场速写",
            "获得 {Block:diff()} 点格挡，获得 {Clue:diff()} 点线索。{IfUpgraded:show:抽 1 张牌。|}",
            ("flavor", "记事本上的歪扭涂鸦，别人看着像鬼画符，露弥娅自己却一眼能读出凶手路线。")),
        _ => new CardLoc(
            "Scene Sketch",
            "Gain {Block:diff()} Block and {Clue:diff()} Clue. {IfUpgraded:show:Draw 1 card.|}",
            ("flavor", "Her crooked notes look like scribbles to everyone else. Lumia reads the culprit's route in them at a glance."))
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

        if (IsUpgraded)
        {
            await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player, false);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}
