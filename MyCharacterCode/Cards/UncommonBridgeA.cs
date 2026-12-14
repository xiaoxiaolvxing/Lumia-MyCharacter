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
/// #50 双界回响：每当触发「消费互生」时，额外获得 1 点对应的另一种资源，并抽 1 张牌
/// （每回合最多抽 2 (3) 张）。升级后固有。
/// </summary>
public sealed class DualWorldEcho() : MyCharacterCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Draws", 2)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "双界回响",
            "每当触发消费互生时，额外获得 1 点对应的另一种资源，并抽 1 张牌（每回合最多抽 {Draws:diff()} 张）。{IfUpgraded:show:固有。|}",
            ("flavor", "表世界的钟摆往左晃一下，里世界的风铃就一定往右响两声。")),
        _ => new CardLoc(
            "Dual-World Echo",
            "Whenever mutual consumption triggers, gain 1 extra of the other resource and draw 1 card (up to {Draws:diff()} cards per turn). {IfUpgraded:show:Innate.|}",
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
/// #51 歪打正着：造成 9 (12) 点伤害，随机弃 1 张手牌并免费打出；升级后可选择弃牌。
/// 不可打出的牌仅弃置。
/// </summary>
public sealed class AccidentalHit() : MyCharacterCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, DamageProps.card)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "歪打正着",
            "造成 {Damage:diff()} 点伤害，{IfUpgraded:show:从手牌中选择 1 张牌弃置|随机弃置 1 张手牌}并免费打出它（若它需指定敌人目标，则随机选择存活敌人；不可打出的牌仅弃置）。",
            ("flavor", "“我原本只是想扔手电筒，谁知道把压箱底的除灵大符扔出去了！”")),
        _ => new CardLoc(
            "Accidental Hit",
            "Deal {Damage:diff()} damage. {IfUpgraded:show:Choose a card from your hand to discard|Discard a random card} and auto-play it for free (if it requires an enemy target, choose a random living enemy; unplayable cards are only discarded).",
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
