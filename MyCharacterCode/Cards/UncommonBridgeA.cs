using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #50 双界回响：每当触发「消费互生」时，额外多返还 1 点对应资源，并抽 1 张牌
/// （每回合最多触发 2 (3) 次抽牌）。升级后固有。
/// </summary>
public sealed class DualWorldEcho() : MyCharacterCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Draws", 2)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "双界回响",
            "每当触发消费互生时，额外多返还 1 点对应资源，并抽 1 张牌（每回合最多触发 {Draws:diff()} 次抽牌）。",
            ("flavor", "表世界的钟摆往左晃一下，里世界的风铃就一定往右响两声。")),
        _ => new CardLoc(
            "Dual-World Echo",
            "Whenever mutual consumption triggers, refund 1 extra of that resource and draw 1 card (up to {Draws:diff()} draws per turn).",
            ("flavor", "Swing the pendulum left in this world, and a wind chime rings twice to the right in the other."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await PowerCmd.Apply<DualWorldEchoPower>(
            choiceContext,
            cardPlay.Player.Creature,
            DynamicVars["Draws"].IntValue,
            cardPlay.Player.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Draws"].UpgradeValueBy(1);
        AddKeyword(CardKeyword.Innate);
    }
}

/// <summary>
/// #51 歪打正着：造成 9 (12) 点伤害，随机弃 1 张手牌；自动免费打出该被弃牌。
/// 不可打出的诅咒/状态牌仅弃置。
/// </summary>
public sealed class AccidentalHit() : MyCharacterCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, DamageProps.card)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "歪打正着",
            "造成 {Damage:diff()} 点伤害，随机弃 1 张手牌；自动免费打出该被弃牌（若需指定目标则随机敌方，不可打出的牌仅弃置）。{IfUpgraded:show:改为从手牌中选择 1 张牌弃置并免费打出。|}",
            ("flavor", "“我原本只是想扔手电筒，谁知道把压箱底的除灵大符扔出去了！”")),
        _ => new CardLoc(
            "Accidental Hit",
            "Deal {Damage:diff()} damage. Discard a random card, then auto-play it for free (random enemy if targeted; unplayable cards are only discarded). {IfUpgraded:show:Choose and discard 1 card from your hand to auto-play it for free instead.|}",
            ("flavor", "I only meant to throw the flashlight. The big exorcism talisman went out instead."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target!).Execute(choiceContext);

        CardModel? discarded;
        if (IsUpgraded)
        {
            var hand = cardPlay.Player.PlayerCombatState?.Hand.Cards;
            if (hand is not { Count: > 0 })
            {
                return;
            }

            discarded = (await CardSelectCmd.FromHandForDiscard(
                choiceContext,
                cardPlay.Player,
                new CardSelectorPrefs(CardSelectorPrefs.DiscardSelectionPrompt, 1),
                null,
                this)).FirstOrDefault();

            if (discarded is null)
            {
                return;
            }

            await CardCmd.Discard(choiceContext, discarded);
        }
        else
        {
            // The helper applies random-discard relics and redirects the discard for Detective's Whim.
            discarded = await MyCharacterMechanics.DiscardRandomCardWithResult(choiceContext, cardPlay.Player);
            if (discarded is null)
            {
                return;
            }
        }

        // CardCmd.Discard automatically plays Sly cards; do not play them a second time.
        if (discarded.IsSlyThisTurn || !discarded.CanPlay())
        {
            return;
        }

        var combatState = cardPlay.Card.CombatState;
        if (combatState is null)
        {
            return;
        }

        var living = combatState.Enemies.Where(e => e.IsAlive).ToList();
        var randomTarget = discarded.TargetType == TargetType.AnyEnemy
            ? cardPlay.Player.RunState.Rng.CombatTargets.NextItem(living)
            : null;
        if (discarded.TargetType == TargetType.AnyEnemy && randomTarget is null)
        {
            return;
        }

        // AutoPlay does not spend the card's normal energy cost, unlike TryManualPlay.
        await CardCmd.AutoPlay(choiceContext, discarded, randomTarget);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}
