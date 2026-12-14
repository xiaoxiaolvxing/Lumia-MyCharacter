using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #81 灵障共鸣：获得 4 (6) 层【灵障】。
/// 灵术 4：你每拥有 5 层【灵障】，抽 1 张牌（最多抽 2 (3) 张），并获得 1 点能量。
/// 先结算基础灵障，再判定灵术，抽牌按结算后的灵障总层数计算。
/// </summary>
public sealed class BarrierResonance() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Barrier", 4),
        new DynamicVar("MaxDraw", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "灵障共鸣",
            "获得 {Barrier:diff()} 层灵障。灵术 4：根据本牌结算后的灵障层数，每有 5 层抽 1 张牌（最多 {MaxDraw:diff()} 张），然后获得 1 点能量。",
            ("flavor", "符纸们嗡嗡共振，像是在开一场只有露弥娅听得见的作战会议。")),
        _ => new CardLoc(
            "Barrier Resonance",
            "Gain {Barrier:diff()} Spirit Barrier. Spiritcraft 4: Based on your Spirit Barrier after this card resolves, draw 1 card for every 5 Spirit Barrier you have (up to {MaxDraw:diff()} cards), then gain 1 Energy.",
            ("flavor", "The talismans hum in unison, holding a war council only Lumia can hear."))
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
                var barrier = cardPlay.Player.Creature.GetPower<SpiritBarrierPower>()?.Amount ?? 0;
                var draws = Math.Min(DynamicVars["MaxDraw"].IntValue, barrier / 5);
                if (draws > 0)
                {
                    await CardPileCmd.Draw(choiceContext, draws, cardPlay.Player, false);
                }

                await PlayerCmd.GainEnergy(1, cardPlay.Player);
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Barrier"].UpgradeValueBy(2);
        DynamicVars["MaxDraw"].UpgradeValueBy(1);
    }
}

/// <summary>
/// #82 祟影随行：每当一名敌人死亡时，若其身上带有【灵祟】，
/// 对所有敌人施加 4 (6) 层【灵祟】（可连续触发）。
/// 升级后额外：同时获得 1 点【灵能】。
/// </summary>
public sealed class HauntingShadow() : MyCharacterCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Haunting", 4)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "祟影随行",
            "每当一名敌人死亡时，若其身上带有灵祟，对所有敌人施加 {Haunting:diff()} 层灵祟（可连续触发）。{IfUpgraded:show:同时获得 1 点灵能。|}",
            ("flavor", "被记录在案的怨灵倒下时，案卷会自动抄送一份给它的同伙。")),
        _ => new CardLoc(
            "Haunting Shadow",
            "Whenever an enemy dies with Haunting, apply {Haunting:diff()} Haunting to ALL enemies (can chain). {IfUpgraded:show:Also gain 1 Spirit.|}",
            ("flavor", "When a recorded grudge falls, the file is automatically copied to its accomplices."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<HauntingShadowPower>(
            choiceContext,
            cardPlay.Player.Creature,
            DynamicVars["Haunting"].IntValue,
            cardPlay.Player.Creature,
            this);

        if (power is not null)
        {
            power.DynamicVars["Spirit"].BaseValue = IsUpgraded ? 1 : 0;
        }
    }

    protected override void OnUpgrade() => DynamicVars["Haunting"].UpgradeValueBy(2);
}

