using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MyCharacter.MyCharacterCode;

namespace MyCharacter.MyCharacterCode.Patches;

/// <summary>
/// 地图位置标记放大。
///
/// 原版 map_marker.tscn 把 NMapMarker(TextureRect) 固定成 40x40
/// （anchors_preset=8 中心锚，offset ±40，expand_mode=2 FIT_WIDTH +
/// stretch_mode=5 KEEP_ASPECT_CENTERED），任何纹理都会被等比压进这 40x40。
/// 只换大图无效，必须在控件就绪后把尺寸放大。
///
/// 关键时序（实测）：NMapScreen 先 GetNode 拿到实例，再调 Initialize(player)，
/// 而 Initialize 里才把 Texture 赋上。_Ready 里并不碰 Texture。
/// 所以尺寸必须两处都兜底：
///   1. _Ready 的 Postfix —— 尽早设好 Size/PivotOffset/_posOffset；
///   2. Initialize 的 Postfix —— 赋完纹理后再确认一次，防止任何重算把尺寸改回去。
/// </summary>
[HarmonyPatch(typeof(NMapMarker), "_Ready")]
public static class MapMarkerSizePatch
{
    /// <summary>新标记显示尺寸（原版 40x40；纹理 56x72 等比正好铺满）。</summary>
    private static readonly Vector2 MarkerSize = new(56f, 72f);

    /// <summary>标记相对地图节点的悬挂偏移（原版 Y = -35，放大后加高避免压住节点图标）。</summary>
    private const float OffsetY = -42f;

    private static void Postfix(NMapMarker __instance)
    {
        ApplySize(__instance, "_Ready");
    }

    /// <summary>赋完 Texture 后再确认一次尺寸。</summary>
    [HarmonyPatch(typeof(NMapMarker), nameof(NMapMarker.Initialize))]
    [HarmonyPostfix]
    private static void AfterInitialize(NMapMarker __instance)
    {
        ApplySize(__instance, "Initialize");
    }

    private static void ApplySize(NMapMarker inst, string stage)
    {
        // 显式钉住拉伸行为：不因纹理尺寸改变控件最小尺寸，纹理等比居中。
        inst.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
        inst.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;

        inst.Size = MarkerSize;
        inst.PivotOffset = MarkerSize / 2f;

        var field = AccessTools.Field(typeof(NMapMarker), "_posOffset");
        if (field != null)
        {
            // 与原版 _Ready 公式一致：(-Size.X * 0.5, Y)。
            field.SetValue(inst, new Vector2(-MarkerSize.X * 0.5f, OffsetY));
        }

        var tex = inst.Texture;
        MainFile.Logger.Info(
            $"[MapMarker] {stage}: size={inst.Size} pivot={inst.PivotOffset} " +
            $"tex={(tex != null ? tex.GetWidth() + "x" + tex.GetHeight() : "NULL")} " +
            $"expand={inst.ExpandMode} stretch={inst.StretchMode} visible={inst.Visible}");
    }
}

/// <summary>
/// 极速模式（Blitz）顶栏进度指针倒立修正。
///
/// 原版 NBlitzTopBarMap.Initialize 会调 _marker.Invert()，随后 SetMapPoint
/// 以 Scale.Y = -1（垂直镜像）渲染指针——这是原版设计：原版标记贴图翻转后
/// 尖端朝上指向顶栏，视觉上依然协调。但本 mod 的 map_marker_char_name.png
/// 是按正立绘制的角色徽章（头在上、怀表在下），翻转后即成"倒立"。
///
/// 修复：仅当贴图属于本 mod（资源路径含 "MyCharacter"）时，用 FlipV 抵消
/// 垂直镜像——极速模式 Scale.Y=-1 + FlipV=true 双重翻转 = 正立显示；
/// 普通地图界面 Scale.Y=+1 + FlipV=false = 原样显示。
/// 原版角色贴图路径不匹配，判定不命中，完全不受影响。
/// </summary>
[HarmonyPatch(typeof(NMapMarker), nameof(NMapMarker.SetMapPoint))]
public static class MapMarkerBlitzFlipVPatch
{
    private static void Postfix(NMapMarker __instance)
    {
        var tex = __instance.Texture;
        var path = tex?.ResourcePath;
        if (string.IsNullOrEmpty(path) ||
            !path.Contains("MyCharacter", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        // 极速模式 Invert 后 Scale.Y=-1：FlipV 抵消镜像，使徽章正立。
        __instance.FlipV = __instance.Scale.Y < 0;

        MainFile.Logger.Info(
            $"[MapMarker] SetMapPoint flip fix: scale={__instance.Scale} flipV={__instance.FlipV} tex={path}");
    }
}
