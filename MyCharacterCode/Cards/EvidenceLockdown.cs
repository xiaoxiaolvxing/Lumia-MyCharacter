using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #07 证据封锁：获得 6 (8) 点格挡。
/// 推演 2：给予目标 2 (3) 层【虚弱】，并使你下回合多抽 1 张牌。
/// </summary>
public sealed class EvidenceLockdown() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(6, ValueProp.Move),
        new DynamicVar("Weak", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "证据封锁",
            "获得 {Block:diff()} 点格挡。推演 2：给予目标 {Weak:diff()} 层虚弱，并使你下回合多抽 1 张牌。",
            ("flavor", "拉起警戒线可不只是为了好看，至少能绊住第一波扑过来的家伙。")),
        _ => new CardLoc(
            "Evidence Lockdown",
            "Gain {Block:diff()} Block. Predict 2: Apply {Weak:diff()} Weak to the target and draw 1 additional card next turn.",
            ("flavor", "The cordon is not just for show. It should trip up the first thing that lunges at you."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;

        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                await PowerCmd.Apply<WeakPower>(
                    choiceContext,
                    target,
                    DynamicVars["Weak"].IntValue,
                    cardPlay.Player.Creature,
                    this);

                await MyCharacterMechanics.DrawNextTurn(choiceContext, cardPlay.Player, 1);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Weak"].UpgradeValueBy(1);
    }
}
