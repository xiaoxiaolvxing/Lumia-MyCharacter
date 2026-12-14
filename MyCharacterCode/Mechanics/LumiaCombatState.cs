using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Mechanics;

/// <summary>
/// 每场战斗、每名玩家各一份的露弥娅私有战斗状态。
///
/// 用 <see cref="NotNullSpireField{TKey,TVal}"/> 挂在 PlayerCombatState 上：随战斗自动失效，
/// 不需要手写清理逻辑，也不会污染存档。
///
/// 回合级标记用「惰性重置」实现 —— 每次访问时比对 TurnNumber，变了就清空回合标记。
/// 这样不需要依赖任何 hook 派发顺序，也不会因为战斗中途插入的额外回合而错乱。
/// </summary>
public sealed class LumiaCombatState
{
    private static readonly NotNullSpireField<PlayerCombatState, LumiaCombatState> Field =
        new(() => new LumiaCombatState());

    private int _lastTurnNumber = -1;

    // ---- 整场战斗累计（不随回合重置） ----

    /// <summary>本场战斗进入过【明察】的次数（《结案陈词》用）。</summary>
    public int InsightEntries { get; private set; }

    /// <summary>本场战斗累计实际消耗的线索 + 灵能总量（《真相与怪谈的终幕》用）。</summary>
    public int TotalResourcesSpent { get; private set; }

    // ---- 回合级标记 ----

    /// <summary>本回合【降灵】的灵术倍率被《百鬼开路》提升到 2 倍。</summary>
    public bool SeanceTripleThisTurn { get; set; }

    /// <summary>
    /// 正在结算的灵术段使用的倍率快照。
    /// 扣灵能时消费互生可能获得足够线索而自动退出【降灵】，但本次灵术已经判定成功，
    /// 它的数值仍应按判定时的姿态倍率结算。
    /// </summary>
    public decimal? SpiritcraftMultiplierOverride { get; set; }

    /// <summary>本回合是否曾处于过【明察】（《表里交错》用）。</summary>
    public bool WasInInsightThisTurn { get; set; }

    /// <summary>《逻辑闭环》：本回合下一张攻击牌额外打出 1 次的待结算次数。</summary>
    public int NextAttackExtraPlay { get; set; }

    /// <summary>《紧急预案》：本回合下一次推演/灵术免除资源消耗。</summary>
    public bool FreeNextPredictOrSpiritcraft { get; set; }

    /// <summary>《全知推理》：本回合推演效果结算 2 次的待结算次数。</summary>
    public int DoubleNextPredict { get; set; }

    /// <summary>《完美重现》：本回合是否已领取过「首次推演额外能量」。</summary>
    public bool PerfectRecreationEnergyUsedThisTurn { get; set; }

    /// <summary>《翻案》升级版：本场战斗灵术段免灵能消耗的牌（随战斗自动清理）。</summary>
    public HashSet<CardModel> SpiritcraftFreeCombatCards { get; } = new();

    /// <summary>《翻案》升级版：本场战斗推演段免线索消耗的牌（随战斗自动清理）。</summary>
    public HashSet<CardModel> PredictFreeCombatCards { get; } = new();

    /// <summary>本回合是否已进入过【明察】（2026-12-13 削弱：每回合限进入一次）。</summary>
    public bool InsightEnteredThisTurn { get; set; }

    /// <summary>本回合是否已进入过【降灵】（2026-12-13 削弱：每回合限进入一次）。</summary>
    public bool SeanceEnteredThisTurn { get; set; }

    /// <summary>《万灵归宗》：本回合首次成功灵术已触发全体灵祟。</summary>
    public bool AllSpiritsReturnTriggeredThisTurn { get; set; }

    /// <summary>《双界回响》：本回合还能触发几次抽牌。</summary>
    public int EchoDrawRemaining { get; set; }

    /// <summary>《昼夜连勤》：本回合临时解除姿态互斥。</summary>
    public bool StancesUnrestrictedThisTurn { get; set; }

    /// <summary>《昼夜连勤》/《表里双生》在进入姿态时查询用。</summary>
    public static LumiaCombatState Get(Player player)
    {
        var state = Field[player.PlayerCombatState!];
        state.EnsureTurn(player);
        return state;
    }

    public static LumiaCombatState? TryGet(Player player)
    {
        if (player.PlayerCombatState is null)
        {
            return null;
        }

        var state = Field[player.PlayerCombatState];
        state.EnsureTurn(player);
        return state;
    }

    public void RegisterInsightEntry() => InsightEntries++;

    public void RegisterResourceSpent(int amount) => TotalResourcesSpent += Math.Max(0, amount);

    /// <summary>本回合灵障是否抵消过伤害（《通灵体质》《灵障反击》等用）。</summary>
    public bool BarrierAbsorbedThisTurn { get; private set; }

    public void RegisterBarrierAbsorb() => BarrierAbsorbedThisTurn = true;

    /// <summary>是否正在派发「获得灵障」的遗物回调，用于防止递归。</summary>
    public bool InBarrierGainHook { get; set; }

    private void EnsureTurn(Player player)
    {
        var turn = player.PlayerCombatState?.TurnNumber ?? 0;
        if (turn == _lastTurnNumber)
        {
            return;
        }

        _lastTurnNumber = turn;

        SeanceTripleThisTurn = false;
        SpiritcraftMultiplierOverride = null;
        WasInInsightThisTurn = false;
        NextAttackExtraPlay = 0;
        FreeNextPredictOrSpiritcraft = false;
        DoubleNextPredict = 0;
        PerfectRecreationEnergyUsedThisTurn = false;
        InsightEnteredThisTurn = false;
        SeanceEnteredThisTurn = false;
        AllSpiritsReturnTriggeredThisTurn = false;
        StancesUnrestrictedThisTurn = false;
        EchoDrawRemaining = 0;
        BarrierAbsorbedThisTurn = false;
    }
}
