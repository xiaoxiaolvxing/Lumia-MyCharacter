using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #52 表里交错：造成 9 (12) 点伤害。
/// 若本回合曾进入【明察】，获得 1 (2) 点灵能并立即进入【降灵】；
/// 若当前处于【降灵】，获得 3 (4) 点线索。
/// </summary>
public sealed class InterleavedWorlds() : MyCharacterCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(9, DamageProps.card),
        new DynamicVar("Spirit", 1),
        new DynamicVar("Clue", 3)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "表里交错",
            "造成 {Damage:diff()} 点伤害。若你本回合曾进入明察，获得 {Spirit:diff()} 点灵能并进入降灵；若此后处于降灵，获得 {Clue:diff()} 点线索。",
            ("flavor", "前脚刚用推理拆穿谎言，后脚就拽着灵界锁链把真身拖了出来。")),
        _ => new CardLoc(
            "Interleaved Worlds",
            "Deal {Damage:diff()} damage. If you entered Insight this turn, gain {Spirit:diff()} Spirit and enter Seance. If you are in Seance after this, gain {Clue:diff()} Clue.",
            ("flavor", "Expose the lie, then drag the real body out by its spirit chain."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target!).Execute(choiceContext);

        var state = LumiaCombatState.TryGet(cardPlay.Player);
        var wasInInsight = state?.WasInInsightThisTurn ?? false;

        if (wasInInsight)
        {
            MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);
            await MyCharacterMechanics.EnterSeance(choiceContext, cardPlay.Player, this);
        }

        if (LumiaStance.InSeance(cardPlay.Player))
        {
            await MyCharacterMechanics.GainClue(
                choiceContext,
                cardPlay.Card.CombatState!,
                cardPlay.Player,
                DynamicVars["Clue"].IntValue,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["Spirit"].UpgradeValueBy(1);
        DynamicVars["Clue"].UpgradeValueBy(1);
    }
}

/// <summary>
/// #53 迷糊助手：在你的回合内，每当你弃掉一张牌时，
/// 对随机敌人造成 4 (6) 点伤害并获得 3 (4) 层灵障。
/// </summary>
public sealed class ClumsyAssistant() : MyCharacterCard(1, CardType.Power, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Damage", 4),
        new DynamicVar("Barrier", 3)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "迷糊助手",
            "在你的回合内，每当你弃掉一张牌时，对随机敌人造成 {Damage:diff()} 点伤害并获得 {Barrier:diff()} 层灵障。",
            ("flavor", "只要东西丢得够快，总有几件能砸在坏人脸上。")),
        _ => new CardLoc(
            "Clumsy Assistant",
            "Whenever you discard a card during your turn, deal {Damage:diff()} damage to a random enemy and gain {Barrier:diff()} Spirit Barrier.",
            ("flavor", "Drop things fast enough and a few of them land on the villain's face."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var power = await PowerCmd.Apply<ClumsyAssistantPower>(
            choiceContext,
            cardPlay.Player.Creature,
            1,
            cardPlay.Player.Creature,
            this);
        if (power is not null)
        {
            power.DynamicVars["Damage"].BaseValue = DynamicVars["Damage"].IntValue;
            power.DynamicVars["Barrier"].BaseValue = DynamicVars["Barrier"].IntValue;
        }
    }

    // 说明书：4 (6) 点伤害与 3 (4) 层灵障。
    protected override void OnUpgrade()
    {
        DynamicVars["Damage"].UpgradeValueBy(2);
        DynamicVars["Barrier"].UpgradeValueBy(1);
    }
}

/// <summary>
/// #54 直觉盲猜：观看抽牌堆顶的 3 (4) 张牌，选择 1 张置入手牌，其余弃置；
/// 若被弃置的牌中同时包含攻击牌与技能牌，获得 2 (3) 点线索与 1 (2) 点灵能。
/// </summary>
public sealed class GutGuess() : MyCharacterCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar("Look", 3),
        new DynamicVar("Gain", 2),
        new DynamicVar("SpiritGain", 1)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "直觉盲猜",
            "观看抽牌堆顶的 {Look:diff()} 张牌，选择 1 张置入手牌，其余弃置；若被弃置的牌中同时包含攻击牌与技能牌，获得 {Gain:diff()} 点线索与 {SpiritGain:diff()} 点灵能。",
            ("flavor", "“排除掉所有正确答案之后，剩下的那个不管多离谱，本侦探都选 C！”")),
        _ => new CardLoc(
            "Gut Guess",
            "Look at the top {Look:diff()} cards of your draw pile. Put 1 into your hand and discard the rest. If both an Attack and a Skill were discarded, gain {Gain:diff()} Clue and {SpiritGain:diff()} Spirit.",
            ("flavor", "Eliminate every correct answer and pick C, no matter how absurd."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var draw = cardPlay.Player.PlayerCombatState?.DrawPile;
        if (draw is null || draw.Cards.Count == 0)
        {
            return;
        }

        var look = Math.Min(DynamicVars["Look"].IntValue, draw.Cards.Count);
        var peeked = draw.Cards.Take(look).ToList();
        if (peeked.Count == 0)
        {
            return;
        }

        CardModel? selected;
        if (peeked.Count <= 3)
        {
            selected = await CardSelectCmd.FromChooseACardScreen(choiceContext, peeked, cardPlay.Player, false);
        }
        else
        {
            var prefs = new CardSelectorPrefs(SelectionScreenPrompt, 1)
            {
                Cancelable = false
            };
            selected = (await CardSelectCmd.FromSimpleGrid(choiceContext, peeked, cardPlay.Player, prefs))
                .FirstOrDefault();
        }

        var discarded = peeked.Where(c => !ReferenceEquals(c, selected)).ToList();

        if (discarded.Count > 0)
        {
            await CardCmd.Discard(choiceContext, discarded);
        }

        if (selected is not null)
        {
            await CardPileCmd.Add(selected, PileType.Hand);
        }

        var hasAttack = discarded.Any(c => c.Type == CardType.Attack);
        var hasSkill = discarded.Any(c => c.Type == CardType.Skill);
        if (!hasAttack || !hasSkill)
        {
            return;
        }

        var gain = DynamicVars["Gain"].IntValue;
        await MyCharacterMechanics.GainClue(
            choiceContext,
            cardPlay.Card.CombatState!,
            cardPlay.Player,
            gain,
            this);
        MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["SpiritGain"].IntValue);
    }

    protected override void OnUpgrade()
    {
        DynamicVars["Look"].UpgradeValueBy(1);
        DynamicVars["Gain"].UpgradeValueBy(1);
        DynamicVars["SpiritGain"].UpgradeValueBy(1);
    }
}
