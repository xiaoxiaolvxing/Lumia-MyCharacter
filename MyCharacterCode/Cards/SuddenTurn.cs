using BaseLib.Abstracts;
using BaseLib.Utils;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using MyCharacter.MyCharacterCode.Extensions;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #25 急转直下：造成 8 (11) 点伤害；选择将至多 2 (3) 点【线索】转化为等量【灵能】，
/// 或将至多 2 (3) 点【灵能】转化为等量【线索】（转化不触发消费互生）。
/// 升级后额外：获得 1 点转化后对应的资源。
/// </summary>
public sealed class SuddenTurn() : MyCharacterCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(8, DamageProps.card),
        new DynamicVar("Convert", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "急转直下",
            "造成 {Damage:diff()} 点伤害；选择将至多 {Convert:diff()} 点线索转化为等量灵能，或将至多 {Convert:diff()} 点灵能转化为等量线索（转换本身不触发消费互生；获得线索仍可触发明察）。{IfUpgraded:show:此外，获得 1 点转化后对应的资源。|}",
            ("flavor", "查着查着发现凶手根本不是活人，侦探手册瞬间翻到了背面的《除灵篇》。")),
        _ => new CardLoc(
            "Sudden Turn",
            "Deal {Damage:diff()} damage. Convert up to {Convert:diff()} Clue into the same amount of Spirit, or up to {Convert:diff()} Spirit into the same amount of Clue. Conversion itself does not trigger mutual consumption, but gaining Clue can still trigger Insight. {IfUpgraded:show:Also gain 1 of the converted resource.|}",
            ("flavor", "The culprit is not alive. Flip the detective manual to the exorcism chapter."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target!).Execute(choiceContext);

        var clue = MyCharacterMechanics.ClueAmount(cardPlay.Player);
        var spirit = MyCharacterMechanics.SpiritAmount(cardPlay.Player);
        var cap = DynamicVars["Convert"].IntValue;

        // 两边都换不了就不弹选择界面，避免空选项导致软锁。
        var canClueToSpirit = clue > 0;
        var canSpiritToClue = spirit > 0;
        if (!canClueToSpirit && !canSpiritToClue)
        {
            return;
        }

        var options = new List<CardModel>();
        if (canClueToSpirit)
        {
            options.Add(SuddenTurnClueOption.Create(cardPlay.Player, cap, clue));
        }

        if (canSpiritToClue)
        {
            options.Add(SuddenTurnSpiritOption.Create(cardPlay.Player, cap, spirit));
        }

        // 强制二选一（不可取消）：转化 1:1 等价且升级还 +1，取消只会让卡牌白打。
        var selected = await CardSelectCmd.FromChooseACardScreen(choiceContext, options, cardPlay.Player, false);
        if (selected is null)
        {
            return;
        }

        switch (selected)
        {
            case SuddenTurnClueOption:
            {
                var amount = Math.Min(cap, clue);
                MyCharacterMechanics.Clue(cardPlay.Player)!.ModifyAmount(-amount);
                MyCharacterMechanics.GainSpirit(cardPlay.Player, amount);

                // 升级后额外：获得 1 点转化后对应的资源（这里是灵能）。
                if (IsUpgraded)
                {
                    MyCharacterMechanics.GainSpirit(cardPlay.Player, 1);
                }

                break;
            }
            case SuddenTurnSpiritOption:
            {
                var amount = Math.Min(cap, spirit);
                MyCharacterMechanics.Spirit(cardPlay.Player)!.ModifyAmount(-amount);
                await MyCharacterMechanics.GainClue(
                    choiceContext,
                    cardPlay.Card.CombatState!,
                    cardPlay.Player,
                    amount,
                    this);

                // 升级后额外：获得 1 点转化后对应的资源（这里是线索）。
                if (IsUpgraded)
                {
                    await MyCharacterMechanics.GainClue(
                        choiceContext,
                        cardPlay.Card.CombatState!,
                        cardPlay.Player,
                        1,
                        this);
                }

                break;
            }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Convert"].UpgradeValueBy(1);
    }
}

/// <summary>《急转直下》选项：线索 → 灵能。</summary>
[Pool(typeof(MyCharacter.MyCharacterCode.Character.MyCharacterCardPool))]
public sealed class SuddenTurnClueOption() : CustomCardModel(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    // AARTPORTRAIT option screen portrait
    public override string? CustomPortraitPath =>
        "card_portraits/sudden_turn_clue_option.png".ImagePath();

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Amount", 2)];

    /// <summary>
    /// 创建用于选择界面的 Token。
    ///
    /// ⚠️ 必须经 <c>RunState.CreateCard</c> 绑定 <paramref name="owner"/>，
    /// **不能**用 <c>ModelDb.Card&lt;T&gt;().ToMutable()</c>：Owner 为 null 时
    /// <c>NChooseACardSelectionScreen._Ready()</c> 的
    /// <c>_combatPiles.Initialize(_cards.First().Owner)</c> 会抛
    /// <c>ArgumentNullException("player")</c>，界面崩溃且永不返回。
    /// </summary>
    public static SuddenTurnClueOption Create(Player owner, int cap, int available)
    {
        var option = owner.RunState.CreateCard<SuddenTurnClueOption>(owner);
        option.DynamicVars["Amount"].BaseValue = Math.Min(cap, available);
        return option;
    }

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc("线索 → 灵能", "将 {Amount} 点线索转化为等量灵能。"),
        _ => new CardLoc("Clue to Spirit", "Convert {Amount} Clue into Spirit.")
    };
}

/// <summary>《急转直下》选项：灵能 → 线索。</summary>
[Pool(typeof(MyCharacter.MyCharacterCode.Character.MyCharacterCardPool))]
public sealed class SuddenTurnSpiritOption() : CustomCardModel(0, CardType.Skill, CardRarity.Token, TargetType.Self)
{
    // AARTPORTRAIT option screen portrait
    public override string? CustomPortraitPath =>
        "card_portraits/sudden_turn_spirit_option.png".ImagePath();

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Amount", 2)];

    /// <summary>同 <see cref="SuddenTurnClueOption.Create"/>：必须绑定 Owner。</summary>
    public static SuddenTurnSpiritOption Create(Player owner, int cap, int available)
    {
        var option = owner.RunState.CreateCard<SuddenTurnSpiritOption>(owner);
        option.DynamicVars["Amount"].BaseValue = Math.Min(cap, available);
        return option;
    }

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc("灵能 → 线索", "将 {Amount} 点灵能转化为等量线索。"),
        _ => new CardLoc("Spirit to Clue", "Convert {Amount} Spirit into Clue.")
    };
}
