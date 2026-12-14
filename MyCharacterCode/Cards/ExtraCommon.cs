using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Character;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #76 怀表校准：获得 1 (2) 点【线索】。
/// 推演 2：获得 1 点能量，并使你下一次打出的攻击牌额外造成 3 (5) 点伤害（【活力】）。
/// </summary>
public sealed class WatchCalibration() : MyCharacterCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Clue", 1),
        new DynamicVar("Vigor", 3)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "怀表校准",
            "获得 {Clue:diff()} 点线索。推演 2：获得 1 点能量，并使你下一次打出的攻击牌额外造成 {Vigor:diff()} 点伤害（活力）。",
            ("flavor", "每次对时她都要把耳朵贴在表盖上听三秒——对准了，这一刻就归她用。")),
        _ => new CardLoc(
            "Watch Calibration",
            "Gain {Clue:diff()} Clue. Predict 2: Gain 1 Energy and your next Attack deals {Vigor:diff()} additional damage (Vigor).",
            ("flavor", "She listens to the case for three seconds to set the time. Once it is right, that moment is hers."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 快照打出前的线索：推演判定只认快照，本牌自身产出的线索不喂给推演门槛。
        var clueBefore = MyCharacterMechanics.ClueAmount(cardPlay.Player);

        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                await PlayerCmd.GainEnergy(1, cardPlay.Player);
                await MyCharacterMechanics.GainVigor(
                    choiceContext,
                    cardPlay.Player,
                    DynamicVars["Vigor"].IntValue,
                    this);
            },
            availableClue: clueBefore);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Clue"].UpgradeValueBy(1);
        DynamicVars["Vigor"].UpgradeValueBy(2);
    }
}

/// <summary>
/// #77 灵界口供：施加 3 (5) 层【灵祟】。
/// 灵术 3：随机将 1 张带【灵术】的本职业牌加入手牌，其能量费用本回合变为 0（灵术消耗不变）。
/// 升级后：该牌在手牌中首次打出时额外重放 1 次（【Replay 1】）。
/// </summary>
public sealed class SpiritTestimony() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Haunting", 3)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "灵界口供",
            "施加 {Haunting:diff()} 层灵祟。灵术 3：随机将 1 张带灵术的本职业牌加入手牌，其能量费用本回合变为 0（灵术消耗不变）。{IfUpgraded:show:该牌在手牌中首次打出时额外重放 1 次。|}",
            ("flavor", "“别紧张，只是例行笔录——顺便把你在灵界的同伙也一起叫来问话。”")),
        _ => new CardLoc(
            "Spirit Testimony",
            "Apply {Haunting:diff()} Haunting. Spiritcraft 3: Add a random Spiritcraft character card to your hand. Its Energy cost becomes 0 this turn (Spiritcraft cost unchanged). {IfUpgraded:show:The first time it is played from your hand, it is played an extra time.|}",
            ("flavor", "Relax, this is just a routine statement. And a summons for your accomplices on the other side."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.ApplyHaunting(
            choiceContext,
            cardPlay.Target!,
            DynamicVars["Haunting"].IntValue,
            cardPlay.Player.Creature,
            this);

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            () => AddSpiritcraftCard(choiceContext, cardPlay));
    }

    /// <summary>
    /// 生成 1 张带【灵术】的本职业牌。与 <see cref="MyCharacterMechanics.AddRandomSpiritcraftCard"/>
    /// 同源，但这里需要拿到生成出来的实例，好在升级后给它打【重放 1】标记。
    /// </summary>
    private async Task AddSpiritcraftCard(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var candidates = ModelDb.CardPool<MyCharacterCardPool>()
            .AllCards
            .Where(SeanceCandidatePool.Contains)
            .Where(card => card is ISpiritSkillCard)
            .ToList();

        if (candidates.Count == 0)
        {
            return;
        }

        var generated = CardFactory
            .GetForCombat(cardPlay.Player, candidates, 1, cardPlay.Player.RunState.Rng.CombatCardGeneration)
            .FirstOrDefault();

        if (generated is null)
        {
            return;
        }

        generated.EnergyCost.SetThisTurnOrUntilPlayed(0);

        if (IsUpgraded)
        {
            ReplayTracker.Mark(generated);
        }

        await CardPileCmd.AddGeneratedCardToCombat(generated, PileType.Hand, cardPlay.Player);

        if (IsUpgraded)
        {
            await PowerCmd.Apply<SpiritReplayPower>(
                choiceContext,
                cardPlay.Player.Creature,
                1,
                cardPlay.Player.Creature,
                this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Haunting"].UpgradeValueBy(2);
}

/// <summary>
/// #78 侦探的直觉：获得 1 (2) 点【线索】。
/// 推演 1：观看抽牌堆顶 3 (4) 张牌，选择 1 张置入手牌，其余按原顺序留在抽牌堆顶。
/// 推演 1 不触发消费互生。
/// </summary>
public sealed class DetectivesInstinct() : MyCharacterCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Clue", 1),
        new DynamicVar("Peek", 3)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "侦探的直觉",
            "获得 {Clue:diff()} 点线索。推演 1：观看抽牌堆顶 {Peek:diff()} 张牌，选择 1 张置入手牌，其余按原顺序留在抽牌堆顶。（推演 1 不触发消费互生。）",
            ("flavor", "她管这叫“直觉”，其实只是把明天要用的牌提前塞进了口袋。")),
        _ => new CardLoc(
            "Detective's Instinct",
            "Gain {Clue:diff()} Clue. Predict 1: Look at the top {Peek:diff()} cards of your draw pile. Put 1 into your hand and the rest stay on top in their original order. (Predict 1 does not trigger mutual consumption.)",
            ("flavor", "She calls it instinct. Really she just pockets tomorrow's cards early."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 快照打出前的线索：推演判定只认快照，本牌自身产出的线索不喂给推演门槛。
        var clueBefore = MyCharacterMechanics.ClueAmount(cardPlay.Player);

        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            1,
            () => LookAtTopAndTakeOne(choiceContext, cardPlay),
            availableClue: clueBefore);
    }

    private async Task LookAtTopAndTakeOne(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var draw = cardPlay.Player.PlayerCombatState?.DrawPile;
        if (draw is null || draw.Cards.Count == 0)
        {
            return;
        }

        var peek = Math.Min(DynamicVars["Peek"].IntValue, draw.Cards.Count);
        var peeked = draw.Cards.Take(peek).ToList();
        var selected = await CardSelectCmd.FromChooseACardScreen(choiceContext, peeked, cardPlay.Player, true);
        if (selected is null)
        {
            return;
        }

        // 未被选中的牌保持原顺序留在抽牌堆顶。
        await CardPileCmd.Add(selected, PileType.Hand);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Clue"].UpgradeValueBy(1);
        DynamicVars["Peek"].UpgradeValueBy(1);
    }
}

