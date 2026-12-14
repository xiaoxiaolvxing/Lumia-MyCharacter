using BaseLib.Abstracts;
using BaseLib.Utils.NodeFactories;
using MyCharacter.MyCharacterCode.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;
using MyCharacter.MyCharacterCode.Cards;
using MyCharacter.MyCharacterCode.Relics;
using MegaCrit.Sts2.Core.Localization;

namespace MyCharacter.MyCharacterCode.Character;

public class MyCharacter : PlaceholderCharacterModel
{
    public const string CharacterId = "MyCharacter";
    
    public static readonly Color Color = new("8ec8d4");

    public override Color NameColor => Color;
    public override CharacterGender Gender => CharacterGender.Neutral;
    public override int StartingHp => 70;

    /// <summary>
    /// 占位资源所用的原版角色。
    /// 未覆盖时默认 "ironclad"（铁甲战士）——战斗立绘/音效/动画全是男性。
    /// 改用 "silent"（静默猎手，女性）可让全部未覆盖的占位资源立刻变成女性角色。
    /// 这是**过渡占位**，后续做专属立绘时改为自己的 creature_visuals。
    /// 只影响占位资源来源，不影响任何机制与数值。
    /// </summary>
    public override string PlaceholderID => "silent";
    
    public override IEnumerable<CardModel> StartingDeck => [
        ModelDb.Card<CaneStrike>(),
        ModelDb.Card<CaneStrike>(),
        ModelDb.Card<CaneStrike>(),
        ModelDb.Card<CaneStrike>(),
        ModelDb.Card<CoatCover>(),
        ModelDb.Card<CoatCover>(),
        ModelDb.Card<CoatCover>(),
        ModelDb.Card<SceneSketch>(),
        ModelDb.Card<CarelessPursuit>(),
        ModelDb.Card<SummoningEdict>()
    ];

    public override IReadOnlyList<RelicModel> StartingRelics =>
    [
        ModelDb.Relic<DoubleFacedWatch>()
    ];
    
    public override CardPoolModel CardPool => ModelDb.CardPool<MyCharacterCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<MyCharacterRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<MyCharacterPotionPool>();

    /*  PlaceholderCharacterModel will utilize placeholder basegame assets for most of your character assets until you
        override all the other methods that define those assets. 
        These are just some of the simplest assets, given some placeholders to differentiate your character with. 
        You don't have to, but you're suggested to rename these images. */
    public override Control CustomIcon
    {
        get
        {
            var icon = NodeFactory<Control>.CreateFromResource(CustomIconTexturePath);
            icon.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            return icon;
        }
    }
    public override string CustomIconTexturePath => "character_icon_char_name.png".CharacterUiPath();
    public override string CustomCharacterSelectIconPath => "char_select_char_name.png".CharacterUiPath();
    public override string CustomCharacterSelectLockedIconPath => "char_select_char_name_locked.png".CharacterUiPath();
    public override string CustomMapMarkerPath => "map_marker_char_name.png".CharacterUiPath();

    /// <summary>
    /// 顶栏头像描边（角色小轮廓）。不覆盖时 BaseLib 按 PlaceholderID(=silent) 拼
    /// res://images/ui/top_panel/character_icon_silent_outline.png，显示的是静默猎手的轮廓。
    /// 这里显式指向 mod 自己的 charui 资源（已随 PCK 发布，见 docs/ASSETS.md）。
    /// </summary>
    public override string? CustomIconOutlineTexturePath =>
        "character_icon_char_name_outline.png".CharacterUiPath();

