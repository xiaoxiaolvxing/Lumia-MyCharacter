using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MyCharacter.MyCharacterCode.Powers;

namespace MyCharacter.MyCharacterCode.Patches;

/// <summary>
/// 临时力量/敏捷的回合结束强制回收——不依赖 AfterSideTurnEnd 钩子派发，
/// 仅处理本 Mod 自己的 <see cref="TempAttributeSweepPower"/> 标记，
/// 不触碰原版临时 Power（原版行为一律不干预）。
///
/// 本环境的 Harmony 要求前缀返回 bool/void（Task 返回前缀在 PatchAll 时抛
/// "has not bool or void return type"，且被 BaseLib TryPatchAll 吞掉只留一行
/// [ERROR] 日志——2026-12-14 排查多个临时 buff 变永久问题时发现的根因）。
/// 因此前缀为 void：
/// ① 同步段先摘除全部标记（不在引擎钩子遍历中移除 Power，避免后续监听者被跳过）；
/// ② 扣回异步补做，逐个 try/catch，单个失败不影响其余。
///
/// 两个补丁入口：
/// ① <see cref="TempPowerTurnEndPatch"/>——玩家回合结算入口
///    <c>EndPlayerTurnPhaseTwoInternal(CombatTurnState)</c>（CurrentSide 非 Player
///    时原方法抛异常，因此该方法只出现在玩家回合结束路径）；
///    玩家点击结束回合后立即摘除标记并扣回；
/// ② <see cref="TempPowerTurnStartPatch"/>——玩家回合开始
///    <c>SetupPlayerTurn</c> 兜底：上一回合结算被跳过的残留标记在此强制回收。
///
/// CombatTurnState 为 internal 类型且有重载，回合结束补丁用 <see cref="TargetMethod"/>
/// 反射定位；前缀用 <c>__0</c> + <see cref="Traverse"/> 取其公开属性
/// <c>State</c>（CombatState）与 <c>State.Players</c>。
///
/// 幂等性：标记摘除即作废（_swept），扣回只在首次摘除时执行一次，
/// 两条路径重复触发不会双重扣回。
/// </summary>
internal static class TempPowerSweep
{
    private static readonly object Gate = new();
    private static readonly List<(TempAttributeSweepPower Marker, int Pending)> Queue = new();
    private static bool _deductRunning;

    internal static void SweepFromTurnState(object? turnState)
    {
        if (turnState is null)
        {
            return;
        }

        CombatState? state;
        try
        {
            state = Traverse.Create(turnState).Property("State").GetValue<CombatState?>();
        }
        catch (Exception ex)
        {
            MainFile.Logger.Error($"[{MainFile.ModId}] TempPowerSweep: cannot read turn state: {ex.Message}");
            return;
        }

        foreach (var player in state?.Players ?? Enumerable.Empty<Player>())
        {
            var creature = player.Creature;
            if (creature is null)
            {
                continue;
            }

            foreach (var sweep in creature.Powers.OfType<TempAttributeSweepPower>().ToList())
            {
                int pending;
                try
                {
                    pending = sweep.DetachPending();
                }
                catch (Exception ex)
                {
                    MainFile.Logger.Error($"[{MainFile.ModId}] TempPowerSweep: detach failed: {ex.Message}");
                    continue;
                }

                if (pending > 0)
                {
                    lock (Gate)
                    {
                        Queue.Add((sweep, pending));
                    }
                }
            }
        }

        PumpQueue();
    }

    /// <summary>启动一批异步扣回（同一时间只跑一批，跑完自动接管新入队项）。</summary>
    private static void PumpQueue()
    {
        List<(TempAttributeSweepPower Marker, int Pending)>? batch;
        lock (Gate)
        {
            if (_deductRunning || Queue.Count == 0)
            {
                return;
            }

            batch = new List<(TempAttributeSweepPower, int)>(Queue);
            Queue.Clear();
            _deductRunning = true;
        }

        _ = RunBatch(batch);
    }

    private static async Task RunBatch(List<(TempAttributeSweepPower Marker, int Pending)> batch)
    {
        try
        {
            foreach (var (marker, pending) in batch)
            {
                try
                {
                    await marker.DeductPending(pending);
                }
                catch (Exception ex)
                {
                    MainFile.Logger.Error($"[{MainFile.ModId}] TempPowerSweep: deduct failed: {ex}");
                }
            }
        }
        finally
        {
            lock (Gate)
            {
                _deductRunning = false;
            }

            PumpQueue();
        }
    }
}

/// <summary>玩家回合结算入口（EndPlayerTurnPhaseTwoInternal）前缀：回合结束立即回收。</summary>
[HarmonyPatch]
public static class TempPowerTurnEndPatch
{
    /// <summary>EndPlayerTurnPhaseTwoInternal 的唯一参数类型 CombatTurnState 为 internal 且存在无参重载，按名字+参数个数定位。</summary>
    private static MethodBase TargetMethod()
        => AccessTools.GetDeclaredMethods(typeof(CombatManager))
            .Single(m => m.Name == "EndPlayerTurnPhaseTwoInternal" && m.GetParameters().Length == 1);

    [HarmonyPrefix]
    private static void OnPlayerTurnEndPhaseTwo(object __0)
        => TempPowerSweep.SweepFromTurnState(__0);
}

/// <summary>玩家回合开始（SetupPlayerTurn）前缀：兜底清除上回合残留标记。</summary>
[HarmonyPatch(typeof(CombatManager), "SetupPlayerTurn")]
public static class TempPowerTurnStartPatch
{
    [HarmonyPrefix]
    private static void OnSetupPlayerTurn(object __0)
        => TempPowerSweep.SweepFromTurnState(__0);
}
