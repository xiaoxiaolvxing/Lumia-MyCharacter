using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Modding;

namespace MyCharacter.MyCharacterCode;

//You're recommended but not required to keep all your code in this package and all your assets in the MyCharacter folder.
[ModInitializer(nameof(Initialize))]
public partial class MainFile : Node
{
    private static int _initialized;
    public const string ModId = "MyCharacter"; //Used for resource filepath
    public const string ResPath = $"res://{ModId}";

    public static MegaCrit.Sts2.Core.Logging.Logger Logger { get; } = new(ModId, MegaCrit.Sts2.Core.Logging.LogType.Generic);

    public static void Initialize()
    {
        if (Interlocked.Exchange(ref _initialized, 1) != 0)
        {
            return;
        }

        // Do NOT call RegisterResourceVisuals here.
        // BaseLib's PostModInitPatch.EarlyPostInit reflects over every CustomResource in this assembly and calls
        // CustomResources<T>.Register, which already invokes RegisterResourceVisuals<T>. Calling it a second time
        // in this initializer registered a second ExtraCombatUi element per resource, so each counter rendered
        // two identical icons on top of each other.

        // 必须手动应用 Harmony 补丁。
        // 游戏 ModManager 只在模组「没有」ModInitializerAttribute 时才自动调用 Harmony.PatchAll；
        // 本模组有 [ModInitializer]，所以那三个【明察】相关补丁原本永远不会生效。
        ApplyHarmonyPatches();

        // 事件必须在这里实例化一次，否则永远不会出现在事件房。
        // 原因：注册发生在 CustomEventModel 的**构造函数**里
        //   （CustomEventModel(autoAdd: true) -> CustomContentDictionary.AddEvent(this)），
        // 而 BaseLib 不会反射实例化事件类，也没有任何地方会 new 它们。
        // 不写这一段，5 个事件就永远不会被注入 SharedCustomEvents。
        RegisterCustomEvents();

        // 注意：卡面【线索】/【灵能】消耗量徽标已移除。
        // 它通过 BaseLib 的 ExtraCardUi.RegisterCreateCardUiElement 挂在每张卡的费用旁，
        // 在卡牌总览（一次渲染全部卡牌）场景下会拖死主线程。
        // 卡面文案本身已写明「推演 X」「灵术 X」，战斗 HUD 也有资源计数，无需额外指示器。
    }

    /// <summary>
    /// 实例化全部自定义事件，触发其构造函数里的注册。
    ///
    /// ⚠️ 这一步**不能省**：<see cref="BaseLib.Abstracts.CustomEventModel"/> 的注册
    /// 写在构造函数（<c>CustomContentDictionary.AddEvent(this)</c>）里，
    /// 而 BaseLib 与游戏都不会反射实例化事件类。
    /// 不实例化的后果：事件类型不进入 <c>SharedCustomEvents</c>，
    /// 于是 <c>ModelDb.AllSharedEvents</c> 拼不进它们，事件房永远不会抽到。
    ///
    /// 五个事件均为「共享事件」（未定义 <c>Acts</c>），注册后会被拼进**每一幕**
    /// 的事件池，由 <c>ActModel.GenerateRooms</c> 打乱后随机抽取，
    /// 因此**不受固定层数限制**；同一局内每个事件只出现一次
    /// （<c>EnsureNextEventIsValid</c> 检查 <c>VisitedEventIds</c>），
    /// 池子耗尽后才允许重复。
    /// </summary>
    private static void RegisterCustomEvents()
    {
        _ = new MyCharacter.MyCharacterCode.Events.LostAndFoundBox();
        _ = new MyCharacter.MyCharacterCode.Events.HeadlessKnightCase();
        _ = new MyCharacter.MyCharacterCode.Events.MidnightDessertStall();
        _ = new MyCharacter.MyCharacterCode.Events.NotaryTypoDocket();
        _ = new MyCharacter.MyCharacterCode.Events.MidnightPawnshop();
    }

    private static void ApplyHarmonyPatches()
    {
        var assembly = typeof(MainFile).Assembly;

        try
        {
            // 逐类容错：单个补丁目标签名不匹配时只记录错误，不影响其余补丁与模组加载。
            BaseLib.Extensions.HarmonyExtensions.TryPatchAll(new Harmony(ModId), assembly);
        }
        catch (Exception ex)
        {
            Logger.Error($"[{ModId}] Harmony patching threw: {ex}");
        }
    }
}
