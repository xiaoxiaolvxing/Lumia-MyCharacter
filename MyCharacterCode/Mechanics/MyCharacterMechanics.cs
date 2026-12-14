using BaseLib.Extensions;
using MyCharacter.MyCharacterCode.Character;
using MyCharacter.MyCharacterCode.Powers;
using MyCharacter.MyCharacterCode.Relics;
using MyCharacter.MyCharacterCode.Resources;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Mechanics;

/// <summary>
/// 露弥娅的核心机制实现。数值与规则对应设计规范第 2 节。
///
/// 关键约定：
/// * 「推演 X」/「灵术 X」不足 X 时不扣点、不执行后续（<c>optional: true</c>）。
/// * 「消费互生」在 X >= 2 时返还 1 点对应资源；免费推演仍视为消耗并触发互生，牌级免费灵术（如降灵衍生牌）不触发。
/// * 【明察】自动触发门槛默认 8（2026-12-13 削弱：6 -> 8），消耗 4，超出部分保留。
/// </summary>
public static class MyCharacterMechanics
{
    /// <summary>【明察】自动进入的默认线索门槛。</summary>
    public const int DefaultInsightThreshold = 8;

    /// <summary>【明察】自动进入时消耗的线索。</summary>
    public const int InsightCost = 4;

    /// <summary>【降灵】入场获得的灵障层数。</summary>
    /// <summary>
    /// 进入【降灵】时的入场灵障层数。
    /// 2026-12-13 削弱曾归零；2026-12-14 加强：恢复并固定为 4。
    /// 遗物《灵界名片》的「入场灵障额外 +2」维持取消状态（不再覆写修改钩子）。
    /// </summary>
    public const int SeanceEntryBarrier = 4;

    /// <summary>【降灵】三选一的候选数量（《灵界名片》遗物会改成 4，遗物阶段再接）。</summary>
    public const int SeanceCandidateCount = 3;

    // ------------------------------------------------------------------
    // 资源
    // ------------------------------------------------------------------

    public static ClueResource? Clue(Player player) =>
        player.PlayerCombatState?.GetResource<ClueResource>();

    public static SpiritResource? Spirit(Player player) =>
        player.PlayerCombatState?.GetResource<SpiritResource>();

    public static int ClueAmount(Player player) => Clue(player)?.Amount ?? 0;

    public static int SpiritAmount(Player player) => Spirit(player)?.Amount ?? 0;

    public static void GainSpirit(Player player, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        player.PlayerCombatState?.GetResource<SpiritResource>().ModifyAmount(amount);
    }

    /// <summary>
    /// 获得线索，并检查是否触发自动进入【明察】。
    /// 规范 2.2 防死循环边界：只有玩家回合内、且当前不在【明察】才触发。
    /// </summary>
    public static async Task GainClue(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        Player player,
        int amount,
        AbstractModel? source)
    {
        if (player.PlayerCombatState is null || amount <= 0)
        {
            return;
        }

        player.PlayerCombatState.GetResource<ClueResource>().ModifyAmount(amount);

        await TryAutoEnterInsight(choiceContext, combatState, player, source as CardModel);
    }

    /// <summary>供 hook 内部调用：用 HookPlayerChoiceContext 包一层再获得线索。</summary>
    public static async Task GainClueFromHook(
        ICombatState combatState,
        Player player,
        AbstractModel source,
        int amount = 1)
    {
        if (player.PlayerCombatState is null)
        {
            return;
        }

        var hookContext = new HookPlayerChoiceContext(
            source,
            player.NetId,
            combatState,
            GameActionType.Combat);
        await GainClue(hookContext, combatState, player, amount, source);
    }

    // ------------------------------------------------------------------
    // 消费互生
    // ------------------------------------------------------------------

    /// <summary>
    /// 消费互生的**唯一派发点**。
    ///
    /// 规范 2.2 规定消费互生是**全局规则**，不是某件遗物/某张牌的效果。
    /// 因此这里只做两件事：先给基础返还（由调用方负责），再派发一次「额外」回调。
    ///
    /// ⚠️ 任何实际扣点且 >= 2 的路径都必须且只能调用一次本方法。
    /// 绝不能再让遗物/能力去监听 <c>IAfterSpendResource&lt;T&gt;</c>：
    /// 那个接口在**每一次** <c>CustomResource.Spend</c> 后都会派发，
    /// 而 <c>Spend</c> 的调用方既包括本类的 SpendClue/SpendSpirit，也包括
    /// 卡牌费用结算（<c>CustomResources&lt;T&gt;.Spend</c>）和三张直连卡。
    /// 两边各返还一次就是《双面怀表》踩过的「双倍返还」坑（见 HANDOFF §0-Z 第 5 条）。
    /// </summary>
    public static async Task DispatchMutualConsumption(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        Player player,
        bool isClue,
        AbstractModel? source)
    {
        foreach (var relic in LumiaRelic.Of(player))
        {
            await relic.OnMutualConsumption(choiceContext, player);
        }

        await DualWorldEchoPower.OnMutualConsumption(
            choiceContext,
            combatState,
            player,
            isClue,
            source);
    }

