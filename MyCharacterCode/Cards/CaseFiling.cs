using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #12 卷宗归档：获得 5 (8) 点格挡，
/// 选择弃牌堆中的 1 张牌置入抽牌堆顶并获得 2 (3) 点【线索】。
/// </summary>
public sealed class CaseFiling() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(5, ValueProp.Move),
        new DynamicVar("Clue", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "卷宗归档",
            "获得 {Block:diff()} 点格挡，选择弃牌堆中的 1 张牌置入抽牌堆顶，并获得 {Clue:diff()} 点线索。",
            ("flavor", "只要把没破的案子塞进最底下的抽屉，桌面上就又是满分的整洁。")),
        _ => new CardLoc(
            "Case Filing",
            "Gain {Block:diff()} Block. Choose a card in your discard pile and put it on top of your draw pile. Gain {Clue:diff()} Clue.",
            ("flavor", "Bury the unsolved cases in the bottom drawer and the desk looks perfect again."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        var discard = cardPlay.Player.PlayerCombatState?.DiscardPile;
        if (discard is { Cards.Count: > 0 })
        {
            var picked = (await CardSelectCmd.FromCombatPile(
                choiceContext,
                discard,
                cardPlay.Player,
                new CardSelectorPrefs(SelectionScreenPrompt, 1))).FirstOrDefault();

            if (picked is not null)
            {
                await CardPileCmd.Add(picked, PileType.Draw, CardPilePosition.Top);
            }
        }

        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["Clue"].UpgradeValueBy(1);
    }
}
