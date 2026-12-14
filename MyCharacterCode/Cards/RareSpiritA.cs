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
/// #67 不灭灵域：获得 10 (14) 层【灵障】。灵术 4：额外获得 12 (16) 层【灵障】，
/// 且本场战斗每回合开始时自动获得 3 (5) 层【灵障】。消耗。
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
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card.Owner, 4))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "不灭灵域",
            "获得 {Barrier:diff()} 层灵障。灵术 4：额外获得 {ScaledExtraBarrier:diff()} 层灵障，且本场战斗每回合开始时自动获得 {PerTurn:diff()} 层灵障。消耗。",
            ("flavor", "把灵界的月亮借来挂在头顶，只要月光不熄，护身符就永远不会破。")),
        _ => new CardLoc(
            "Immortal Spirit Domain",
            "Gain {Barrier:diff()} Spirit Barrier. Spiritcraft 4: Gain {ScaledExtraBarrier:diff()} more Spirit Barrier, and at the start of each turn this combat gain {PerTurn:diff()} Spirit Barrier. Exhaust.",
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
        DynamicVars["Barrier"].UpgradeValueBy(4);
        DynamicVars["ExtraBarrier"].UpgradeValueBy(4);
        DynamicVars["PerTurn"].UpgradeValueBy(2);
    }
}

/// <summary>
/// #68 万灵归宗：每回合开始时获得 2 点【灵能】与 3 层【灵障】；
/// 处于【降灵】期间，你每打出一张带【灵术】的牌，对所有敌人施加 4 (6) 层【灵祟】。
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
            "每回合开始时获得 {Spirit} 点灵能与 {Barrier} 层灵障；处于降灵期间，你每打出一张带灵术的牌，对所有敌人施加 {Haunting:diff()} 层灵祟。",
            ("flavor", "到了后来，高塔里的幽灵们见到她不再逃跑，反而排着队来帮她递放大镜。")),
        _ => new CardLoc(
            "All Spirits Return",
            "At the start of each turn, gain {Spirit} Spirit and {Barrier} Spirit Barrier. While in Seance, whenever you play a Spiritcraft card, apply {Haunting:diff()} Haunting to ALL enemies.",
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
/// #70 幽冥同行：进入【降灵】，且本次【降灵】的「三选一」改为
/// 将全部 3 张候选【灵术】牌加入手牌（均本回合 0 费、免灵能触发【灵术】、
/// 附带【消耗】与【虚无】）。升级后：这些衍生牌不附带【虚无】，且额外获得 1 点【灵能】。消耗。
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
            "进入降灵，且本次三选一改为将全部 3 张候选灵术牌加入手牌（均本回合 0 费、免灵能触发灵术、附带消耗与虚无）。{IfUpgraded:show:这些衍生牌不附带虚无，且额外获得 1 点灵能。|}消耗。",
            ("flavor", "“小孩子才做选择，这三位灵界前辈我今天全请来啦！”")),
        _ => new CardLoc(
            "Ghostly Company",
            "Enter Seance, but take all 3 Spiritcraft candidates instead of choosing one (they cost 0 this turn, trigger Spiritcraft for free, and gain Exhaust and Ethereal). {IfUpgraded:show:Those cards do not gain Ethereal, and gain 1 Spirit.|}Exhaust.",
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