    /// <summary>
    /// 卡牌费用（<c>CustomResources&lt;T&gt;.SetCanonicalCost</c>）已经扣完点后，补做消费互生。
    ///
    /// 为什么需要单独一个入口：卡牌费用由 BaseLib 在 <c>OnPlay</c> **之前**直接结算
    /// （<c>CustomResources&lt;T&gt;.Spend</c> → <c>Spend&lt;T&gt;</c>），完全绕过
    /// <see cref="SpendClue"/> / <see cref="SpendSpirit"/>，因此不会自动触发消费互生。
    /// 而规范 2.2 明确「含《降灵敕令》等主动耗灵进态牌」也要触发，所以由卡牌自己补一次。
    ///
    /// ⚠️ 只给「用卡牌费用扣资源」的牌调用；用 SpendSpirit/SpendClue 扣点的牌
    /// 已经触发过一次，再调用就是双倍返还。
    /// </summary>
    public static async Task ApplyCardCostMutualConsumption(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        Player player,
        int amount,
        bool isClue,
        AbstractModel? source)
    {
        if (amount <= 0)
        {
            return;
        }

        LumiaCombatState.TryGet(player)?.RegisterResourceSpent(amount);
        if (amount < 2)
        {
            return;
        }

        if (isClue)
        {
            GainSpirit(player, 1);
        }
        else
        {
            await GainClue(choiceContext, combatState, player, 1, source);
        }

        await DispatchMutualConsumption(choiceContext, combatState, player, isClue, source);
    }

    /// <summary>
    /// 实际消耗线索。X >= 2 时返还 1 点灵能（消费互生）。
    /// </summary>
    /// <param name="free">免消耗：不扣点，但仍「视为实际消耗」触发互生（《紧急预案》）。</param>
    /// <returns>是否扣点成功。</returns>
    public static async Task<bool> SpendClue(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        Player player,
        int amount,
        AbstractModel? source,
        bool free = false)
    {
        if (amount <= 0)
        {
            return true;
        }

        var clue = Clue(player);
        if (clue is null)
        {
            return false;
        }

        if (!free)
        {
            if (!await clue.Spend<ClueResource>(combatState, source, amount, optional: true))
            {
                return false;
            }
        }

        LumiaCombatState.TryGet(player)?.RegisterResourceSpent(amount);

        if (amount >= 2)
        {
            GainSpirit(player, 1);

            await DispatchMutualConsumption(choiceContext, combatState, player, isClue: true, source);
        }

        return true;
    }

    /// <summary>
    /// 实际消耗灵能。X >= 2 时返还 1 点线索（消费互生）。
    /// 返还的线索会再次触发明察检查，符合规范 2.2。
    /// </summary>
    public static async Task<bool> SpendSpirit(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        Player player,
        int amount,
        AbstractModel? source,
        bool free = false)
    {
        if (amount <= 0)
        {
            return true;
        }

        var spirit = Spirit(player);
        if (spirit is null)
        {
            return false;
        }

        if (!free)
        {
            if (!await spirit.Spend<SpiritResource>(combatState, source, amount, optional: true))
            {
                return false;
            }
        }

        LumiaCombatState.TryGet(player)?.RegisterResourceSpent(amount);

        if (amount >= 2)
        {
            await GainClue(choiceContext, combatState, player, 1, source);

            await DispatchMutualConsumption(choiceContext, combatState, player, isClue: false, source);
        }

        return true;
    }

    // ------------------------------------------------------------------
    // 推演 / 灵术
    // ------------------------------------------------------------------

    /// <summary>
    /// 尝试触发【推演 X】。返回 false 表示线索不足，调用方跳过推演后续效果。
    /// 《紧急预案》免除本次消耗；《全知推理》让效果结算两次。
    /// </summary>
    public static async Task<bool> TryPredict(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay,
        int cost,
        Func<Task> effect,
        AbstractModel? source = null,
        int? availableClue = null)
    {
        var player = cardPlay.Player;
        var combatState = cardPlay.Card.CombatState;
        if (combatState is null)
        {
            return false;
        }

        var state = LumiaCombatState.TryGet(player);
        // 《紧急预案》：本回合下一次推演免消耗；《翻案》：被取回的牌推演免消耗
        //（未升级=当回合，见 DeductionFreeCast；升级=本场战斗，见 PredictFreeCombatCards）。
        var stateFree = state?.FreeNextPredictOrSpiritcraft ?? false;
        var cardFree = DeductionFreeCast.IsActive(cardPlay.Card, player)
            || state?.PredictFreeCombatCards.Contains(cardPlay.Card) == true;
        var free = stateFree || cardFree;

        // availableClue：调用方可传入「打出本牌之前」的线索快照，
        // 避免本牌自身产出的线索直接喂给推演门槛（见《怀表校准》等）。
        if (!free && (availableClue ?? ClueAmount(player)) < cost)
        {
            return false;
        }

        if (!await SpendClue(choiceContext, combatState, player, cost, source ?? cardPlay.Card, free))
        {
            return false;
        }

        if (stateFree && state is not null)
        {
            state.FreeNextPredictOrSpiritcraft = false;
        }

        var repetitions = 1;
        if (state is not null && state.DoubleNextPredict > 0)
        {
            state.DoubleNextPredict--;
            repetitions = 2;
        }

        for (var i = 0; i < repetitions; i++)
        {
            await effect();
        }

        await PerfectRecreationPower.OnPredictTriggered(choiceContext, player);
        await SpiritDetectiveAgencyPower.OnTriggered(choiceContext, player);
        return true;
    }

