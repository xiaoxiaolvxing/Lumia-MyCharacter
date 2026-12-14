using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;
using MyCharacter.MyCharacterCode.Powers;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #37 通宵档案：每回合开始时获得 1 点线索；
/// 每当你进入【明察】时，获得 4 (7) 点格挡并抽 0 (1) 张牌。
/// 数值写进 <see cref="CaseFilesPower"/> 实例的动态变量。
/// </summary>
public sealed class OvernightFiles() : MyCharacterCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(4, (ValueProp)0),
        new CardsVar(0)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "通宵档案",
            "每回合开始时，获得 1 点线索；每当你进入明察时，获得 {Block:diff()} 点格挡并抽 {Cards:diff()} 张牌。",
            ("flavor", "桌上堆满没喝完的甜牛奶和泛黄卷宗，露弥娅决定再坚持查最后五分钟。")),
        _ => new CardLoc(
            "Overnight Files",
            "At the start of each turn, gain 1 Clue. Whenever you enter Insight, gain {Block:diff()} Block and draw {Cards:diff()} cards.",
            ("flavor", "Sweet milk and yellowed case files cover the desk. Lumia decides to work just five more minutes."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<CaseFilesPower>(
            choiceContext,
            cardPlay.Player.Creature,
            1,
            cardPlay.Player.Creature,
            this);

        if (power is not null)
        {
            // 能力牌自身只有「进入明察」的固定文案，数值随本卡的升级状态走。
            power.DynamicVars["Block"].BaseValue = DynamicVars.Block.IntValue;
            power.DynamicVars["Draw"].BaseValue = DynamicVars.Cards.IntValue;
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
