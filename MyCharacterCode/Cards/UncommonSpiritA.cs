using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Resources;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #41 幽界借道：消耗 3 点灵能：进入【降灵】，并抽 1 (2) 张牌。
/// 消耗灵能通过卡牌 cost 结算（与《降灵敕令》同款写法）。
/// </summary>
public sealed class SpiritRealmDetour : MyCharacterCard, IStanceSwitcherCard
{
    public SpiritRealmDetour() : base(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
    {
        CustomResources<SpiritResource>.SetCanonicalCost(this, 3);
    }

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "幽界借道",
            "消耗 3 点灵能：进入降灵，并抽 {Cards:diff()} 张牌。{IfUpgraded:show:本回合获得 1 点能量。|}",
            ("flavor", "往旁边迈半步钻进灵界夹缝，不仅能抄近道，还能顺手抓两只帮手出来。")),
        _ => new CardLoc(
            "Spirit Realm Detour",
            "Spend 3 Spirit: Enter Seance and draw {Cards:diff()} cards. {IfUpgraded:show:Gain 1 Energy this turn.|}",
            ("flavor", "Half a step sideways into the spirit realm. A shortcut, and two helpers along the way."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (CustomResources<SpiritResource>.WasSpent(cardPlay))
        {
            // 灵能费用由卡牌 cost 结算，绕过了 SpendSpirit，需在此补一次消费互生（规范 2.2）。
            await MyCharacterMechanics.ApplyCardCostMutualConsumption(
                choiceContext,
                cardPlay.Card.CombatState!,
                cardPlay.Player,
                CustomResources<SpiritResource>.AmountSpent(cardPlay),
                isClue: false,
                this);

            await MyCharacterMechanics.EnterSeance(choiceContext, cardPlay.Player, this);
        }

        await CardPileCmd.Draw(choiceContext, DynamicVars.Cards.BaseValue, cardPlay.Player, false);
        if (IsUpgraded)
        {
            await PlayerCmd.GainEnergy(1, cardPlay.Player);
        }
    }

    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>
/// #42 附灵连斩：造成 5 (7) 点伤害 2 次。
/// 灵术 3：再攻击 1 次，且本次攻击的每一段伤害命中后均施加 3 (4) 层灵祟。
/// </summary>
public sealed class SpiritLinkedSlashes() : MyCharacterCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5, DamageProps.card),
        new DynamicVar("Hits", 2),
        new DynamicVar("Haunting", 3),
        // 卡面显示灵术段每段灵祟缩放值（降灵中 ×1.5）。
        new SpiritcraftScaledVar("ScaledHaunting", "Haunting",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card, 3))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "附灵连斩",
            "造成 {Damage:diff()} 点伤害 {Hits:diff()} 次。灵术 3：再攻击 1 次，且本次攻击的每一段伤害命中后均施加 {ScaledHaunting:diff()} 层灵祟。",
            ("flavor", "一刀是露弥娅砍的，第二刀和第三刀是她身后笑嘻嘻的小念灵补的。")),
        _ => new CardLoc(
            "Spirit-Linked Slashes",
            "Deal {Damage:diff()} damage {Hits:diff()} times. Spiritcraft 3: Attack once more, applying {ScaledHaunting:diff()} Haunting on each hit of that attack.",
            ("flavor", "The first cut is Lumia's. The second and third come from the grinning little ghost behind her."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;

        // 【灵术】必须在**造成伤害之前**判定：
        // 规范要求「灵术触发后，本次攻击的每一段都附加效果」，
        // 若把它放在伤害循环之后，就只有额外那一段能吃到加成（曾如此，属 bug）。
        // 判定本身只是扣灵能 + 置倍率，不会造成伤害，提前调用是安全的。
        var spiritcraftMultiplier = 1m;
        var spiritcraftActive = await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            () => Task.CompletedTask,
            onSuccess: multiplier => spiritcraftMultiplier = multiplier);

        await Attack(target, DynamicVars["Hits"].IntValue, scaleDamage: false);

        if (spiritcraftActive)
        {
            // 「再攻击 1 次」属于【灵术】段，但伤害不吃倍率
            //（倍率只作用于灵障/灵祟获得量），数值与基础段相同。
            await Attack(target, 1, scaleDamage: false);
        }

        async Task Attack(Creature enemy, int count, bool scaleDamage)
        {
            var damage = DynamicVars.Damage.IntValue;

            var command = await DamageCmd.Attack(damage)
                .FromCard(this, cardPlay)
                .Targeting(enemy)
                .WithHitCount(count)
                .Execute(choiceContext);

            if (!spiritcraftActive || !enemy.IsAlive)
            {
                return;
            }

            // 规范 #42：「本次攻击的每一段伤害命中后均施加」——
            // 以实际命中段数折算总层数（基础段与灵术追加段都吃加成）。
            var landed = command.Results.SelectMany(r => r).Count(r => r.Receiver == enemy);
            if (landed <= 0)
            {
                return;
            }

            await MyCharacterMechanics.ApplyHaunting(
                choiceContext,
                enemy,
                landed * MyCharacterMechanics.ScaleSpiritcraft(cardPlay.Player, DynamicVars["Haunting"].IntValue, spiritcraftMultiplier),
                cardPlay.Player.Creature,
                this);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Haunting"].UpgradeValueBy(1);
    }
}