    /// <summary>
    /// 显示用判定：灵术段数值是否将按缩放值生效（灵能足够，或此牌/本回合灵术免费）。
    /// </summary>
    public static bool SpiritcraftReadyForDisplay(Player player, int cost)
        => SpiritAmount(player) >= cost
            || LumiaCombatState.TryGet(player)?.FreeNextPredictOrSpiritcraft == true;

    /// <summary>
    /// 卡牌重载可识别《翻案》赋予单牌的战斗内免费灵术标记。
    /// </summary>
    public static bool SpiritcraftReadyForDisplay(CardModel card, int cost)
    {
        var player = card.Owner;
        var state = LumiaCombatState.TryGet(player);
        return SpiritAmount(player) >= cost
            || SpiritcraftFreeCast.IsActive(card, player)
            || state?.SpiritcraftFreeCombatCards.Contains(card) == true
            || state?.FreeNextPredictOrSpiritcraft == true;
    }

    /// <summary>
    /// 尝试触发【灵术 X】。
    ///
    /// 数值是否翻倍由调用方用 <see cref="ScaleSpiritcraft"/> 自行处理 ——
    /// 因为规范 3.2 明确「消耗的灵能点数本身不翻倍」，翻倍的只是效果数值。
    /// </summary>
    public static async Task<bool> TrySpiritcraft(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay,
        int cost,
        Func<Task> effect,
        AbstractModel? source = null,
        int? availableSpirit = null,
        Action<decimal>? onSuccess = null)
    {
        var player = cardPlay.Player;
        var combatState = cardPlay.Card.CombatState;
        if (combatState is null)
        {
            return false;
        }

        var state = LumiaCombatState.TryGet(player);
        // availableSpirit：调用方可传入「打出本牌之前」的灵能快照。
        // 用于《招魂灯影》《式神符弹》等「本牌先产出灵能、再灵术」的牌——
        // 消耗判定以快照为准，避免本牌自身产出的灵能直接喂给灵术门槛。
        var spiritAtCheck = availableSpirit ?? SpiritAmount(player);
        // Snapshot stance and scaling before spending: mutual-consumption callbacks may change stance.
        var wasInSeance = LumiaStance.InSeance(player);
        var multiplier = SpiritcraftMultiplier(player);
        var previousMultiplier = state?.SpiritcraftMultiplierOverride;
        var freeCast = SpiritcraftFreeCast.IsActive(cardPlay.Card, player)
            || state?.SpiritcraftFreeCombatCards.Contains(cardPlay.Card) == true;
        var free = !freeCast && (state?.FreeNextPredictOrSpiritcraft ?? false);

        if (!freeCast && !free && spiritAtCheck < cost)
        {
            return false;
        }

        if (state is not null)
        {
            state.SpiritcraftMultiplierOverride = multiplier;
        }

        try
        {
            if (!freeCast && !await SpendSpirit(choiceContext, combatState, player, cost, source ?? cardPlay.Card, free))
            {
                return false;
            }

            if (free && state is not null)
            {
                state.FreeNextPredictOrSpiritcraft = false;
            }

            // SpiritLinkedSlashes (UncommonSpiritA) and DualWorldSweep (RareFinalA) calculate scaled
            // values after TrySpiritcraft returns; those callers need this pre-spend snapshot via onSuccess.
            onSuccess?.Invoke(multiplier);
            await effect();
        }
        finally
        {
            if (state is not null)
            {
                state.SpiritcraftMultiplierOverride = previousMultiplier;
            }
        }

        // 扣灵能时的消费互生可能让线索达到门槛而自动进入【明察】。
        // 本次灵术已按判定时的倍率结算完毕，这里再执行互斥换态。
        await AllSpiritsReturnPower.OnSpiritcraftSucceeded(
            choiceContext,
            player,
            cardPlay.Card,
            wasInSeance);

        if (!StancesCanCoexist(player) && LumiaStance.InInsight(player))
        {
            var seance = player.Creature.GetPower<SeancePower>();
            if (seance is not null)
            {
                await PowerCmd.Remove(seance);
            }
        }

        await SpiritDetectiveAgencyPower.OnTriggered(choiceContext, player);
        return true;
    }

