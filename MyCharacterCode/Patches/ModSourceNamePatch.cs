using System;
using HarmonyLib;
using MyCharacter.MyCharacterCode;

namespace MyCharacter.MyCharacterCode.Patches;

/// <summary>
/// 把 BaseLib「内容来源」标注里的本模组标识统一改为「Lumia」。
///
/// 背景：BaseLib 会在事件页左下角显示事件来源模组（EventSourceLabel），
/// 遗物/药水等悬浮提示也有同款来源标注，文本由
/// <see cref="BaseLib.Utils.WhatMod.FindModName"/> 决定——
/// 其默认配置 ModIdDisplayMode=Id 时显示模组 id「MyCharacter」，
/// 切成 Name 模式则显示 manifest 中文全名，都无法精确得到「Lumia」。
///
/// 方案：Prefix 拦截 FindModName(Type)——凡来自本程序集的类型直接返回
/// 「Lumia」并跳过原实现。Prefix 跳过与调用方无关、天然顺序无关；
/// 事件页、遗物、药水、古神等所有来源标注一并生效。
/// 其他模组与原版内容不受影响（返回 true 走原逻辑）。
///
/// 注意：多人联机的模组一致性校验走 ModManager 的 manifest id/version，
/// 与本补丁无关，不影响联机。
/// </summary>
[HarmonyPatch(typeof(BaseLib.Utils.WhatMod), nameof(BaseLib.Utils.WhatMod.FindModName), new[] { typeof(Type) })]
public static class ModSourceNamePatch
{
    /// <summary>本模组内容在来源标注中显示的名称。</summary>
    private const string DisplayName = "Lumia";

    [HarmonyPrefix]
    private static bool Override(Type type, ref string __result)
    {
        if (type.Assembly != typeof(ModSourceNamePatch).Assembly)
        {
            return true; // 非本模组内容走原实现
        }

        __result = DisplayName;
        return false; // 跳过原 FindModName
    }
}
