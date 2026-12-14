using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Character;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #28 假说验证：获得 1 (2) 点【线索】。
/// 推演 2（按打出前的线索判定）：随机将 1 张本职业普通或罕见牌加入手牌，使其本回合费用变为 0 并附带【消耗】。
/// 升级后：改为从 3 张本职业普通或罕见牌中选 1 张。
/// </summary>
public sealed class HypothesisCheck() : MyCharacterCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Clue", 1)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "假说验证",
            "获得 {Clue:diff()} 点线索。推演 2（按打出前的线索判定）：{IfUpgraded:show:从 3 张本职业普通或罕见牌中选 1 张加入手牌|随机将 1 张本职业普通或罕见牌加入手牌}，使其本回合费用变为 0 并附带消耗。",
            ("flavor", "“就算逻辑不通，试试不就知道行不行了吗！”")),
        _ => new CardLoc(
            "Hypothesis Check",
            "Gain {Clue:diff()} Clue. Predict 2 (checked using your Clue before this card is played): {IfUpgraded:show:Choose 1 of 3 Common or Uncommon character cards to add to your hand|Add a random Common or Uncommon character card to your hand}. It costs 0 this turn and gains Exhaust.",
            ("flavor", "Even if the logic is shaky, we can just test it!"))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 快照打出前的线索：推演判定只认快照，本牌自身产出的线索不喂给推演门槛。
        var clueBefore = MyCharacterMechanics.ClueAmount(cardPlay.Player);

        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            () => AddHypothesisCard(choiceContext, cardPlay),
            availableClue: clueBefore);
    }

    private async Task AddHypothesisCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var player = cardPlay.Player;

        var candidates = ModelDb.CardPool<MyCharacterCardPool>().AllCards
            .Where(card => card.Id != Id)
            .Where(card => card.Rarity is CardRarity.Common or CardRarity.Uncommon)
            .ToList();

        if (candidates.Count == 0)
        {
            return;
        }

        var rng = player.RunState.Rng.CombatCardGeneration;
        CardModel? picked;
        if (IsUpgraded)
        {
            var offered = CardFactory.GetDistinctForCombat(player, candidates, 3, rng).ToList();
            if (offered.Count == 0)
            {
                return;
            }

            // 强制三选一（不可取消），取消会白白浪费推演消耗的线索。
            picked = await CardSelectCmd.FromChooseACardScreen(choiceContext, offered, player, false);
        }
        else
        {
            picked = CardFactory.GetForCombat(player, candidates, 1, rng).FirstOrDefault();
        }

        if (picked is null)
        {
            return;
        }

        picked.AddKeyword(CardKeyword.Exhaust);
        picked.EnergyCost.SetThisTurnOrUntilPlayed(0);
        await CardPileCmd.AddGeneratedCardToCombat(picked, PileType.Hand, player);
    }

    protected override void OnUpgrade() => DynamicVars["Clue"].UpgradeValueBy(1);
}