    /// <summary>
    /// 【降灵】下【灵术】获得【灵障】/【灵祟】层数的倍率。
    ///
    /// 规范原文是 2 倍，实机手感偏强，现调整为 **1.5 倍**。
    /// 用 decimal 而不是 int：1.5 倍作用在奇数基础值上会产生小数
    /// （例如 5 × 1.5 = 7.5），必须保留小数再在取值处统一取整，
    /// 否则先取整会丢失相当一部分收益。
    ///
    /// **只作用于灵障/灵祟的获得量**（ScaleSpiritcraft 的调用点）：
    /// 伤害、格挡、力量、敏捷、虚弱、脆弱化、百分比等其余灵术数值一律不缩放。
    /// 消耗的【灵能】点数本身也不受倍率影响。
    /// </summary>
    public const decimal SeanceMultiplier = 1.5m;

    /// <summary>
    /// 《百鬼开路》：本回合把【降灵】的灵障/灵祟获得倍率再提升一档。
    /// 原设计是「3 倍而非 2 倍」，等比降到 1.5 体系后即「2 倍而非 1.5 倍」。
    /// </summary>
    public const decimal SeanceTripleMultiplier = 2m;

    /// <summary>
    /// 当前灵术的灵障/灵祟获得倍率：不在【降灵】时 1；【降灵】中 1.5；
    /// 《百鬼开路》当回合 2（直接替代 1.5，不叠加）。
    /// 仅供 <see cref="ScaleSpiritcraft"/> 使用——其余灵术数值不缩放。
    /// </summary>
    public static decimal SpiritcraftMultiplier(Player player)
    {
        var state = LumiaCombatState.TryGet(player);
        if (state?.SpiritcraftMultiplierOverride is { } snapshot)
        {
            return snapshot;
        }

        if (!LumiaStance.InSeance(player))
        {
            return 1m;
        }

        if (state?.SpiritcraftMultiplierOverride is { } overrideMultiplier)
        {
            return overrideMultiplier;
        }

        return state?.SeanceTripleThisTurn == true
            ? SeanceTripleMultiplier
            : SeanceMultiplier;
    }

    /// <summary>
    /// 把灵术的灵障/灵祟获得量按当前倍率放大，并向下取整为整数。
    /// 例：5 × 1.5 = 7.5 → 7；6 × 1.5 = 9 → 9。
    /// **只允许用于灵障/灵祟获得量**——伤害等其余灵术数值不缩放。
    /// </summary>
    public static int ScaleSpiritcraft(Player player, int baseAmount, decimal? multiplier = null)
    {
        if (baseAmount <= 0)
        {
            return baseAmount;
        }

        return (int)decimal.Floor(baseAmount * (multiplier ?? SpiritcraftMultiplier(player)));
    }

    // ------------------------------------------------------------------
    // 姿态
    // ------------------------------------------------------------------

    /// <summary>
    /// 当前的【明察】门槛。
    ///
    /// 遗物修正是**增量叠加**的：每个遗物返回「相对默认门槛的增减量」，
    /// 由本方法累加。例：基础 8，同时拥有《真理天平》(−1) 与《神探徽章》(+2) → 9。
    ///
    /// 为什么不使用「返回绝对值」的语义：那样两个遗物会互相覆盖，结果取决于
    /// <c>player.Relics</c> 的遍历顺序，且以后新增遗物必然再次冲突。
    /// </summary>
    public static int InsightThreshold(Player player)
    {
        var threshold = DefaultInsightThreshold;
        foreach (var relic in LumiaRelic.Of(player))
        {
            threshold += relic.ModifyInsightThreshold(player);
        }

        // 门槛不可低于 1：为 0 或负数会让每次获得线索都立即触发【明察】。
        return Math.Max(1, threshold);
    }

    /// <summary>
    /// 检查并执行自动进入【明察】。
    /// 规范 3.1：玩家回合内、不在【明察】、线索 >= 门槛时触发。
    /// </summary>
    public static async Task<bool> TryAutoEnterInsight(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        Player player,
        CardModel? source)
    {
        if (player.PlayerCombatState is null)
        {
            return false;
        }

        if (player.PlayerCombatState.Phase is PlayerTurnPhase.None)
        {
            return false;
        }

        if (LumiaStance.InInsight(player))
        {
            return false;
        }

        if (ClueAmount(player) < InsightThreshold(player))
        {
            return false;
        }

        await EnterInsight(choiceContext, combatState, player, source);
        return true;
    }

