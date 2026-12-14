using HarmonyLib;
using Godot;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MyCharacter.MyCharacterCode.Character;

namespace MyCharacter.MyCharacterCode.Patches;

/// <summary>
/// 战斗动画转发补丁（自研，独立于 BaseLib CustomAnimationPatch 的处理器缓存机制）。
///
/// 背景：M2 接入 AnimatedSprite2D 后，idle（autoplay）正常，但 attack/hit/die 未触发。
/// BaseLib 的 CustomAnimationPatch 依赖 SpireField 按 NCreature 缓存发现结果，
/// 若首次求值时机不当会缓存 NoAnimation 且永不重查（Item1==null 时不重查）。
/// 本补丁直接在 SetAnimationTrigger 后缀确定性转发，不依赖任何缓存。
///
/// 触发名映射（游戏 TriggerAnim → SetAnimationTrigger 实测调用名）：
///   Attack→attack, Cast→cast(无则跳过), PowerUp→powerup(无则跳过),
///   Hit→hit/hurt, Idle→idle, Dead→die, Revive→revive(无则跳过)。
///
/// 死亡等待：额外 postfix StartDeathAnim 强制等待（die 动画 1.03s @36fps + 余量），
/// 不依赖 BaseLib 的 HasCustomAnimation 判定。
/// </summary>
[HarmonyPatch]
public static class CreatureAnimForwardPatch
{
    /// <summary>死亡动画等待时长（秒），与 SpriteFrames die 动画长度对齐。</summary>
    private const float DeathWaitSeconds = 1.2f;

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCreature), nameof(NCreature.SetAnimationTrigger))]
    public static void ForwardToAnimatedSprite(NCreature __instance, string trigger)
    {
        try
        {
            if (!IsOurAnimatedCharacter(__instance, out var sprite))
            {
                return;
            }

            string[] candidates = trigger switch
            {
                "Hit" => ["hit", "hurt"],
                "Dead" => ["die"],
                _ => [trigger.ToLowerInvariant()],
            };

            foreach (string name in candidates)
            {
                if (sprite.SpriteFrames != null && sprite.SpriteFrames.HasAnimation(name))
                {
                    // BaseLib 已成功播放同一动画时避免重启闪烁
                    if (sprite.Animation == name && sprite.IsPlaying())
                    {
                        return;
                    }
                    sprite.Play(name);
                    GD.Print($"[MyAnim] forwarded SetAnimationTrigger({trigger}) -> {name}");
                    return;
                }
            }
        }
        catch (System.Exception ex)
        {
            GD.PrintErr($"[MyAnim] ForwardToAnimatedSprite failed: {ex.Message}");
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(NCreature), "StartDeathAnim")]
    public static void ForceDeathWait(NCreature __instance, ref float __result)
    {
        try
        {
            if (IsOurAnimatedCharacter(__instance, out _))
            {
                __result = DeathWaitSeconds;
            }
        }
        catch (System.Exception ex)
        {
            GD.PrintErr($"[MyAnim] ForceDeathWait failed: {ex.Message}");
        }
    }

    private static bool IsOurAnimatedCharacter(NCreature creature, out AnimatedSprite2D? sprite)
    {
        sprite = null;
        if (creature?.Visuals == null)
        {
            return false;
        }
        if (creature.Entity?.Player?.Character is not global::MyCharacter.MyCharacterCode.Character.MyCharacter)
        {
            return false;
        }
        sprite = FindAnimatedSprite(creature);
        return sprite is { SpriteFrames: not null };
    }

    private static AnimatedSprite2D? FindAnimatedSprite(Node root)
    {
        if (root is AnimatedSprite2D found)
        {
            return found;
        }
        foreach (Node child in root.GetChildren())
        {
            AnimatedSprite2D? result = FindAnimatedSprite(child);
            if (result != null)
            {
                return result;
            }
        }
        return null;
    }
}