/// <summary>
/// #83 证物拼接：推演 2：从弃牌堆中选择可用的攻击牌与技能牌各 1 张加入手牌，
/// 使其本回合能量费用各减少 1 点。
/// 升级后：改为使其本回合能量费用变为 0，并获得 1 点【线索】。
/// </summary>
public sealed class EvidenceAssembly() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "证物拼接",
            "推演 2：从弃牌堆中选择 1 张攻击牌与 1 张技能牌加入手牌（若有），使它们本回合的能量费用各减少 1 点。{IfUpgraded:show:改为使它们本回合的能量费用变为 0。获得 1 点线索。|}",
            ("flavor", "半枚指纹、半张车票、半句口供——拼起来刚好是完整的“就是你干的”。")),
        _ => new CardLoc(
            "Evidence Assembly",
            "Predict 2: Choose 1 Attack and 1 Skill from your discard pile and put them into your hand, if available. Their Energy costs are reduced by 1 this turn. {IfUpgraded:show:Their Energy costs become 0 this turn instead. Gain 1 Clue.|}",
            ("flavor", "Half a print, half a ticket, half a statement, and together they spell guilty."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var discard = cardPlay.Player.PlayerCombatState?.DiscardPile;
        if (discard is null || discard.Cards.Count == 0)
        {
            return;
        }

        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                // 先取攻击牌，再取技能牌；两次都是玩家自己挑。
                foreach (var type in new[] { CardType.Attack, CardType.Skill })
                {
                    if (!discard.Cards.Any(c => c.Type == type))
                    {
                        continue;
                    }

                    var picked = (await CardSelectCmd.FromCombatPile(
                        choiceContext,
                        discard,
                        cardPlay.Player,
                        new CardSelectorPrefs(SelectionScreenPrompt, 1),
                        c => c.Type == type)).FirstOrDefault();

                    if (picked is null)
                    {
                        continue;
                    }

                    await CardPileCmd.Add(picked, PileType.Hand);

                    if (IsUpgraded)
                    {
                        picked.EnergyCost.SetThisTurnOrUntilPlayed(0);
                    }
                    else
                    {
                        picked.EnergyCost.AddThisTurn(-1, reduceOnly: true);
                    }
                }

                if (IsUpgraded)
                {
                    await MyCharacterMechanics.GainClue(
                        choiceContext,
                        cardPlay.Card.CombatState!,
                        cardPlay.Player,
                        1,
                        this);
                }
            });
    }
}

/// <summary>
/// #84 双面取证：灵术 3：获得 2 (3) 点【线索】；推演 2：获得 1 (2) 点【灵能】。
/// 若本次两者均成功触发，额外抽 1 (2) 张牌。（结算顺序：先灵术，再推演。）
/// </summary>
public sealed class DualSideEvidence() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Gain", 2),
        new DynamicVar("SpiritGain", 1),
        new DynamicVar("Draw", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "双面取证",
            "灵术 3：获得 {Gain:diff()} 点线索。推演 2：获得 {SpiritGain:diff()} 点灵能。若两者均触发，额外抽 {Draw:diff()} 张牌。推演判定按打出前的线索计算。（先判定灵术，再判定推演。）",
            ("flavor", "正面拍照，背面通灵，一张底片洗出两份证据。")),
        _ => new CardLoc(
            "Dual-Side Evidence",
            "Spiritcraft 3: Gain {Gain:diff()} Clue. Predict 2: Gain {SpiritGain:diff()} Spirit. If both trigger, draw {Draw:diff()} cards. Predict checks your Clue before playing this card. (Spiritcraft resolves first.)",
            ("flavor", "Photograph the front, commune on the back. One negative, two pieces of evidence."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var gain = DynamicVars["Gain"].IntValue;
        var spiritGain = DynamicVars["SpiritGain"].IntValue;

        // 快照打出前的线索：推演判定只认快照，
        // 灵术段自身产出的线索不喂给推演门槛。
        var clueBefore = MyCharacterMechanics.ClueAmount(cardPlay.Player);

        var spiritcrafted = await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            async () =>
            {
                await MyCharacterMechanics.GainClue(
                    choiceContext,
                    cardPlay.Card.CombatState!,
                    cardPlay.Player,
                    gain,
                    this);
            });

        var predicted = await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            () =>
            {
                MyCharacterMechanics.GainSpirit(cardPlay.Player, spiritGain);
                return Task.CompletedTask;
            },
            availableClue: clueBefore);

        if (spiritcrafted && predicted)
        {
            await CardPileCmd.Draw(choiceContext, DynamicVars["Draw"].IntValue, cardPlay.Player, false);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Gain"].UpgradeValueBy(1);
        DynamicVars["SpiritGain"].UpgradeValueBy(1);
        DynamicVars["Draw"].UpgradeValueBy(1);
    }
}
