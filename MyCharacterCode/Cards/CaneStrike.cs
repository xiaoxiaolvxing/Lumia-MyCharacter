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
/// #01 手杖敲击：造成 6 (9) 点伤害。
/// 升级后额外：若目标未拥有格挡（命中前判定），获得 1 点【线索】。
/// </summary>
public sealed class CaneStrike : MyCharacterCard
{
    public CaneStrike() : base(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
    {
    }

    // 打上 Strike 标签：原版机制（育王巢房"转化基础打击/防御"、潘多拉魔盒等）
    // 通过 Rarity.Basic + CardTag.Strike/Defend 识别基础牌。
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, DamageProps.card)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "手杖敲击",
            "造成 {Damage:diff()} 点伤害。{IfUpgraded:show:若目标未拥有格挡，获得 1 点线索。|}",
            ("flavor", "别小看侦探的文明杖——只要敲得够响，再凶的恶灵也得讲道理！")),
        _ => new CardLoc(
            "Cane Strike",
            "Deal {Damage:diff()} damage. {IfUpgraded:show:If the target has no Block, gain 1 Clue.|}",
            ("flavor", "Never underestimate a detective's cane. Hit hard enough and even an angry spirit will listen."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;

        // 「本回合格挡为 0」按命中前的状态判定：目标本来就没格挡才算。
        var noBlock = target.Block <= 0;

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        if (IsUpgraded && noBlock)
        {
            await MyCharacterMechanics.GainClue(
                choiceContext,
                cardPlay.Card.CombatState!,
                cardPlay.Player,
                1,
                this);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