    /// <summary>
    /// 猜拳/READY 手势（多人模式 UI）。素材文件名按 BaseLib 约定为
    /// multiplayer_hand_mycharacter-my_character_*.png 且已随 PCK 发布，
    /// 但 BaseLib 默认按 PlaceholderID(=silent) 拼原版路径，永远不会命中这些文件，
    /// 因此必须显式覆盖 4 个属性指向 mod 包内路径。
    /// </summary>
    public override string CustomArmPointingTexturePath =>
        $"{MainFile.ResPath}/images/ui/hands/multiplayer_hand_mycharacter-my_character_point.png";
    public override string CustomArmRockTexturePath =>
        $"{MainFile.ResPath}/images/ui/hands/multiplayer_hand_mycharacter-my_character_rock.png";
    public override string CustomArmPaperTexturePath =>
        $"{MainFile.ResPath}/images/ui/hands/multiplayer_hand_mycharacter-my_character_paper.png";
    public override string CustomArmScissorsTexturePath =>
        $"{MainFile.ResPath}/images/ui/hands/multiplayer_hand_mycharacter-my_character_scissors.png";

    /// <summary>
    /// 选人界面动态背景（视频）。
    /// BaseLib 约定：不 override 时会找 res://scenes/screens/char_select/char_select_bg_类名.tscn；
    /// 我们把场景放在 mod 自己的资源目录下并在此显式指定路径。
    /// 场景根节点是全屏 Control + VideoStreamPlayer（Theora .ogv，8 秒无缝循环，无音轨）。
    /// </summary>
    public override string CustomCharacterSelectBg =>
        $"{MainFile.ResPath}/scenes/char_select_bg_mycharacter.tscn";

    /// <summary>
    /// 静态篝火休息立绘。BaseLib 会将 Sprite2D 根节点场景转换为 NRestSiteCharacter。
    /// </summary>
    public override string CustomRestSiteAnimPath =>
        $"{MainFile.ResPath}/scenes/rest_site_lumia.tscn";

    /// <summary>
    /// 静态商店角色立绘。BaseLib 将 Node2D 根场景转换为 NMerchantCharacter，内部用 Sprite2D 显示角色。
    /// </summary>
    public override string CustomMerchantAnimPath =>
        $"{MainFile.ResPath}/scenes/merchant_lumia.tscn";

    /// <summary>
    /// 自定义能量球计数器。BaseLib NEnergyCounterFactory 自动转换为 NEnergyCounter：
    /// 场景提供 %Layers（怀表玻璃主盘）与 %RotationLayers（黄铜刻度旋转环），中心留空给数字 Label。
    /// </summary>
    public override string? CustomEnergyCounterPath =>
        $"{MainFile.ResPath}/scenes/combat/energy_counter_mycharacter.tscn";

    /// <summary>
    /// Static combat portrait using the game creature-visuals node contract.
    /// Visuals 为 AnimatedSprite2D（SpriteFrames：idle/attack/hit/die），
    /// BaseLib CustomAnimationPatch 会把 SetAnimationTrigger 转发到它。
    /// </summary>
    public override string? CustomVisualPath =>
        $"{MainFile.ResPath}/scenes/creature_visuals/mycharacter.tscn";

    /// <summary>
    /// 死亡动画等待时长。BaseLib StartDeathAnim postfix：存在自定义动画源时，
    /// 播完 die（1.03s @36fps）后等待此时间再收尸，上限 5 秒。略大于动画时长防截断。
    /// </summary>
    public override float DeathAnimTime => 1.2f;

    /// <summary>
    /// 多人模式"催促队友"（EndTurnPing）的气泡对话。
    /// 原版 FlavorSynchronizer 按 characters/&lt;角色ID&gt;.banter.alive|dead.endTurnPing 取词，
    /// 气泡弹在【催促者自己】头上（按催促键的人喊话，队友看到）：
    /// 存活时按键说 alive 版，已阵亡时按键说 dead 版。
    /// BaseLib ModelLocPatch 会把本列表以 "MyCharacter.&lt;键&gt;" 注入 characters 表。
    /// </summary>
    public override List<(string, string)>? Localization => LocManager.Instance.Language switch
    {
        "zhs" => new List<(string, string)>
        {
            ("banter.alive.endTurnPing", "线索可不等人！"),
            ("banter.dead.endTurnPing", "遗言是：快出牌！"),
        },
        _ => new List<(string, string)>
        {
            ("banter.alive.endTurnPing", "The clues won't wait!"),
            ("banter.dead.endTurnPing", "My dying words: play faster!"),
        }
    };
}
