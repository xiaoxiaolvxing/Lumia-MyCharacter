using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #14 纸符结界：获得 5 (7) 点格挡。
/// 灵术 3：获得 5 (7) 层【灵障】与 1 (2) 点临时【敏捷】。
///
/// 临时敏捷按正常加成直接加上原版 <see cref="DexterityPower"/>，
/// 由 <see cref="TempDexteritySweepPower"/> 在回合结束扣除对应点数。
/// </summary>
public sealed class PaperTalismanWard() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.Self), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(5, ValueProp.Move),
        new DynamicVar("Barrier", 5),
        new DynamicVar("Dexterity", 1),
        // 灵术段灵障获得量吃降灵倍率，显示缩放值（降灵中 ×1.5）；
        // 临时敏捷不吃倍率，保持静态。
        new SpiritcraftScaledVar("ScaledBarrier", "Barrier",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card.Owner, 3))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "纸符结界",
            "获得 {Block:diff()} 点格挡。灵术 3：获得 {ScaledBarrier:diff()} 层灵障与 {Dexterity:diff()} 点临时敏捷。",
            ("flavor", "折得歪歪扭扭的符纸贴在袖口上，却意外地比钢板还结实。")),
        _ => new CardLoc(
            "Paper Talisman Ward",
            "Gain {Block:diff()} Block. Spiritcraft 3: Gain {ScaledBarrier:diff()} Spirit Barrier and {Dexterity:diff()} temporary Dexterity.",
            ("flavor", "A crooked paper charm clings to her sleeve, and somehow it is tougher than steel."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            async () =>
            {
                await MyCharacterMechanics.GainSpiritBarrier(
                    choiceContext,
                    cardPlay.Player,
                    MyCharacterMechanics.ScaleSpiritcraft(cardPlay.Player, DynamicVars["Barrier"].IntValue),
                    this);

                var dex = DynamicVars["Dexterity"].IntValue;
                await PowerCmd.Apply<DexterityPower>(
                    choiceContext,
                    cardPlay.Player.Creature,
                    dex,
                    cardPlay.Player.Creature,
                    this);
                await PowerCmd.Apply<TempDexteritySweepPower>(
                    choiceContext,
                    cardPlay.Player.Creature,
                    dex,
                    cardPlay.Player.Creature,
                    this);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Barrier"].UpgradeValueBy(2);
        DynamicVars["Dexterity"].UpgradeValueBy(1);
    }
}
