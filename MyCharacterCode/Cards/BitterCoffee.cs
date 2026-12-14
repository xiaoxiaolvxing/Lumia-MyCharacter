using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #24 苦咖啡提神：获得 6 (8) 点格挡；
/// 下回合开始时获得 1 点能量、多抽 0 (1) 张牌并获得 1 (2) 点【线索】。
/// 三个延迟数值都塞进 <see cref="BitterCoffeePower"/>：Amount 记线索，Draw 记抽牌数。
/// </summary>
public sealed class BitterCoffee() : MyCharacterCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new BlockVar(6, ValueProp.Move),
        new DynamicVar("Draw", 0),
        new DynamicVar("Clue", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "苦咖啡提神",
            "获得 {Block:diff()} 点格挡；下回合开始时获得 1 点能量{IfUpgraded:show:、多抽 1 张牌|}并获得 {Clue:diff()} 点线索。",
            ("flavor", "加了五块方糖还是苦得她吐舌头，但至少眼皮不再打架了。")),
        _ => new CardLoc(
            "Bitter Coffee",
            "Gain {Block:diff()} Block. At the start of your next turn, gain 1 Energy{IfUpgraded:show:, draw 1 card|} and gain {Clue:diff()} Clue.",
            ("flavor", "Five sugar cubes and it still makes her gag. At least her eyelids stopped fighting."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await CreatureCmd.GainBlock(cardPlay.Player.Creature, DynamicVars.Block, cardPlay);

        var power = await PowerCmd.Apply<BitterCoffeePower>(
            choiceContext,
            cardPlay.Player.Creature,
            DynamicVars["Clue"].IntValue,
            cardPlay.Player.Creature,
            this);

        // Power.Apply 可能返回已有叠层对象；将本次抽牌增量加到累计值上。
        if (power is not null)
        {
            power.DynamicVars["Draw"].BaseValue += DynamicVars["Draw"].IntValue;
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["Draw"].UpgradeValueBy(1);
        DynamicVars["Clue"].UpgradeValueBy(1);
    }
}
