using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;

namespace MyCharacter.MyCharacterCode.Mechanics;

/// <summary>
/// 追踪【降灵】三选一衍生牌的「本回合灵术免灵能」状态。
///
/// 规范 3.2：衍生牌本回合内触发其【灵术】时无需消耗【灵能】，
/// 且该次免消耗**不**触发消费互生。若留存到下回合且失去【虚无】，
/// 恢复原本费用并正常消耗灵能 —— 所以这里记录授予时的玩家回合号。
/// </summary>
public static class SpiritcraftFreeCast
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
