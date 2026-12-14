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

/// <summary>#55 借物招魂：推演 2：获得 2 (3) 点灵能与 3 (5) 层灵障，并对所有敌人施加 4 (6) 层灵祟。</summary>
public sealed class BorrowedSummon() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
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
            "借物招魂",
            "推演 2：获得 {Spirit:diff()} 点灵能与 {Barrier:diff()} 层灵障，并对所有敌人施加 {Haunting:diff()} 层灵祟。", 
            ("flavor", "凶手留下的半截纽扣，恰好是最好的招魂媒介。")),
        _ => new CardLoc(
            "Borrowed Summon",
            "Predict 2: Gain {Spirit:diff()} Spirit and {Barrier:diff()} Spirit Barrier, then apply {Haunting:diff()} Haunting to ALL enemies.", 
            ("flavor", "Half a button left by the culprit makes a perfect summoning medium."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);
                await MyCharacterMechanics.GainSpiritBarrier(
                    choiceContext,
                    cardPlay.Player,
                    DynamicVars["Barrier"].IntValue,
                    this);
                var enemies = cardPlay.Player.Creature.CombatState?.Enemies.Where(e => e.IsAlive).ToList();
                if (enemies is not null)
                {
                    await MyCharacterMechanics.ApplyHauntingToAll(
                        choiceContext,
                        enemies,
                        DynamicVars["Haunting"].IntValue,
                        cardPlay.Player.Creature,
                        this);
                }
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Spirit"].UpgradeValueBy(1);
        DynamicVars["Barrier"].UpgradeValueBy(2);
        DynamicVars["Haunting"].UpgradeValueBy(2);
    }
}

/// <summary>#56 灵视取证：灵术 3：获得 3 (4) 点线索并抽 2 张牌；升级后手牌中的下一张牌本回合获得保留。</summary>
public sealed class SpiritSightEvidence() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Clue", 3)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "灵视取证",
            "灵术 3：获得 {Clue:diff()} 点线索并抽 2 张牌。{IfUpgraded:show:手牌中下一张牌本回合获得保留。|}", 
            ("flavor", "活人会撒谎，但留在茶杯上的灵界残影可不会骗人。")),
        _ => new CardLoc(
            "Spirit Sight Evidence",
            "Spiritcraft 3: Gain {Clue:diff()} Clue and draw 2 cards. {IfUpgraded:show:The next card in your hand gains Retain this turn.|}", 
            ("flavor", "The living lie. The spirit residue on a teacup does not."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            async () =>
            {
                await MyCharacterMechanics.GainClue(
                    choiceContext,
                    cardPlay.Card.CombatState!,
                    cardPlay.Player,
                    DynamicVars["Clue"].IntValue,
                    this);
                var hand = cardPlay.Player.PlayerCombatState?.Hand.Cards;
                var handBeforeDraw = hand?.ToHashSet() ?? [];
                await CardPileCmd.Draw(choiceContext, 2, cardPlay.Player, false);
                if (IsUpgraded && hand is not null)
                {
                    var nextCard = hand.FirstOrDefault(c => !handBeforeDraw.Contains(c));
                    if (nextCard is not null)
                    {
                        CardCmd.ApplySingleTurnRetain(nextCard);
                    }
                }
            });
    }

    protected override void OnUpgrade() => DynamicVars["Clue"].UpgradeValueBy(1);
}

/// <summary>
/// #57 夹缝潜行：获得 9 (12) 点格挡；若你当前不处于任何姿态，获得 2 (3) 点线索与 1 (2) 点灵能。
/// </summary>
public sealed class RiftStealth() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(9, ValueProp.Move),
        new DynamicVar("Clue", 2),
        new DynamicVar("Spirit", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "夹缝潜行",
            "获得 {Block:diff()} 点格挡；若你当前不处于任何姿态，获得 {Clue:diff()} 点线索与 {Spirit:diff()} 点灵能。", 
            ("flavor", "卡在人界和灵界的门槛中间屏住呼吸，两边的怪物都摸不着她。")),
        _ => new CardLoc(
            "Rift Stealth",
            "Gain {Block:diff()} Block. If you are in no stance, gain {Clue:diff()} Clue and {Spirit:diff()} Spirit.", 
            ("flavor", "Hold your breath in the gap between worlds and neither side can find you."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        if (LumiaStance.InAnyStance(cardPlay.Player))
        {
            return;
        }

        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);
        MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);
    }

    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>
/// #58 紧急预案：获得 7 (10) 点格挡；本回合你下一次触发【推演 X】或【灵术 X】时免除其资源消耗
/// （视为实际消耗了 X 点并正常触发消费互生；即使当前对应点数不足 X 也可触发）；升级后保留。
/// </summary>
public sealed class ContingencyPlan() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "紧急预案",
            "获得 {Block:diff()} 点格挡；本回合你下一次触发推演 X 或灵术 X 时免除其资源消耗（视为实际消耗 X 点并正常触发消费互生，即使当前对应资源不足 X 点也可触发）。{IfUpgraded:show:升级后附带保留。|}",
            ("flavor", "风衣内衬里藏着足足十二个暗袋，专门应对“计划赶不上变化”的时刻。")),
        _ => new CardLoc(
            "Contingency Plan",
            "Gain {Block:diff()} Block. The next Predict X or Spiritcraft X you trigger this turn costs no resource (X is treated as spent for mutual consumption); it can trigger even if you have less than X of the matching resource. {IfUpgraded:show:Retain.|}",
            ("flavor", "Twelve hidden pockets, all for the moment when the plan stops fitting reality."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        var state = LumiaCombatState.TryGet(cardPlay.Player);
        if (state is not null)
        {
            state.FreeNextPredictOrSpiritcraft = true;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        AddKeyword(CardKeyword.Retain);
    }
}

/// <summary>
/// #59 怪谈专栏：每当你进入【明察】或【降灵】时，
/// 对所有敌人造成 5 (8) 点伤害并施加 3 (5) 层灵祟。
/// </summary>
public sealed class GhostStoryColumn() : MyCharacterCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Damage", 5),
        new DynamicVar("Haunting", 3)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "怪谈专栏",
            "每当你进入明察或降灵时，对所有敌人造成 {Damage:diff()} 点伤害并施加 {Haunting:diff()} 层灵祟。",
            ("flavor", "她给小报投的《尖塔灵异见闻录》，编辑一直以为是她编的童话故事。")),
        _ => new CardLoc(
            "Ghost Story Column",
            "Whenever you enter Insight or Seance, deal {Damage:diff()} damage to ALL enemies and apply {Haunting:diff()} Haunting.",
            ("flavor", "The editor still thinks her column is made-up fairy tales."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<GhostStoryColumnPower>(
            choiceContext,
            cardPlay.Player.Creature,
            1,
            cardPlay.Player.Creature,
            this);
        if (power is not null)
        {
            power.DynamicVars["Damage"].BaseValue = DynamicVars["Damage"].IntValue;
            power.DynamicVars["Haunting"].BaseValue = DynamicVars["Haunting"].IntValue;
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars["Damage"].UpgradeValueBy(3);
        DynamicVars["Haunting"].UpgradeValueBy(2);
    }
}