    /// <summary>
    /// 进入【明察】。顺序按规范 3.1：
    /// 扣 4 线索 -> 退出【降灵】(若互斥) -> 进入【明察】 -> 消费互生 -> 1 能量 -> 1 人工制品。
    /// 2026-12-13 削弱：每回合只能进入一次，重复进入会被跳过。
    /// </summary>
    public static async Task EnterInsight(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        Player player,
        CardModel? source)
    {
        // 每回合限一次：本回合已进入过【明察】则直接跳过（含自动触发与卡牌/药水主动进入）。
        var gate = LumiaCombatState.TryGet(player);
        if (gate is not null && gate.InsightEnteredThisTurn)
        {
            return;
        }

        // 扣 4 点线索；SpendClue 内部已处理消费互生（返还 1 灵能）。
        if (!await SpendClue(choiceContext, combatState, player, InsightCost, source))
        {
            return;
        }

        if (!StancesCanCoexist(player) &&
            LumiaCombatState.TryGet(player)?.SpiritcraftMultiplierOverride is null)
        {
            var seance = player.Creature.GetPower<SeancePower>();
            if (seance is not null)
            {
                await PowerCmd.Remove(seance);
            }
        }

        if (!LumiaStance.InInsight(player))
        {
            await PowerCmd.Apply<InsightPower>(
                choiceContext,
                player.Creature,
                1,
                player.Creature,
                source);
        }

        var state = LumiaCombatState.TryGet(player);
        if (state is not null)
        {
            state.RegisterInsightEntry();
            state.WasInInsightThisTurn = true;
            state.InsightEnteredThisTurn = true;
        }

        await PlayerCmd.GainEnergy(1, player);

        if (player.Creature.GetPowerAmount<ArtifactPower>() <= 0)
        {
            await PowerCmd.Apply<ArtifactPower>(
                choiceContext,
                player.Creature,
                1,
                player.Creature,
                source);
        }

        // 《怪谈专栏》：进入姿态时触发。
        await GhostStoryColumnPower.Trigger(choiceContext, player);

        // 《通宵档案》：进入明察时给格挡与抽牌。
        await CaseFilesPower.OnInsightEntered(choiceContext, player);

        // 遗物回调（《裂纹放大镜》《全天候搜查证》等）。
        foreach (var relic in LumiaRelic.Of(player))
        {
            await relic.OnStanceEntered(choiceContext, player, insight: true);
        }
    }

    /// <summary>
    /// 直接赋予【明察】姿态，**不**走常规进入流程：
    /// 不检查/不扣除 4 点线索，也不获得该次进入的 1 点能量。
    /// 供 #89《昼夜连勤》的【推演】段使用。
    /// 【人工制品】规则与常规进入一致：当前没有时补 1 层。
    /// 已处于【明察】时不再重复赋予（资源仍照常消耗）。
    /// 2026-12-13 削弱：同样受「每回合限进入一次【明察】」约束。
    /// </summary>
    public static async Task GrantInsightStance(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? source)
    {
        var gate = LumiaCombatState.TryGet(player);
        if (gate is not null && gate.InsightEnteredThisTurn)
        {
            return;
        }

        if (!StancesCanCoexist(player) &&
            LumiaCombatState.TryGet(player)?.SpiritcraftMultiplierOverride is null)
        {
            var seance = player.Creature.GetPower<SeancePower>();
            if (seance is not null)
            {
                await PowerCmd.Remove(seance);
            }
        }

        if (!LumiaStance.InInsight(player))
        {
            await PowerCmd.Apply<InsightPower>(
                choiceContext,
                player.Creature,
                1,
                player.Creature,
                source);
        }

        var state = LumiaCombatState.TryGet(player);
        if (state is not null)
        {
            state.RegisterInsightEntry();
            state.WasInInsightThisTurn = true;
            state.InsightEnteredThisTurn = true;
        }

        if (player.Creature.GetPowerAmount<ArtifactPower>() <= 0)
        {
            await PowerCmd.Apply<ArtifactPower>(
                choiceContext,
                player.Creature,
                1,
                player.Creature,
                source);
        }

        await GhostStoryColumnPower.Trigger(choiceContext, player);
        await CaseFilesPower.OnInsightEntered(choiceContext, player);

        foreach (var relic in LumiaRelic.Of(player))
        {
            await relic.OnStanceEntered(choiceContext, player, insight: true);
        }
    }

    /// <summary>
    /// 进入【降灵】。已在【降灵】中再次进入时允许重新执行一次入场奖励（规范 3.2）。
    /// 2026-12-13 削弱：每回合只能进入一次，重复进入会被跳过（同回合内本就仍处于【降灵】）。
    /// </summary>
    /// <param name="source">来源模型：卡牌或药水。只用于取 CombatState 与传给 PowerCmd。</param>
    /// <param name="takeAll">《幽冥同行》：三选一改为全部加入手牌。</param>
    public static async Task EnterSeance(
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        bool takeAll = false,
        bool ethereal = true)
    {
        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        // 每回合限一次：本回合已进入过【降灵】则直接跳过（卡牌/药水的其余效果照常结算）。
        var gate = LumiaCombatState.TryGet(player);
        if (gate is not null && gate.SeanceEnteredThisTurn)
        {
            return;
        }

        if (!StancesCanCoexist(player))
        {
            var insight = player.Creature.GetPower<InsightPower>();
            if (insight is not null)
            {
                await PowerCmd.Remove(insight);
            }
        }

        await PowerCmd.Apply<SeancePower>(
            choiceContext,
            player.Creature,
            1,
            player.Creature,
            source as CardModel);

        // 《通灵体质》：进入降灵时额外获得灵能。
        await MediumConstitutionPower.OnSeanceEntered(choiceContext, player);

        // 入场奖励 1：灵障（基础 4 层，遗物钩子当前无增补）。
        var entryBarrier = LumiaRelic.Of(player)
            .Aggregate(SeanceEntryBarrier, (value, relic) => relic.ModifySeanceEntryBarrier(player, value));
        await GainSpiritBarrier(choiceContext, player, entryBarrier, source as CardModel);

        // 入场奖励 2：三选一灵术牌。
        await OfferSeanceCards(choiceContext, player, takeAll, ethereal);

        if (gate is not null)
        {
            gate.SeanceEnteredThisTurn = true;
        }

        // 《怪谈专栏》：进入姿态时触发。
        await GhostStoryColumnPower.Trigger(choiceContext, player);

        // 遗物回调。
        foreach (var relic in LumiaRelic.Of(player))
        {
            await relic.OnStanceEntered(choiceContext, player, insight: false);
        }
    }

