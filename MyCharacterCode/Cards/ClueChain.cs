using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #06 线索串联：抽 1 (2) 张牌。
/// 推演 2：再抽 1 张牌，并获得 1 点能量。
/// </summary>
public sealed class ClueChain() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "线索串联",
            "抽 {Cards:diff()} 张牌。推演 2：再抽 1 张牌，并获得 1 点能量。",
            ("flavor", "把零散的脚印、灰烬和半截蜡烛拼在一起，答案忽然自己跳了出来。")),
        _ => new CardLoc(
            "Clue Chain",
            "Draw {Cards:diff()} cards. Predict 2: Draw 1 more card and gain 1 Energy.",
            ("flavor", "Scattered footprints, ash, and half a candle line up — and the answer jumps out on its own."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, cardPlay.Player, false);

        // 推演 2：走 TryPredict，扣点与消费互生都由助手处理。
        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player, false);
                await PlayerCmd.GainEnergy(1, cardPlay.Player);
            });
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}
