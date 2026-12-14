using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #45 式神护法：获得 8 (11) 点格挡与 5 (7) 层灵障。
/// 若处于【降灵】，本回合每当你受到敌人攻击时，对攻击者施加 4 (6) 层灵祟并反击 4 (6) 点伤害。
/// </summary>
public sealed class ShikigamiGuard() : MyCharacterCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(8, ValueProp.Move),
        new DynamicVar("Barrier", 5),
        new DynamicVar("Haunting", 4),
        new DynamicVar("Damage", 4)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "式神护法",
            "获得 {Block:diff()} 点格挡与 {Barrier:diff()} 层灵障。若处于降灵，本回合每当你受到敌人攻击时，对攻击者施加 {Haunting:diff()} 层灵祟并反击 {Damage:diff()} 点伤害。",
            ("flavor", "平时只有巴掌大的小念灵，一生气居然能鼓成两米高的大白团子。")),
        _ => new CardLoc(
            "Shikigami Guard",
            "Gain {Block:diff()} Block and {Barrier:diff()} Spirit Barrier. If in Seance, whenever you are attacked this turn, apply {Haunting:diff()} Haunting to the attacker and deal {Damage:diff()} damage back.",
            ("flavor", "A palm-sized ghost, until it gets angry and puffs into a two-meter white blob."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);
        await MyCharacterMechanics.GainSpiritBarrier(
            choiceContext,
            cardPlay.Player,
            DynamicVars["Barrier"].IntValue,
            this);

        if (!LumiaStance.InSeance(cardPlay.Player))
        {
            return;
        }

        var power = await PowerCmd.Apply<ShikigamiGuardPower>(
            choiceContext,
            cardPlay.Player.Creature,
            DynamicVars["Haunting"].IntValue,
            cardPlay.Player.Creature,
            this);
        if (power is not null)
        {
            power.DynamicVars["Damage"].BaseValue = DynamicVars["Damage"].IntValue;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["Barrier"].UpgradeValueBy(2);
        DynamicVars["Haunting"].UpgradeValueBy(2);
        DynamicVars["Damage"].UpgradeValueBy(2);
    }
}

/// <summary>
/// #46 灵脉喷涌：获得 2 (3) 点灵能。
/// 若处于【降灵】，额外获得 1 点能量并抽 1 张牌。消耗。
/// </summary>
public sealed class SpiritVeinSurge : MyCharacterCard
{
    public SpiritVeinSurge() : base(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [new DynamicVar("Spirit", 2), new DynamicVar("Energy", 1)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "灵脉喷涌",
            "获得 {Spirit:diff()} 点灵能。若处于降灵，额外获得 {Energy:diff()} 点能量并抽 1 张牌。消耗。",
            ("flavor", "高塔地板底下全是从前留下的灵脉，踩对砖块就能白捡一肚子灵气。")),
        _ => new CardLoc(
            "Spirit Vein Surge",
            "Gain {Spirit:diff()} Spirit. If in Seance, also gain {Energy:diff()} Energy and draw 1 card. Exhaust.",
            ("flavor", "Spirit veins run under the tower floor. Step on the right tile and the energy is free."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);

        if (!LumiaStance.InSeance(cardPlay.Player))
        {
            return;
        }

        await PlayerCmd.GainEnergy(DynamicVars["Energy"].IntValue, cardPlay.Player);
        await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player, false);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Spirit"].UpgradeValueBy(1);
        DynamicVars["Energy"].UpgradeValueBy(1);
    }
}

/// <summary>
/// #47 怨念共振：选择一名敌人，将其当前灵祟层数的 50% (75%)（向下取整）施加给所有其他敌人。
/// 灵术 3：所有敌人额外获得 6 (8) 层灵祟。
/// </summary>
public sealed class GrudgeResonance() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Percent", 50),
        new DynamicVar("Haunting", 6),
        // 卡面显示灵术段缩放值（降灵中 ×1.5）；基础段的扩散百分比不参与倍率，保持原值显示。
        new SpiritcraftScaledVar("ScaledHaunting", "Haunting",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card.Owner, 3))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "怨念共振",
            "将目标当前灵祟层数的 {Percent:diff()}%（向下取整）施加给所有其他敌人。灵术 3：所有敌人额外获得 {ScaledHaunting:diff()} 层灵祟。",
            ("flavor", "一只幽灵开始哭鼻子，整间屋子的幽灵就会跟着一起嚎啕大哭。")),
        _ => new CardLoc(
            "Grudge Resonance",
            "Apply {Percent:diff()}% of the target's Haunting (rounded down) to all other enemies. Spiritcraft 3: ALL enemies gain {ScaledHaunting:diff()} more Haunting.",
            ("flavor", "One ghost starts crying, and the whole room joins in."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        var combatState = cardPlay.Card.CombatState!;
        var sourceAmount = target.GetPower<HauntingPower>()?.Amount ?? 0;
        var percent = DynamicVars["Percent"].IntValue;
        var spread = (int)Math.Floor(sourceAmount * percent / 100m);

        if (spread > 0)
        {
            var others = combatState.Enemies.Where(e => e.IsAlive && !ReferenceEquals(e, target)).ToList();
            await MyCharacterMechanics.ApplyHauntingToAll(
                choiceContext,
                others,
                spread,
                cardPlay.Player.Creature,
                this);
        }

        var all = combatState.Enemies.ToList();
        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            () => MyCharacterMechanics.ApplyHauntingToAll(
                choiceContext,
                all,
                MyCharacterMechanics.ScaleSpiritcraft(cardPlay.Player, DynamicVars["Haunting"].IntValue),
                cardPlay.Player.Creature,
                this));
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Percent"].UpgradeValueBy(25);
        DynamicVars["Haunting"].UpgradeValueBy(2);
    }
}
