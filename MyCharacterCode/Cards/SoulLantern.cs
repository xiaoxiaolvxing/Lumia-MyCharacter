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
/// #15 引魂提灯：获得 2 (3) 点【灵能】，获得 4 (6) 点格挡；抽 1 张牌。
/// 升级后：抽牌改为「先看抽牌堆顶 2 张，选 1 张置入手牌」（未选中的留在抽牌堆顶）。
/// </summary>
public sealed class SoulLantern() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    /// <summary>升级后观看的抽牌堆顶张数。</summary>
    private const int PeekCount = 2;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Spirit", 2),
        new BlockVar(4, ValueProp.Move)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "引魂提灯",
            "获得 {Spirit:diff()} 点灵能，获得 {Block:diff()} 点格挡；{IfUpgraded:show:若抽牌堆非空，观看牌堆顶最多 2 张牌，并选择 1 张置入手牌（其余牌仍留在牌堆顶）。|抽 1 张牌。}",
            ("flavor", "灯芯里烧的是薄荷味的灵界蜡烛，小幽灵们闻着味儿就全凑过来了。")),
        _ => new CardLoc(
            "Soul Lantern",
            "Gain {Spirit:diff()} Spirit and {Block:diff()} Block. {IfUpgraded:show:If your draw pile isn't empty, look at up to 2 cards from its top and put 1 into your hand. The rest remain on top of your draw pile.|Draw 1 card.}",
            ("flavor", "The wick burns a mint-scented spirit candle. Every little ghost comes drifting over."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        if (!IsUpgraded)
        {
            await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player, false);
            return;
        }

        var drawPile = cardPlay.Player.PlayerCombatState?.DrawPile;
        if (drawPile is null || drawPile.Cards.Count == 0)
        {
            return;
        }

        var peeked = drawPile.Cards.Take(Math.Min(PeekCount, drawPile.Cards.Count)).ToList();
        // 强制二选一（不可取消）：升级后本段完全替代原抽 1 张，取消会让摸牌效果落空。
        var selected = await CardSelectCmd.FromChooseACardScreen(choiceContext, peeked, cardPlay.Player, false);
        if (selected is not null)
        {
            await CardPileCmd.Add(selected, PileType.Hand);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Spirit"].UpgradeValueBy(1);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}
