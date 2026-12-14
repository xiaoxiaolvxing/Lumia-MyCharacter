using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #39 招魂灯影：获得 1 (2) 点【灵能】。
/// 灵术 4：对所有敌人施加 9 (13) 层【灵祟】，并使你下回合开始时获得 1 点【灵能】。
/// </summary>
public sealed class LanternOfShadows() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Spirit", 1),
        new DynamicVar("Haunting", 9),
        // 卡面显示灵术段缩放值（降灵中 ×1.5）。
        new SpiritcraftScaledVar("ScaledHaunting", "Haunting",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card.Owner, 4))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "招魂灯影",
            "获得 {Spirit:diff()} 点灵能。灵术 4：对所有敌人施加 {ScaledHaunting:diff()} 层灵祟，并使你下回合开始时获得 1 点灵能。",
            ("flavor", "提灯晃过黑暗，连躲在角落里的怨灵也一并被拉进了灯影里。")),
        _ => new CardLoc(
            "Lantern of Shadows",
            "Gain {Spirit:diff()} Spirit. Spiritcraft 4: Apply {ScaledHaunting:diff()} Haunting to ALL enemies and gain 1 Spirit at the start of your next turn.",
            ("flavor", "Her lantern sweeps the dark, drawing even hidden spirits into its light."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 快照打出前的灵能：灵术判定只认快照，本牌自身产出的灵能不喂给灵术门槛。
        var spiritBefore = MyCharacterMechanics.SpiritAmount(cardPlay.Player);
        MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);

        var targets = cardPlay.Card.CombatState!.Enemies.ToList();

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            4,
            async () =>
            {
                await MyCharacterMechanics.ApplyHauntingToAll(
                    choiceContext,
                    targets,
                    MyCharacterMechanics.ScaleSpiritcraft(cardPlay.Player, DynamicVars["Haunting"].IntValue),
                    cardPlay.Player.Creature,
                    this);

                // 下回合开始时 +1 灵能，由本文件的 LanternOfSpiritPower 负责结算。
                await PowerCmd.Apply<LanternOfSpiritPower>(
                    choiceContext,
                    cardPlay.Player.Creature,
                    1,
                    cardPlay.Player.Creature,
                    this);
            },
            availableSpirit: spiritBefore);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Spirit"].UpgradeValueBy(1);
        DynamicVars["Haunting"].UpgradeValueBy(4);
    }
}

/// <summary>
/// #39《招魂灯影》的延迟奖励：下回合开始时获得 1 点【灵能】，随后自删。
/// </summary>
public sealed class LanternOfSpiritPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "招魂灯影",
            "下回合开始时获得 {Amount} 点灵能。",
            "下回合开始时获得 {Amount} 点灵能。"),
        _ => new PowerLoc(
            "Lantern of Shadows",
            "At the start of your next turn, gain {Amount} Spirit.",
            "At the start of your next turn, gain {Amount} Spirit.")
    };

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (!ReferenceEquals(player.Creature, Owner))
        {
            return;
        }

        var amount = Amount;
        await PowerCmd.Remove(this);
        MyCharacterMechanics.GainSpirit(player, amount);
    }
}
