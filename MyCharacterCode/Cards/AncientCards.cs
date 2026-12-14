using System.Linq;
using BaseLib.Abstracts;
using BaseLib.Extensions;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

// ---------------------------------------------------------------------------
// 先古卡（CardRarity.Ancient）——只从先古之民的赐福获得，
// 不进普通卡牌奖励/商店/事件（原版规则：Ancient 稀有度不参与奖励抽取）。
//
// 获取途径（与原版同构，见 Patches/LumiaTranscendencePatch.cs）：
//   1.《古老牙齿》（ArchaicTooth）：把初始牌《降灵敕令》变化为《百灵听令》（本文件）。
//   2.《尘土之书》（DustyTome）：从职业卡池随机给一张升级版先古卡——即《翻案》。
//      （DustyTome 会排除"变化卡"，因此百灵听令不会与其重复发放。）
// ---------------------------------------------------------------------------

/// <summary>
/// 先古卡《百灵听令》：降灵敕令的先古版本（原版"痛击→破击"同构）。
/// 相比敕令：不再消耗灵能，且额外获得 6 (9) 点格挡和 4 (6) 层灵障。保留。
///
/// 对照原版 Bash 8伤+3易伤 → Break 20伤+5易伤：纯姿态入口 → 入口+可观即时收益。
/// 格挡/灵障走普通获得管线（非灵术），不吃降灵倍率（倍率只作用于灵术）。
/// </summary>
public sealed class AncientEdict : MyCharacterCard
{
    public AncientEdict() : base(1, CardType.Skill, CardRarity.Ancient, TargetType.Self)
    {
    }

    // 保留：攒满灵能之前可以先留在手里（继承敕令的"留牌等待"手感）。
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(6, ValueProp.Move),
        new DynamicVar("Barrier", 4)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "百灵听令",
            "进入降灵，获得 {Block:diff()} 点格挡和 {Barrier:diff()} 层灵障。保留。",
            ("flavor", "敕令一出，百灵听令——这一次，连活人也得排队。")),
        _ => new CardLoc(
            "Ancient Edict",
            "Enter Seance. Gain {Block:diff()} Block and {Barrier:diff()} Spirit Barrier. Retain.",
            ("flavor", "The edict is out and every spirit obeys — this time even the living queue up."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.EnterSeance(choiceContext, cardPlay.Player, this);

        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);
        await MyCharacterMechanics.GainSpiritBarrier(
            choiceContext,
            cardPlay.Player,
            DynamicVars["Barrier"].IntValue,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["Barrier"].UpgradeValueBy(2);
    }
}

/// <summary>
/// 先古卡《翻案》（原版"许愿"同构）：0 费技能，保留。
/// 从弃牌堆选择 1 张牌加入手牌，其本回合费用变为 0 —— 覆盖三类消耗：
/// ① 卡牌能量费用；② 卡牌灵能/线索资源费（BaseLib CustomResources 钩子联动清零）；
/// ③ 【推演】线索消耗与【灵术】灵能消耗（TryPredict/TrySpiritcraft 的 free 路径）。
/// 升级（尘土之书发放升级版）：①②改为本场战斗生效，③同样改为本场战斗。
///
/// 实现要点：
/// * 能量/资源费：SetThisTurnOrUntilPlayed(0) / SetThisCombat(0)，BaseLib 自动联动资源费。
/// * 推演/灵术段：未升级用 DeductionFreeCast / SpiritcraftFreeCast 标记当回合；
///   升级用 LumiaCombatState 的 PredictFreeCombatCards / SpiritcraftFreeCombatCards
///   （挂在 PlayerCombatState 上，随战斗自动清理）。
/// </summary>
public sealed class ReopenCase() : MyCharacterCard(0, CardType.Skill, CardRarity.Ancient, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "翻案",
            "从弃牌堆选择 1 张牌加入手牌。其能量、灵能与线索费用，以及推演和灵术的资源消耗，本回合变为 0。本效果提供的免费推演仍触发消费互生；本效果提供的免费灵术不触发消费互生。{IfUpgraded:show:改为本场战斗内生效。|}保留。",
            ("flavor", "这案子，结得可疑——重审！")),
        _ => new CardLoc(
            "Reopen the Case",
            "Choose 1 card from your discard pile and add it to your hand. Its Energy, Spirit, and Clue costs, including Predict and Spiritcraft costs, are 0 this turn. Predict made free by this effect still triggers mutual consumption; Spiritcraft made free by this effect does not. {IfUpgraded:show:This lasts for the rest of combat instead.|}Retain.",
            ("flavor", "This verdict reeks of a mistake — reopen the case!"))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var picked = (await CardSelectCmd.FromCombatPile(
            prefs: new CardSelectorPrefs(SelectionScreenPrompt, 1),
            context: choiceContext,
            pile: PileType.Discard.GetPile(Owner),
            player: Owner)).FirstOrDefault();

        if (picked is null)
        {
            return;
        }

        await CardPileCmd.Add(picked, PileType.Hand);

        var state = LumiaCombatState.Get(Owner);
        if (IsUpgraded)
        {
            picked.EnergyCost.SetThisCombat(0);
            state.SpiritcraftFreeCombatCards.Add(picked);
            state.PredictFreeCombatCards.Add(picked);
        }
        else
        {
            picked.EnergyCost.SetThisTurnOrUntilPlayed(0);
            SpiritcraftFreeCast.Mark(picked, Owner);
            DeductionFreeCast.Mark(picked, Owner);
        }
    }

    protected override void OnUpgrade()
    {
        // 升级效果体现在 OnPlay 的 SetThisCombat 分支（见卡牌描述）。
    }
}
