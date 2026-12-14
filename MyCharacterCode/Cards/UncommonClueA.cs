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
/// #29 死角狙击：造成 9 (12) 点伤害（该牌攻击无视格挡）。
/// 推演 2：额外造成 5 (8) 点伤害；若你处于【明察】，返还 1 点能量。
/// </summary>
public sealed class DeadAngleSnipe() : MyCharacterCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8, DamageProps.card),
        new DynamicVar("Bonus", 5)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "死角狙击",
            "造成 {Damage:diff()} 点伤害（该牌攻击无视格挡）。推演 2：额外造成 {Bonus:diff()} 点伤害；若你处于明察，返还 1 点能量。",
            ("flavor", "盾牌举得再高，也挡不住从脚底影子里钻出来的弹珠。")),
        _ => new CardLoc(
            "Dead Angle Snipe",
            "Deal {Damage:diff()} damage. This attack ignores Block. Predict 2: Deal {Bonus:diff()} more damage. If you are in Insight, refund 1 Energy.",
            ("flavor", "Raise the shield as high as you like. The marble comes from the shadow under your feet."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        await CreatureCmd.Damage(
            choiceContext,
            target,
            DynamicVars.Damage.BaseValue,
            DamageProps.card | ValueProp.Unblockable,
            this,
            cardPlay);

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                if (target.IsAlive)
                {
                    await CreatureCmd.Damage(
                        choiceContext,
                        target,
                        DynamicVars["Bonus"].BaseValue,
                        DamageProps.card | ValueProp.Unblockable,
                        this,
                        cardPlay);
                }

                if (LumiaStance.InInsight(cardPlay.Player))
                {
                    await PlayerCmd.GainEnergy(1, cardPlay.Player);
                }
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Bonus"].UpgradeValueBy(3);
    }
}

/// <summary>
/// #30 不在场证明：获得 7 (10) 点格挡。
/// 推演 2：获得 1 (2) 层【人工制品】；若已有【人工制品】，
/// 改为获得 1 层【残影】（本回合格挡在下回合开始时不清空）。
/// </summary>
public sealed class Alibi() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(7, ValueProp.Move),
        new DynamicVar("Artifact", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "不在场证明",
            "获得 {Block:diff()} 点格挡。推演 2：获得 {Artifact:diff()} 层人工制品（若已有人工制品，改为获得 1 层残影：本回合格挡在下回合开始时不清空）。",
            ("flavor", "“案发当时本侦探明明在灵界喝下午茶，这口锅我可不背！”")),
        _ => new CardLoc(
            "Alibi",
            "Gain {Block:diff()} Block. Predict 2: Gain {Artifact:diff()} Artifact. If you already had Artifact, gain 1 Blur instead (your Block is not removed at the start of next turn).",
            ("flavor", "I was having tea in the spirit realm at the time. That blame is not mine."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                var hasArtifact =
                    cardPlay.Player.Creature.GetPowerAmount<ArtifactPower>() > 0;

                if (hasArtifact)
                {
                    await MyCharacterMechanics.GainBlur(choiceContext, cardPlay.Player, 1);
                }
                else
                {
                    await PowerCmd.Apply<ArtifactPower>(
                        choiceContext,
                        cardPlay.Player.Creature,
                        DynamicVars["Artifact"].IntValue,
                        cardPlay.Player.Creature,
                        this);
                }
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["Artifact"].UpgradeValueBy(1);
    }
}
