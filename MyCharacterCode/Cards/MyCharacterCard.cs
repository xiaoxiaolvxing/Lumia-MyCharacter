using BaseLib.Abstracts;
using BaseLib.Extensions;
using BaseLib.Utils;
using MyCharacter.MyCharacterCode.Character;
using MyCharacter.MyCharacterCode.Extensions;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// This is the base class for your mod's cards, which is set up to load the card's images from your mod's resources.
/// When creating a card, right click the Cards folder and create a new Custom Card template.
/// This will generate a class that extends this one.
/// You can also just create the class manually; just make sure to inherit from this class.
/// </summary>
[Pool(typeof(MyCharacterCardPool))]
public abstract class MyCharacterCard(int cost, CardType type, CardRarity rarity, TargetType target) :
    CustomCardModel(cost, type, rarity, target)
{
    //Image size:
    //Normal art: 1000x760 (Using 500x380 should also work, it will simply be scaled.)
    //Full art: 606x852
    public override string CustomPortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".BigCardImagePath();

    //Smaller variants of card images for efficiency:
    //Smaller variant of fullart: 250x350
    //Smaller variant of normalart: 250x190

    //Uses card_portraits/card_name.png as image path. These should be smaller images.
    public override string PortraitPath => $"{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();
    public override string BetaPortraitPath => $"beta/{Id.Entry.RemovePrefix().ToLowerInvariant()}.png".CardImagePath();

    /// <summary>
    /// 悬停卡牌时额外显示的说明。
    ///
    /// 【推演】与【灵术】是本职业的自定义关键字，不走原版 <see cref="CardKeyword"/> 枚举，
    /// 因此无法自动生成提示。这里按卡面文案自动检测：描述里出现哪个词，就挂上哪条说明，
    /// 免得逐张卡手写、也避免漏掉。
    ///
    /// 注意：本属性在每次悬停/重载时都会被读取，所以内部只做字符串包含判断，
    /// 不重复做昂贵的富文本格式化（见 <see cref="HasKeyword"/> 的缓存）。
    /// </summary>
    protected override IEnumerable<IHoverTip> ExtraHoverTips
    {
        get
        {
            if (Rarity == CardRarity.Basic)
            {
                yield return LumiaKeywordTips.Beginner;
            }

            if (HasKeyword("推演", "Predict"))
            {
                yield return LumiaKeywordTips.Predict;
            }

            if (HasKeyword("灵术", "Spiritcraft"))
            {
                yield return LumiaKeywordTips.Spiritcraft;
            }

            if (HasKeyword("明察", "Insight"))
            {
                yield return LumiaKeywordTips.Insight;
            }

            if (HasKeyword("降灵", "Seance"))
            {
                yield return LumiaKeywordTips.Seance;
            }
        }
    }

    /// <summary>
    /// 判断卡面描述是否含指定关键字（中/英任一）。
    /// 格式化结果按「模型实例 + 是否升级」缓存，避免每次悬停都重新解析富文本。
    /// </summary>
    private bool HasKeyword(string zh, string en)
    {
        var text = CachedDescription();
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        return text.Contains(zh) || text.Contains(en, StringComparison.OrdinalIgnoreCase);
    }

    private string CachedDescription()
    {
        // 升级会改变描述文本，所以缓存键要带上升级状态。
        if (_cachedDescription is not null && _cachedDescriptionUpgraded == IsUpgraded)
        {
            return _cachedDescription;
        }

        string text;
        try
        {
            // 必须用 GetDescriptionForPile，不能用 Description.GetFormattedText()：
            // 后者是裸 LocString，不注入 CanonicalVars 里的动态变量，
            // 遇到 {Damage:diff()} 会抛 "No source extension could handle the selector"，
            // 导致整张卡的描述渲染失败（卡面显示异常）。
            text = GetDescriptionForPile(PileType.None) ?? string.Empty;
        }
        catch (Exception)
        {
            text = string.Empty;
        }

        _cachedDescription = text;
        _cachedDescriptionUpgraded = IsUpgraded;
        return text;
    }

    private string? _cachedDescription;
    private bool _cachedDescriptionUpgraded;
}
