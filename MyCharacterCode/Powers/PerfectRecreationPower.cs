using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Commands;

namespace MyCharacter.MyCharacterCode.Powers;

/// <summary>
/// #62《完美重现》：
/// 1) 你的【明察】在回合结束时不再自动退出（仅在切入【降灵】时顶掉）；
/// 2) 每回合首次触发【推演】时获得 1 点能量并抽 <c>Draw</c> 张牌。
/// </summary>
public sealed class PerfectRecreationPower : MyCharacterPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Draw", 0)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PowerLoc(
            "完美重现",
            "你的明察在回合结束时不再自动退出（仅在切入降灵时顶掉）；每回合首次触发推演时获得 1 点能量并抽 {Draw} 张牌。",
            "你的明察在回合结束时不再自动退出（仅在切入降灵时顶掉）；每回合首次触发推演时获得 1 点能量并抽 {Draw} 张牌。"),
        _ => new PowerLoc(
            "Perfect Recreation",
            "Your Insight no longer ends at end of turn (only entering Seance removes it). The first Predict each turn grants 1 Energy and draws {Draw} card.",
            "Your Insight no longer ends at end of turn (only entering Seance removes it). The first Predict each turn grants 1 Energy and draws {Draw} card.")
    };

    /// <summary>是否应该阻止【明察】在回合结束时退出。</summary>
    public static bool PreventsInsightExit(Creature creature) =>
        creature.GetPower<PerfectRecreationPower>() is not null;

    /// <summary>【推演】触发时的回调。</summary>
    public static async Task OnPredictTriggered(PlayerChoiceContext choiceContext, Player player)
    {
        var power = player.Creature.GetPower<PerfectRecreationPower>();
        if (power is null)
        {
            return;
        }

        var state = LumiaCombatState.TryGet(player);
        if (state is null || state.PerfectRecreationEnergyUsedThisTurn)
        {
            return;
        }

        state.PerfectRecreationEnergyUsedThisTurn = true;
        await MegaCrit.Sts2.Core.Commands.PlayerCmd.GainEnergy(1, player);

        var draw = power.DynamicVars["Draw"].IntValue;
        if (draw > 0)
        {
            await CardPileCmd.Draw(choiceContext, draw, player, false);
        }
    }
}