/// <summary>
/// #79 灵符绷带：获得 4 (5) 层【灵障】。
/// 灵术 3：获得 5 (8) 点格挡，并抽 1 张牌。
/// </summary>
public sealed class TalismanBandage() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.Self), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Barrier", 4),
        new DynamicVar("SpiritBlock", 5)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "灵符绷带",
            "获得 {Barrier:diff()} 层灵障。灵术 3：获得 {SpiritBlock:diff()} 点格挡，并抽 1 张牌。",
            ("flavor", "撕下来一半贴伤口，另一半贴在门框上——物尽其用是侦探的美德。")),
        _ => new CardLoc(
            "Talisman Bandage",
            "Gain {Barrier:diff()} Spirit Barrier. Spiritcraft 3: Gain {SpiritBlock:diff()} Block and draw 1 card.",
            ("flavor", "Half on the wound, half on the door frame. Waste nothing."))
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
            3,
            async () =>
            {
                await CreatureCmd.GainBlock(
                    cardPlay.Player.Creature,
                    DynamicVars["SpiritBlock"].IntValue,
                    ValueProp.Move,
                    cardPlay);
                await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player, false);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Barrier"].UpgradeValueBy(1);
        DynamicVars["SpiritBlock"].UpgradeValueBy(3);
    }
}

/// <summary>
/// #80 夜巡小巷：获得 5 (7) 点格挡。
/// 推演 2：获得 1 (2) 点【灵能】并给予所有敌人 1 层【虚弱】。
/// 灵术 3：获得 1 (2) 点【线索】并抽 1 张牌。
/// 按通用规则先判定【灵术】，再判定【推演】。
/// </summary>
public sealed class NightPatrol() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.Self), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(5, (ValueProp)0),
        new DynamicVar("Spirit", 1),
        new DynamicVar("Clue", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "夜巡小巷",
            "获得 {Block:diff()} 点格挡。推演 2：获得 {Spirit:diff()} 点灵能并给予所有敌人 1 层虚弱。灵术 3：获得 {Clue:diff()} 点线索并抽 1 张牌。（先判定灵术，再判定推演。）",
            ("flavor", "深夜巡逻最大的收获，通常是一手灵界八卦和半袋还没凉的章鱼烧。")),
        _ => new CardLoc(
            "Night Patrol",
            "Gain {Block:diff()} Block. Predict 2: Gain {Spirit:diff()} Spirit and apply 1 Weak to ALL enemies. Spiritcraft 3: Gain {Clue:diff()} Clue and draw 1 card. (Spiritcraft resolves first.)",
            ("flavor", "The best part of night patrol is spirit gossip and half a bag of still-warm takoyaki."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        // 快照打出前的线索：推演判定只认快照，
        // 灵术段自身产出的线索不喂给推演门槛。
        var clueBefore = MyCharacterMechanics.ClueAmount(cardPlay.Player);

        // 先灵术（给线索并抽牌），再推演（给灵能并上虚弱）。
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
                await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player, false);
            });

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);

                var enemies = cardPlay.Card.CombatState!.Enemies.Where(e => e.IsAlive).ToList();
                foreach (var enemy in enemies)
                {
                    await PowerCmd.Apply<WeakPower>(
                        choiceContext,
                        enemy,
                        1,
                        cardPlay.Player.Creature,
                        this);
                }
            },
            availableClue: clueBefore);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Spirit"].UpgradeValueBy(1);
        DynamicVars["Clue"].UpgradeValueBy(1);
    }
}
