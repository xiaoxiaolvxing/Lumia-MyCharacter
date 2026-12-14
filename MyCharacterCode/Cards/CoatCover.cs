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
/// #02 风衣急掩：获得 5 (8) 点格挡。
/// 升级后额外：下回合开始时获得 2 点格挡。
/// </summary>
public sealed class CoatCover : MyCharacterCard
{
    public CoatCover() : base(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
    {
    }

    // 打上 Defend 标签：原版机制（育王巢房"转化基础打击/防御"、潘多拉魔盒等）
    // 通过 Rarity.Basic + CardTag.Strike/Defend 识别基础牌。
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "风衣急掩",
            "获得 {Block:diff()} 点格挡。{IfUpgraded:show:下回合开始时获得 2 点格挡。|}",
            ("flavor", "把斗篷领口拉高挡住脸，不仅能防风防揍，看起来还特别有神探范儿。")),
        _ => new CardLoc(
            "Coat Cover",
            "Gain {Block:diff()} Block. {IfUpgraded:show:At the start of your next turn, gain 2 Block.|}",
            ("flavor", "Collar up. It keeps out the wind, the punches, and looks extremely detective-like."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        if (IsUpgraded)
        {
            await MyCharacterMechanics.GainBlockNextTurn(choiceContext, cardPlay.Player, 2);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}