    private static async Task OfferSeanceCards(
        PlayerChoiceContext choiceContext,
        Player player,
        bool takeAll,
        bool ethereal)
    {
        var candidates = ModelDb.CardPool<MyCharacterCardPool>().AllCards
            .Where(SeanceCandidatePool.Contains)
            // 机制调整（用户 2026-12-13）：三选一只包括普通（白）与罕见（蓝）卡，
            // 不包括稀有（金）卡。仅约束入场三选一；《灵界口供》的灵术段生成不走此处。
            .Where(c => c.Rarity is CardRarity.Common or CardRarity.Uncommon)
            .ToList();

        // 《灵界名片》：候选数量 +1。
        var count = LumiaRelic.Of(player)
            .Aggregate(SeanceCandidateCount, (value, relic) => relic.ModifySeanceCandidateCount(player, value));

        var offered = CardFactory
            .GetDistinctForCombat(player, candidates, count, player.RunState.Rng.CombatCardGeneration)
            .ToList();

        if (offered.Count == 0)
        {
            return;
        }

        foreach (var card in offered)
        {
            card.AddKeyword(CardKeyword.Exhaust);
            if (ethereal)
            {
                card.AddKeyword(CardKeyword.Ethereal);
            }

            card.EnergyCost.SetThisTurnOrUntilPlayed(0);
            SpiritcraftFreeCast.Mark(card, player);
        }

        if (takeAll)
        {
            foreach (var card in offered)
            {
                await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
            }

            return;
        }

        // FromChooseACardScreen 内部上限是 3 张；装了《灵界名片》后候选会变 4 张，
        // 走该接口会抛异常。超过 3 张时改用网格选择。
        CardModel? selected;
        if (offered.Count <= 3)
        {
            selected = await CardSelectCmd.FromChooseACardScreen(choiceContext, offered, player, true);
        }
        else
        {
            var prefs = new CardSelectorPrefs(CardSelectorPrefs.TransformSelectionPrompt, 1)
            {
                Cancelable = true
            };

            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, offered, player, prefs))
                .FirstOrDefault();
        }

        if (selected is null)
        {
            return;
        }

        await CardPileCmd.AddGeneratedCardToCombat(selected, PileType.Hand, player);
    }

    /// <summary>
    /// 能力牌上的【灵术 X】判定：资源够就扣 X 点并返回 true，不够则不扣并返回 false。
    /// 供无法拿到 <see cref="CardPlay"/> 的触发点（如能力牌回合开始）使用。
    /// 扣除走 <see cref="SpendSpirit"/>，因此 >= 2 时照常触发消费互生。
    /// </summary>
    public static async Task<bool> TrySpendSpiritForPower(
        PlayerChoiceContext choiceContext,
        Player player,
        int cost,
        int scaledValue,
        Func<int, Task> effect)
    {
        var combatState = player.Creature.CombatState;
        if (combatState is null || SpiritAmount(player) < cost)
        {
            return false;
        }

        var multiplier = SpiritcraftMultiplier(player);
        if (!await SpendSpirit(choiceContext, combatState, player, cost, null))
        {
            return false;
        }

        var state = LumiaCombatState.TryGet(player);
        if (state is not null)
        {
            state.SpiritcraftMultiplierOverride = multiplier;
        }

        try
        {
            await effect(ScaleSpiritcraft(player, scaledValue));
        }
        finally
        {
            if (state is not null)
            {
                state.SpiritcraftMultiplierOverride = null;
            }
        }

        await SpiritDetectiveAgencyPower.OnTriggered(choiceContext, player);
        return true;
    }

    /// <summary>
    /// 从【降灵】三选一候选牌池中随机取 1 张**带【灵术】的**牌加入手牌，本回合费用变为 0。
    /// 供 #77《灵界口供》的【灵术】段使用。
    ///
    /// 注意：候选池白名单里含少量只有【推演】的牌（#76/#78/#83），
    /// 但 #77 要求「生成的牌始终带有【灵术】」，所以这里额外按
    /// <see cref="ISpiritSkillCard"/> 过滤一次。
    /// </summary>
    public static async Task AddRandomSpiritcraftCard(
        PlayerChoiceContext choiceContext,
        Player player,
        CardModel? source)
    {
        var candidates = ModelDb.CardPool<MyCharacterCardPool>().AllCards
            .Where(SeanceCandidatePool.Contains)
            .Where(card => card is ISpiritSkillCard)
            .ToList();

        if (candidates.Count == 0)
        {
            return;
        }

        var generated = CardFactory
            .GetForCombat(player, candidates, 1, player.RunState.Rng.CombatCardGeneration)
            .FirstOrDefault();

        if (generated is null)
        {
            return;
        }

        generated.EnergyCost.SetThisTurnOrUntilPlayed(0);
        await CardPileCmd.AddGeneratedCardToCombat(generated, PileType.Hand, player);
    }

    /// <summary>两种姿态当前是否可以共存（《表里双生》永久 / 《昼夜连勤》本回合）。</summary>
    public static bool StancesCanCoexist(Player player)
    {
        if (player.Creature.GetPower<DualNaturePower>() is not null)
        {
            return true;
        }

        return LumiaCombatState.TryGet(player)?.StancesUnrestrictedThisTurn ?? false;
    }

    // ------------------------------------------------------------------
    // 灵祟 / 灵障
    // ------------------------------------------------------------------

    /// <summary>施加【灵祟】并立即做即死判定（规范 4.1）。</summary>
    public static async Task ApplyHaunting(
        PlayerChoiceContext choiceContext,
        Creature target,
        int amount,
        Creature applier,
        CardModel? source)
    {
        if (amount <= 0 || !target.IsAlive)
        {
            return;
        }

        await PowerCmd.Apply<HauntingPower>(choiceContext, target, amount, applier, source);
        await CheckHauntingDeath(choiceContext, target, source);
    }

    /// <summary>
    /// 灵祟即死判定：当前生命值 &lt;= 灵祟层数 且生命值 &gt; 0 时立即死亡。
    /// </summary>
    public static async Task CheckHauntingDeath(
        PlayerChoiceContext choiceContext,
        Creature target,
        CardModel? source)
    {
        if (!target.IsAlive)
        {
            return;
        }

        var haunting = target.GetPower<HauntingPower>();
        if (haunting is null || haunting.Amount <= 0)
        {
            return;
        }

        if (target.CurrentHp > haunting.Amount)
        {
            return;
        }

        await CreatureCmd.Kill(target, source);
    }

    /// <summary>对一组敌人批量施加灵祟，然后逐个判定即死。</summary>
    public static async Task ApplyHauntingToAll(
        PlayerChoiceContext choiceContext,
        IEnumerable<Creature> targets,
        int amount,
        Creature applier,
        CardModel? source)
    {
        var list = targets.Where(t => t.IsAlive).ToList();

        foreach (var target in list)
        {
            await PowerCmd.Apply<HauntingPower>(choiceContext, target, amount, applier, source);
        }

        foreach (var target in list.Where(t => t.IsAlive).ToList())
        {
            await CheckHauntingDeath(choiceContext, target, source);
        }
    }

    public static async Task GainSpiritBarrier(
        PlayerChoiceContext choiceContext,
        Player player,
        int amount,
        CardModel? source)
    {
        if (amount <= 0)
        {
            return;
        }

        await PowerCmd.Apply<SpiritBarrierPower>(
            choiceContext,
            player.Creature,
            amount,
            player.Creature,
            source);

        // 遗物回调（《除灵贴纸》：首次获得灵障额外 +3）。
        // 用重入标记防止遗物回调里再次 GainSpiritBarrier 导致无限递归。
        var state = LumiaCombatState.TryGet(player);
        if (state is null || state.InBarrierGainHook)
        {
            return;
        }

        state.InBarrierGainHook = true;
        try
        {
            foreach (var relic in LumiaRelic.Of(player))
            {
                await relic.OnSpiritBarrierGained(choiceContext, player, amount);
            }
        }
        finally
        {
            state.InBarrierGainHook = false;
        }
    }

    // ------------------------------------------------------------------
    // 通用小工具
    // ------------------------------------------------------------------

    /// <summary>随机弃掉一张手牌，返回是否真的弃掉了。</summary>
    public static async Task<bool> DiscardRandomCard(PlayerChoiceContext choiceContext, Player player) =>
        await DiscardRandomCardWithResult(choiceContext, player) is not null;

    /// <summary>
    /// 随机弃掉一张手牌并返回被弃掉的牌（供《歪打正着》自动打出）。
    /// 返回 null 表示没弃成（手牌为空 / 被《备用墨水瓶》改成手动选择且取消）。
    /// </summary>
    public static async Task<CardModel?> DiscardRandomCardWithResult(PlayerChoiceContext choiceContext, Player player)
    {
        var hand = player.PlayerCombatState?.Hand.Cards;
        if (hand is not { Count: > 0 })
        {
            return null;
        }

        // 《备用墨水瓶》：前 2 次随机弃牌改为手动选择。
        var inkwell = LumiaRelic.Of(player).OfType<SpareInkwell>().FirstOrDefault();
        if (inkwell is not null && inkwell.TryConsumeCharge())
        {
            var chosen = (await CardSelectCmd.FromHand(
                choiceContext,
                player,
                new CardSelectorPrefs(CardSelectorPrefs.DiscardSelectionPrompt, 1),
                null,
                inkwell)).FirstOrDefault();

            if (chosen is not null)
            {
                await CardCmd.Discard(choiceContext, chosen);
                return chosen;
            }
        }

        var discarded = player.RunState.Rng.CombatTargets.NextItem(hand.ToList());
        if (discarded is null)
        {
            return null;
        }

        // 《神探的奇思妙想》：随机弃牌改为洗回抽牌堆顶（不再算作弃牌）。
        if (DetectivesWhimPower.IsActive(player))
        {
            await DetectivesWhimPower.RedirectDiscard(choiceContext, player, discarded);
            return null;
        }

        await CardCmd.Discard(choiceContext, discarded);

        // 遗物回调（《薄荷提神糖》）。
        foreach (var relic in LumiaRelic.Of(player))
        {
            await relic.OnRandomDiscard(choiceContext, player);
        }

        return discarded;
    }

    // ------------------------------------------------------------------
    // 通用效果助手（说明书里反复出现的原版效果，统一走这里）
    // ------------------------------------------------------------------

    /// <summary>下回合开始时获得格挡（原版 <see cref="BlockNextTurnPower"/>）。</summary>
    public static async Task GainBlockNextTurn(PlayerChoiceContext choiceContext, Player player, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        await PowerCmd.Apply<BlockNextTurnPower>(
            choiceContext,
            player.Creature,
            amount,
            player.Creature,
            null);
    }

    /// <summary>下回合多抽牌（原版 <see cref="DrawCardsNextTurnPower"/>，结算后自删）。</summary>
    public static async Task DrawNextTurn(PlayerChoiceContext choiceContext, Player player, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        await PowerCmd.Apply<DrawCardsNextTurnPower>(
            choiceContext,
            player.Creature,
            amount,
            player.Creature,
            null);
    }

    /// <summary>【活力】：下一次攻击额外造成等量伤害，随后消耗（原版 <see cref="VigorPower"/>；未攻击可跨回合保留）。</summary>
    public static async Task GainVigor(
        PlayerChoiceContext choiceContext,
        Player player,
        int amount,
        CardModel? source)
    {
        if (amount <= 0)
        {
            return;
        }

        await PowerCmd.Apply<VigorPower>(
            choiceContext,
            player.Creature,
            amount,
            player.Creature,
            source);
    }

    /// <summary>本回合攻击伤害翻倍（原版 <see cref="DoubleDamagePower"/>）。</summary>
    public static async Task GainDoubleDamage(PlayerChoiceContext choiceContext, Player player, int turns = 1)
    {
        if (turns <= 0)
        {
            return;
        }

        await PowerCmd.Apply<DoubleDamagePower>(
            choiceContext,
            player.Creature,
            turns,
            player.Creature,
            null);
    }

    /// <summary>【残影】：格挡在下回合开始时不清空（原版 <see cref="BlurPower"/>）。</summary>
    public static async Task GainBlur(PlayerChoiceContext choiceContext, Player player, int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        await PowerCmd.Apply<BlurPower>(
            choiceContext,
            player.Creature,
            amount,
            player.Creature,
            null);
    }

    /// <summary>【脆弱化】：使目标的易伤与虚弱效果翻倍（原版 <see cref="DebilitatePower"/>）。</summary>
    public static async Task ApplyDebilitate(
        PlayerChoiceContext choiceContext,
        Creature target,
        int amount,
        Creature applier,
        CardModel? source)
    {
        if (amount <= 0 || !target.IsAlive)
        {
            return;
        }

        await PowerCmd.Apply<DebilitatePower>(choiceContext, target, amount, applier, source);
    }

    /// <summary>击碎目标至多 <paramref name="amount"/> 点格挡，返回实际击碎量。</summary>
    public static async Task<decimal> BreakBlock(
        PlayerChoiceContext choiceContext,
        Creature target,
        decimal amount,
        Creature? remover)
    {
        if (amount <= 0 || target.Block <= 0)
        {
            return 0m;
        }

        var broken = Math.Min(target.Block, amount);
        await CreatureCmd.LoseBlock(choiceContext, target, broken, remover);
        return broken;
    }

    /// <summary>对所有存活敌人各造成一次伤害（单条攻击命令，与原版 AOE 一致）。</summary>
    public static async Task DamageAllEnemies(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay,
        decimal amount,
        CardModel source)
    {
        var combatState = cardPlay.Card.CombatState;
        if (combatState is null)
        {
            return;
        }

        await DamageCmd.Attack(amount)
            .FromCard(source, cardPlay)
            .TargetingAllOpponents(combatState)
            .Execute(choiceContext);
    }

    /// <summary>对随机存活敌人造成一次伤害（多段时逐段重选目标）。</summary>
    public static async Task DamageRandomEnemy(
        PlayerChoiceContext choiceContext,
        CardPlay cardPlay,
        decimal amount,
        CardModel source)
    {
        var combatState = cardPlay.Card.CombatState;
        if (combatState is null)
        {
            return;
        }

        var living = combatState.Enemies.Where(e => e.IsAlive).ToList();
        var target = cardPlay.Player.RunState.Rng.CombatTargets.NextItem(living);
        if (target is null)
        {
            return;
        }

        await DamageCmd.Attack(amount).FromCard(source, cardPlay).Targeting(target).Execute(choiceContext);
    }
}
