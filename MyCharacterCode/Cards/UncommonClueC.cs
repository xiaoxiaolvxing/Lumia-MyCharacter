using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #33 重现现场：推演 2：选择弃牌堆中 1 张非稀有牌置入手牌，
/// 使其在本回合内费用减少 1 (2) 点。升级后额外：获得 1 点线索。
/// </summary>
public sealed class RecreateScene() : MyCharacterCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Discount", 1)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "重现现场",
            "推演 2：选择弃牌堆中 1 张非稀有牌置入手牌，使其在本回合内费用减少 {Discount:diff()} 点。{IfUpgraded:show:获得 1 点线索。|}",
            ("flavor", "「让我们把时间倒回三分钟前——看清楚我是怎么揍你的！」")),
        _ => new CardLoc(
            "Recreate the Scene",
            "Predict 2: Put a non-Rare card from your discard pile into your hand. It costs {Discount:diff()} less this turn. {IfUpgraded:show:Gain 1 Clue.|}",
            ("flavor", "Let's rewind three minutes. Watch closely how I hit you."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var discard = cardPlay.Player.PlayerCombatState?.DiscardPile;

        if (discard is not null && discard.Cards.Any(c => c.Rarity != CardRarity.Rare))
        {
            await MyCharacterMechanics.TryPredict(
                choiceContext,
                cardPlay,
                2,
                async () =>
                {
                    var picked = (await CardSelectCmd.FromCombatPile(
                        choiceContext,
                        discard,
                        cardPlay.Player,
                        new CardSelectorPrefs(SelectionScreenPrompt, 1),
                        c => c.Rarity != CardRarity.Rare)).FirstOrDefault();

                    if (picked is null)
                    {
                        return;
                    }

                    await CardPileCmd.Add(picked, PileType.Hand);
                    picked.EnergyCost.AddThisTurn(-DynamicVars["Discount"].IntValue, reduceOnly: true);
                });
        }

        if (IsUpgraded)
        {
            await MyCharacterMechanics.GainClue(
                choiceContext,
                cardPlay.Card.CombatState!,
                cardPlay.Player,
                1,
                this);
        }
    }

    protected override void OnUpgrade() => DynamicVars["Discount"].UpgradeValueBy(1);
}

/// <summary>
/// #34 连环质询：造成 4 (6) 点伤害 3 次。
/// 推演 2：每段伤害使目标本回合失去 1 点力量（共 -3 点临时力量）；
/// 若处于【明察】，再额外造成 1 次伤害。
/// </summary>
public sealed class ChainInterrogation() : MyCharacterCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(4, DamageProps.card),
        new DynamicVar("Hits", 3)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "连环质询",
            "造成 {Damage:diff()} 点伤害 {Hits:diff()} 次。推演 2：每段伤害使目标本回合失去 1 点力量（共 -3 点临时力量）；若处于明察，再额外造成 1 次伤害。",
            ("flavor", "连珠炮一样的怪问题砸过去，怪物连自己本来要放什么招都忘了。")),
        _ => new CardLoc(
            "Chain Interrogation",
            "Deal {Damage:diff()} damage {Hits:diff()} times. Predict 2: each hit makes the target lose 1 Strength this turn (-3 temporary Strength). If you are in Insight, deal 1 more hit.",
            ("flavor", "A barrage of odd questions, and the monster forgets what it was about to do."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        var inInsight = LumiaStance.InInsight(cardPlay.Player);

        var hits = DynamicVars["Hits"].IntValue + (inInsight ? 1 : 0);

        // Place all hit and Strength-loss effects inside Predict so Omniscient Deduction duplicates them.
        await MyCharacterMechanics.TryPredict(
            choiceContext,
            cardPlay,
            2,
            async () =>
            {
                var command = await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
                    .FromCard(this, cardPlay)
                    .Targeting(target)
                    .WithHitCount(hits)
                    .Execute(choiceContext);

                // 每段命中使目标失去 1 点力量：按实际命中段数折算一次施加。
                var landed = command.Results.SelectMany(r => r).Count(r => r.Receiver == target);
                if (landed > 0 && target.IsAlive)
                {
                    await PowerCmd.Apply<DarkShacklesPower>(
                        choiceContext,
                        target,
                        landed,
                        cardPlay.Player.Creature,
                        this);
                }
            });
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}
