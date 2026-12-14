using Godot;
using System.Collections.Concurrent;

namespace MyCharacter.MyCharacterCode.Extensions;

//Mostly utilities to get asset paths.
//
//性能注意：这些方法会在卡牌 Reload 的热路径上被反复调用
//（悬停、选卡、预览、每帧布局都会触发 NCard.Reload）。
//ResourceLoader.Exists 是**同步磁盘探测**，在高频调用下会直接拖死主线程，
//表现为「选卡/预览卡死」。因此这里对存在性检查做进程级缓存，
//并且**不再每次失败都写日志**（原实现一次运行刷了 8000+ 行）。
public static class StringExtensions
{
    /// <summary>资源存在性缓存。键是完整 res:// 路径，值是否存在。</summary>
    private static readonly ConcurrentDictionary<string, bool> ExistsCache = new();

    /// <summary>每个缺失路径只警告一次，避免日志风暴。</summary>
    private static readonly ConcurrentDictionary<string, byte> WarnedOnce = new();

    private static bool CachedExists(string path)
    {
        return ExistsCache.GetOrAdd(path, static p => ResourceLoader.Exists(p));
    }

    private static void WarnOnce(string path)
    {
        if (WarnedOnce.TryAdd(path, 0))
        {
            MainFile.Logger.Info("Could not find image path (using placeholder): " + path);
        }
    }

    // ⚠️ res:// 路径必须用 '/' 分隔。Path.Join/Path.Combine 在 Windows 上产生 '\'，
    // Godot 虚拟文件系统按字面匹配，'\' 路径会导致 "Asset not cached"（日志已复现）。

    public static string ImagePath(this string path)
    {
        return $"{MainFile.ResPath}/images/{path}";
    }

    public static string CardImagePath(this string path)
    {
        path = $"{MainFile.ResPath}/images/card_portraits/{path}";
        if (CachedExists(path)) return path;

        WarnOnce(path);
        return $"{MainFile.ResPath}/images/card_portraits/card.png";
    }

    public static string BigCardImagePath(this string path)
    {
        path = $"{MainFile.ResPath}/images/card_portraits/big/{path}";
        if (CachedExists(path)) return path;

        WarnOnce(path);
        return $"{MainFile.ResPath}/images/card_portraits/big/card.png";
    }

    public static string PowerImagePath(this string path)
    {
        path = $"{MainFile.ResPath}/images/powers/{path}";
        if (CachedExists(path)) return path;

        WarnOnce(path);
        return $"{MainFile.ResPath}/images/powers/power.png";
    }

    public static string BigPowerImagePath(this string path)
    {
        path = $"{MainFile.ResPath}/images/powers/big/{path}";
        if (CachedExists(path)) return path;

        WarnOnce(path);
        return $"{MainFile.ResPath}/images/powers/big/power.png";
    }

    public static string RelicImagePath(this string path)
    {
        path = $"{MainFile.ResPath}/images/relics/{path}";
        if (CachedExists(path)) return path;

        WarnOnce(path);
        return $"{MainFile.ResPath}/images/relics/relic.png";
    }

    public static string BigRelicImagePath(this string path)
    {
        path = $"{MainFile.ResPath}/images/relics/big/{path}";
        if (CachedExists(path)) return path;

        WarnOnce(path);
        return $"{MainFile.ResPath}/images/relics/big/relic.png";
    }

    public static string PotionImagePath(this string path)
    {
        path = $"{MainFile.ResPath}/images/potions/{path}";
        if (CachedExists(path)) return path;

        WarnOnce(path);
        return $"{MainFile.ResPath}/images/potions/potion.png";
    }

    public static string PotionOutlineImagePath(this string path)
    {
        path = $"{MainFile.ResPath}/images/potions/{path}";
        if (CachedExists(path)) return path;

        WarnOnce(path);
        return $"{MainFile.ResPath}/images/potions/outline/potion.png";
    }

    public static string CharacterUiPath(this string path)
    {
        return $"{MainFile.ResPath}/images/charui/{path}";
    }
}
