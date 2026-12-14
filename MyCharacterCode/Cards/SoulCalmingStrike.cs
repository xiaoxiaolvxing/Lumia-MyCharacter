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
/// #19 镇魂拍击：造成 12 (16) 点伤害。
/// 灵术 3：将目标身上的【灵祟】层数增加 50%（【降灵】中为 75%，向上取整，至多增加 8 (12) 层）。
/// 增加量按灵术结算时目标身上的灵祟计算；上限不受【降灵】倍率影响。
/// 首段攻击击杀目标或目标没有【灵祟】时，不判定、也不扣灵能。
/// </summary>
public sealed class SoulCalmingStrike() : MyCharacterCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(12, DamageProps.card),
        new DynamicVar("Cap", 8)
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "镇魂拍击",
            "造成 {Damage:diff()} 点伤害。灵术 3：将目标身上的灵祟层数增加 50%（降灵中为 75%，向上取整，至多增加 {Cap:diff()} 层；上限不受降灵倍率影响）。若目标在攻击后已死亡或没有灵祟，则不触发灵术、不消耗灵能。",
            ("flavor", "一巴掌把胡闹的灵体拍回墙里，顺便把溢出来的灵气收进怀表。")),
        _ => new CardLoc(
            "Soul-Calming Strike",
            "Deal {Damage:diff()} damage. Spiritcraft 3: Increase the target's Haunting by 50% (75% in Seance, rounded up, up to {Cap:diff()} stacks; the cap is not scaled). If the target dies to the attack or has no Haunting, Spiritcraft does not trigger and costs no Spirit.",
            ("flavor", "A slap sends the rowdy spirit back into the wall, and the spillover goes into the watch."))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target).Execute(choiceContext);

        // 首段攻击击杀目标或目标没有【灵祟】时，增加量为 0，不判定灵术也不扣灵能。
        var haunting = target.GetPower<HauntingPower>()?.Amount ?? 0;
        if (!target.IsAlive || haunting <= 0)
        {
            return;
        }

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            async () =>
            {
                // 规范 #19：「将目标身上的【灵祟】层数增加 50%（向上取整，至多增加 8 (12) 层）」。
                //
                // 倍率口径（对照 #43《魂障叠甲》）：
                //   #43 的规范**显式**写了「受【降灵】倍率加成时同步放大百分比与上限」；
                //   #19 没有这句话，所以只有「50% 这个灵术数值」随倍率放大（→75%），
                //   **上限保持 8 (12)**，不参与缩放。
                var percent = 50m * MyCharacterMechanics.SpiritcraftMultiplier(cardPlay.Player);
                var cap = DynamicVars["Cap"].IntValue;
                var increase = (int)Math.Min(Math.Ceiling(haunting * percent / 100m), cap);
                if (increase > 0)
                {
                    await MyCharacterMechanics.ApplyHaunting(
                        choiceContext,
                        target,
                        increase,
                        cardPlay.Player.Creature,
                        this);
                }
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(4);
        DynamicVars["Cap"].UpgradeValueBy(4);
    }
}
