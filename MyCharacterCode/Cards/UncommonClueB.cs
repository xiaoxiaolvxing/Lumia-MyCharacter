using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #31 顺藤摸瓜：造成 7 (10) 点伤害；按打出前线索数量，每有 2 点额外抽 1 张牌并获得 1 点线索
/// （最多触发 2 (3) 次）。
/// </summary>
public sealed class FollowTheThread() : MyCharacterCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(7, DamageProps.card),
        new DynamicVar("Times", 2)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "顺藤摸瓜",
            "造成 {Damage:diff()} 点伤害；打出本牌前每有 2 点线索，额外抽 1 张牌并获得 1 点线索（最多 {Times:diff()} 次）。",
            ("flavor", "拔起一根线头，居然把整座地牢的机关暗线全拽出来了。")),
        _ => new CardLoc(
            "Follow the Thread",
            "Deal {Damage:diff()} damage. For each 2 Clue you had before playing this, draw 1 card and gain 1 Clue (up to {Times:diff()} times).",
            ("flavor", "Pull one loose thread and the whole dungeon's wiring comes out with it."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        // 触发次数按「打出时」的线索快照计算，后续获得的线索不再增加次数。
        var clueAtPlay = MyCharacterMechanics.ClueAmount(cardPlay.Player);

        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target!).Execute(choiceContext);

        var times = Math.Min(DynamicVars["Times"].IntValue, clueAtPlay / 2);
        for (var i = 0; i < times; i++)
        {
            await CardPileCmd.Draw(choiceContext, 1, cardPlay.Player, false);
            await MyCharacterMechanics.GainClue(
                choiceContext,
                cardPlay.Card.CombatState!,
                cardPlay.Player,
                1,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Times"].UpgradeValueBy(1);
    }
}

/// <summary>
/// #32 破绽洞悉：获得 2 (3) 点线索，给予目标 1 (2) 层易伤与 1 层虚弱。
/// 若本次获得线索触发了自动进入【明察】，额外抽 2 张牌。
/// </summary>
public sealed class FlawInsight() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Clue", 2),
        new DynamicVar("Vulnerable", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "破绽洞悉",
            "获得 {Clue:diff()} 点线索，给予目标 {Vulnerable:diff()} 层易伤与 1 层虚弱。若本次获得的线索使你自动进入明察，额外抽 2 张牌。",
            ("flavor", "当怀表指针咔哒一声对齐时，敌人盔甲上的裂缝在她眼里亮得像灯塔。")),
        _ => new CardLoc(
            "Flaw Insight",
            "Gain {Clue:diff()} Clue. Apply {Vulnerable:diff()} Vulnerable and 1 Weak to the target. If gaining this Clue triggers an automatic entry into Insight, draw 2 cards.",
            ("flavor", "When the watch hands click into place, every crack in the enemy's armor glows like a lighthouse."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var wasInInsight = LumiaStance.InInsight(cardPlay.Player);
        var target = cardPlay.Target!;

        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            DynamicVars["Clue"].IntValue,
            this);

        await PowerCmd.Apply<VulnerablePower>(
            choiceContext,
            target,
            DynamicVars["Vulnerable"].IntValue,
            cardPlay.Player.Creature,
            this);

        await PowerCmd.Apply<WeakPower>(
            choiceContext,
            target,
            1,
            cardPlay.Player.Creature,
            this);

        // 只有「本次获得线索」把玩家从非明察推进明察，才额外抽 2 张。
        if (!wasInInsight && LumiaStance.InInsight(cardPlay.Player))
        {
            await CardPileCmd.Draw(choiceContext, 2, cardPlay.Player, false);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Clue"].UpgradeValueBy(1);
        DynamicVars["Vulnerable"].UpgradeValueBy(1);
    }
}
