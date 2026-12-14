using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.RunHistoryScreen;
using MyCharacter.MyCharacterCode;

namespace MyCharacter.MyCharacterCode.Patches;

/// <summary>
/// 历史记录页（Run History）玩家头像尺寸修正。
///
/// 原版 run_history_player_icon.tscn 的 %Icon(TextureRect) 未设 IgnoreSize
/// （expand_mode=KEEP_SIZE），控件最小尺寸跟随贴图原始像素：原版角色的
/// 头像贴图与场景设计框一致所以正常；本 mod 的 character_icon_char_name.png
/// 为 128x128，大于设计框，导致历史记录页头像溢出、挤压布局。
/// （顶栏等其他使用同一贴图的场景已设 IgnoreSize，不受影响。）
///
/// 修复策略：
///   1. _Ready 的 Postfix —— 此时贴图尚未赋值，TextureRect 的 Size 就是
///      场景设计框尺寸，捕获备用；
///   2. LoadRun 的 Postfix —— 贴图已赋值，若贴图尺寸与设计框不一致，
///      改为 IgnoreSize + KeepAspectCentered 并把控件尺寸钉回设计框
///      （等比缩放居中，不破坏布局）。
/// 原版角色贴图与设计框一致，判定不命中，完全不受影响。
/// </summary>
[HarmonyPatch(typeof(NRunHistoryPlayerIcon), "_Ready")]
public static class RunHistoryIconPatch
{
    /// <summary>各实例的场景设计框尺寸（_Ready 时捕获）。</summary>
    private static readonly ConditionalWeakTable<NRunHistoryPlayerIcon, StrongBox<Vector2>> DesignSizes = new();

    private static void Postfix(NRunHistoryPlayerIcon __instance)
    {
        var icon = GetIcon(__instance);
        if (icon is null)
        {
            return;
        }

        DesignSizes.GetOrCreateValue(__instance).Value = icon.Size;
    }

    /// <summary>贴图赋值后再核对尺寸。</summary>
    [HarmonyPatch(typeof(NRunHistoryPlayerIcon), nameof(NRunHistoryPlayerIcon.LoadRun))]
    [HarmonyPostfix]
    private static void AfterLoadRun(NRunHistoryPlayerIcon __instance)
    {
        var icon = GetIcon(__instance);
        if (icon?.Texture is null || !DesignSizes.TryGetValue(__instance, out var box))
        {
            return;
        }

        var design = box.Value;
        if (design.X <= 0 || design.Y <= 0)
        {
            return;
        }

        var texW = icon.Texture.GetWidth();
        var texH = icon.Texture.GetHeight();

        // 贴图与设计框一致（原版角色）→ 不干预。
        if (texW == (int)design.X && texH == (int)design.Y)
        {
            return;
        }

        // 不因贴图尺寸改变控件最小尺寸，纹理等比居中缩放进设计框。
        icon.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        icon.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
        icon.Size = design;

        MainFile.Logger.Info(
            $"[RunHistoryIcon] tex={texW}x{texH} design={design.X}x{design.Y} -> IgnoreSize+KeepAspectCentered");
    }

    private static TextureRect? GetIcon(NRunHistoryPlayerIcon instance)
        => AccessTools.Field(typeof(NRunHistoryPlayerIcon), "_icon")?.GetValue(instance) as TextureRect;
}
