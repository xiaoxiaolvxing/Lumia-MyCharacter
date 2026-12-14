using BaseLib.Abstracts;
using BaseLib.Utils;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MyCharacter.MyCharacterCode.Extensions;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #21 灵光一闪：抽 1 (2) 张牌，选择获得 1 (2) 点【线索】或 1 (2) 点【灵能】。
/// 两个选项各用一张 Token 牌呈现，选择后按 Token 上的数值发放。
/// </summary>
public sealed class BrightIdea() : MyCharacterCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new CardsVar(1),
        new DynamicVar("Clue", 1),
        new DynamicVar("Spirit", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "灵光一闪",
            "抽 {Cards:diff()} 张牌。选择获得 {Clue:diff()} 点线索或 {Spirit:diff()} 点灵能。",
            ("flavor", "“等等！我刚想到了一个绝妙的……呃，我想想刚才想到啥来着？”")),
        _ => new CardLoc(
            "Bright Idea",
            "Draw {Cards:diff()} cards. Choose to gain {Clue:diff()} Clue or {Spirit:diff()} Spirit.",
            ("flavor", "\"Wait! I just thought of something brilliant... What was it again?\""))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, cardPlay.Player, false);

        var clueOption = BrightIdeaClueOption.Create(cardPlay.Player, IsUpgraded);
        var spiritOption = BrightIdeaSpiritOption.Create(cardPlay.Player, IsUpgraded);
        var selectedOption = await CardSelectCmd.FromChooseACardScreen(
            choiceContext,
            [clueOption, spiritOption],
            cardPlay.Player,
            false);

        switch (selectedOption)
        {
            case BrightIdeaClueOption:
                await MyCharacterMechanics.GainClue(
                    choiceContext,
                    cardPlay.Card.CombatState!,
                    cardPlay.Player,
                    clueOption.GrantAmount,
                    this);
                break;
            case BrightIdeaSpiritOption:
                MyCharacterMechanics.GainSpirit(cardPlay.Player, spiritOption.GrantAmount);
                break;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
        DynamicVars["Clue"].UpgradeValueBy(1);
        DynamicVars["Spirit"].UpgradeValueBy(1);
    }
}

[Pool(typeof(MyCharacter.MyCharacterCode.Character.MyCharacterCardPool))]
public sealed class BrightIdeaClueOption() : CustomCardModel(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    // AARTPORTRAIT option screen portrait
    public override string? CustomPortraitPath =>
        "card_portraits/bright_idea_clue_option.png".ImagePath();

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Amount", 1)];

    public int GrantAmount => DynamicVars["Amount"].IntValue;

    /// <summary>
    /// 创建用于选择界面的 Token。
    ///
    /// ⚠️ 必须经 <c>RunState.CreateCard</c> 创建并绑定 <paramref name="owner"/>，
    /// **不能**用 <c>ModelDb.Card&lt;T&gt;().ToMutable()</c>：
    /// 后者 Owner 为 null，而 <c>NChooseACardSelectionScreen._Ready()</c> 会执行
    /// <c>_combatPiles.Initialize(_cards.First().Owner)</c>，
    /// null Owner 会让 <c>PileTypeExtensions.GetPile</c> 抛
    /// <c>ArgumentNullException("player")</c>，选择界面直接崩溃、永不返回。
    /// </summary>
    public static BrightIdeaClueOption Create(Player owner, bool upgraded)
    {
        var option = owner.RunState.CreateCard<BrightIdeaClueOption>(owner);
        if (upgraded)
        {
            option.DynamicVars["Amount"].UpgradeValueBy(1);
        }

        return option;
    }

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc("线索", "获得 {Amount} 点线索。"),
        _ => new CardLoc("Clue", "Gain {Amount} Clue.")
    };
}

[Pool(typeof(MyCharacter.MyCharacterCode.Character.MyCharacterCardPool))]
public sealed class BrightIdeaSpiritOption() : CustomCardModel(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    // AARTPORTRAIT option screen portrait
    public override string? CustomPortraitPath =>
        "card_portraits/bright_idea_spirit_option.png".ImagePath();

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Amount", 1)];

    public int GrantAmount => DynamicVars["Amount"].IntValue;

    /// <summary>同 <see cref="BrightIdeaClueOption.Create"/>：必须绑定 Owner。</summary>
    public static BrightIdeaSpiritOption Create(Player owner, bool upgraded)
    {
        var option = owner.RunState.CreateCard<BrightIdeaSpiritOption>(owner);
        if (upgraded)
        {
            option.DynamicVars["Amount"].UpgradeValueBy(1);
        }

        return option;
    }

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc("灵能", "获得 {Amount} 点灵能。"),
        _ => new CardLoc("Spirit", "Gain {Amount} Spirit.")
    };
}
