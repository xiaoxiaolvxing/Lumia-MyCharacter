using BaseLib.Abstracts;
using BaseLib.BaseLibScenes;
using BaseLib.Patches.UI;
using MyCharacter.MyCharacterCode.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace MyCharacter.MyCharacterCode.Resources;

public sealed class SpiritResource() : BasicCustomResource("MYCHARACTER-SPIRIT", -1)
{
    // 计数徽章单独放在 charui，避免覆盖 relics/relic.png 这个全局遗物占位图。
    public override string IconPath => $"{MainFile.ResPath}/images/charui/spirit_counter_lumia.png";
    public override string TexturePath => IconPath;
    public override Color MainColor => new("91c6dc");

    /// <summary>
    /// 只注册战斗内的资源计数，**不**注册卡面费用圈。
    ///
    /// 基类 <see cref="BasicCustomResource.RegisterResourceVisuals{T}"/> 会额外在
    /// <c>ExtraCardUi.CardUiPositioning.AroundCost</c> 挂一个 <see cref="NAdditionalCostDisplay"/>，
    /// 那就是卡牌左上角那个带数字的绿色圆圈。
    ///
    /// 但本职业的灵能费用已经在卡面文案里写清楚了（「消耗 2 点灵能：……」），
    /// 再叠一个费用圈既重复又遮挡卡图，所以这里去掉它。
    /// 注意：去掉的只是**视觉**，灵能费用本身仍由 <c>CustomResources&lt;SpiritResource&gt;.SetCanonicalCost</c>
    /// 正常结算，卡牌依然会因为灵能不足而无法打出。
    /// </summary>
    public override void RegisterResourceVisuals<T>()
    {
        ValidateType<T>("RegisterResourceVisuals");

        ExtraCombatUi.RegisterCombatUiElement(delegate(NCombatUi ui, Player player, CombatState combatState)
        {
            var playerCombatState = player.PlayerCombatState;
            if (playerCombatState is null)
            {
                return null;
            }

            if (CustomResources<T>.Get(playerCombatState) is not BasicCustomResource resource)
            {
                return null;
            }

            var texture = PreloadManager.Cache.GetTexture2D(resource.TexturePath);
            var display = NAdditionalResourceDisplay.Create<T>(player, resource, texture);
            ui.AddChild(display, false, (Node.InternalMode)0);
            return (Control)display;
        }, ExtraCombatUi.CombatUiPositioning.AroundEnergy);
    }
}
