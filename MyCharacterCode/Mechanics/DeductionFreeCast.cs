using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Mechanics;

/// <summary>
/// 追踪单张牌的「本回合推演免线索消耗」状态（《翻案》未升级版用）。
///
/// 与 <see cref="SpiritcraftFreeCast"/> 同构：记录授予时的玩家回合号，
/// 仅当次回合内有效。免消耗走 <see cref="MyCharacterMechanics.TryPredict"/>
/// 的 free 路径（不扣点，仍触发消费互生，与《紧急预案》一致）。
/// 战斗级（升级版）免推演在 <see cref="LumiaCombatState.PredictFreeCombatCards"/>。
/// </summary>
public static class DeductionFreeCast
{
    private static readonly SpireField<CardModel, int> GrantedTurn = new(() => -1);

    public static void Mark(CardModel card, Player player)
    {
        GrantedTurn[card] = player.PlayerCombatState?.TurnNumber ?? -1;
    }

    public static bool IsActive(CardModel card, Player player)
    {
        var granted = GrantedTurn[card];
        if (granted < 0)
        {
            return false;
        }

        return granted == (player.PlayerCombatState?.TurnNumber ?? -2);
    }

    public static void Clear(CardModel card) => GrantedTurn[card] = -1;
}
