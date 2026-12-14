using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #67 不灭灵域：获得 10 (12) 层【灵障】。灵术 4：额外获得 12 (14) 层【灵障】，
/// 且本场战斗每回合开始时自动获得固定 3 层【灵障】。消耗。
/// </summary>
public sealed class ImmortalSpiritDomain : MyCharacterCard, ISpiritSkillCard
{
    public ImmortalSpiritDomain() : base(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Barrier", 10),
        new DynamicVar("ExtraBarrier", 12),
        new DynamicVar("PerTurn", 3),
        // 卡面显示灵术段缩放值（降灵中 ×1.5）；每回合固定产出 PerTurn 不参与倍率，保持原值显示。
        new SpiritcraftScaledVar("ScaledExtraBarrier", "ExtraBarrier",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card, 4))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "不灭灵域",
            "获得 {Barrier:diff()} 层灵障。灵术 4：再获得 {ScaledExtraBarrier:diff()} 层灵障，并获得能力：本场战斗每回合开始时获得 {PerTurn} 层灵障。消耗。",
            ("flavor", "把灵界的月亮借来挂在头顶，只要月光不熄，护身符就永远不会破。")),
        _ => new CardLoc(
            "Immortal Spirit Domain",
            "Gain {Barrier:diff()} Spirit Barrier. Spiritcraft 4: Gain {ScaledExtraBarrier:diff()} more Spirit Barrier and gain a power that grants {PerTurn} Spirit Barrier at the start of each turn for the rest of combat. Exhaust.",
            ("flavor", "Hang the spirit moon overhead. As long as it burns, the ward never breaks."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.GainSpiritBarrier(
            choiceContext,
            cardPlay.Player,
            DynamicVars["Barrier"].IntValue,
            this);

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            4,
            async () =>
            {
                await MyCharacterMechanics.GainSpiritBarrier(
                    choiceContext,
                    cardPlay.Player,
                    MyCharacterMechanics.ScaleSpiritcraft(cardPlay.Player, DynamicVars["ExtraBarrier"].IntValue),
                    this);

                // 每回合的持续产出挂成能力牌，数值本身是「每回合固定层数」，不参与灵术倍率。
                await PowerCmd.Apply<ImmortalSpiritDomainPower>(
                    choiceContext,
                    cardPlay.Player.Creature,
                    DynamicVars["PerTurn"].IntValue,
                    cardPlay.Player.Creature,
                    this);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Barrier"].UpgradeValueBy(2);
        DynamicVars["ExtraBarrier"].UpgradeValueBy(2);
    }
}

/// <summary>
/// #68 万灵归宗：每回合开始时获得 2 点【灵能】与 3 层【灵障】；
/// 处于【降灵】时，本回合首次成功触发【灵术】后，对所有存活敌人施加 4 (6) 层【灵祟】。
/// </summary>
public sealed class AllSpiritsReturn() : MyCharacterCard(3, CardType.Power, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Spirit", 2),
        new DynamicVar("Barrier", 3),
        new DynamicVar("Haunting", 4)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "万灵归宗",
            "每回合开始时获得 {Spirit} 点灵能与 {Barrier} 层灵障；处于降灵时，本回合首次成功触发灵术后，对所有存活敌人施加 {Haunting:diff()} 层灵祟。",
            ("flavor", "到了后来，高塔里的幽灵们见到她不再逃跑，反而排着队来帮她递放大镜。")),
        _ => new CardLoc(
            "All Spirits Return",
            "At the start of each turn, gain {Spirit} Spirit and {Barrier} Spirit Barrier. While in Seance, the first successful Spiritcraft each turn applies {Haunting:diff()} Haunting to all living enemies.",
            ("flavor", "Eventually the tower's ghosts stopped running and started queuing up to hand her the magnifier."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<AllSpiritsReturnPower>(
            choiceContext,
            cardPlay.Player.Creature,
            1,
            cardPlay.Player.Creature,
            this);

        if (power is not null)
        {
            // 未升级 4 / 升级 6，由卡牌自身的变量决定并同步到能力牌。
            power.DynamicVars["Haunting"].BaseValue = DynamicVars["Haunting"].IntValue;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Haunting"].UpgradeValueBy(2);
        EnergyCost.UpgradeBy(-1);
    }
}

/// <summary>
/// #70 幽冥同行：进入【降灵】，并将全部候选【灵术】牌加入手牌（默认 3 张；持有【灵界名片】时为 4 张）。
/// 这些牌本回合费用为 0、免费触发【灵术】，并获得【消耗】与【虚无】；升级后这些牌仍获得【消耗】但不获得【虚无】，且额外获得 1 点【灵能】。消耗。
/// </summary>
public sealed class GhostlyCompany : MyCharacterCard, IStanceSwitcherCard
{
    public GhostlyCompany() : base(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "幽冥同行",
            "进入降灵，并将全部候选灵术牌加入手牌（默认 3 张；持有《灵界名片》时为 4 张）；它们本回合费用为 0，且免费触发灵术，并获得消耗与虚无。{IfUpgraded:show:这些牌获得消耗但不获得虚无；额外获得 1 点灵能。|}消耗。",
            ("flavor", "“小孩子才做选择，这三位灵界前辈我今天全请来啦！”")),
        _ => new CardLoc(
            "Ghostly Company",
            "Enter Seance and add all offered Spiritcraft cards to your hand (3 by default; 4 with Spirit Realm Card). They cost 0 Energy this turn, trigger Spiritcraft for free, and gain Exhaust and Ethereal. {IfUpgraded:show:They gain Exhaust but not Ethereal. Gain 1 Spirit.|}Exhaust.",
            ("flavor", "\"Only children pick one. Today I am inviting all three senior spirits.\""))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.EnterSeance(
            choiceContext,
            cardPlay.Player,
            this,
            takeAll: true,
            ethereal: !IsUpgraded);

        if (IsUpgraded)
        {
            MyCharacterMechanics.GainSpirit(cardPlay.Player, 1);
        }
    }
}
