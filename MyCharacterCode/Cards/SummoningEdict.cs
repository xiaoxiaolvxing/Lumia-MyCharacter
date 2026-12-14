using BaseLib.Abstracts;
using BaseLib.Extensions;
using MyCharacter.MyCharacterCode.Mechanics;
using MyCharacter.MyCharacterCode.Resources;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #05 降灵敕令：消耗 2 点【灵能】：进入【降灵】。
/// 升级后额外：获得 1 点【灵能】。
/// 灵能消耗仍由卡牌费用结算（与《幽界借道》同款写法），因此需要在这里补一次消费互生。
/// </summary>
public sealed class SummoningEdict : MyCharacterCard, IStanceSwitcherCard
{
    public SummoningEdict() : base(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
    {
        CustomResources<SpiritResource>.SetCanonicalCost(this, 3);
    }

    // 保留：攒满 3 点灵能之前可以先留在手里，避免被迫空打。
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "降灵敕令",
            "消耗 3 点灵能：进入降灵。保留。{IfUpgraded:show:获得 1 点灵能。|}",
            ("flavor", "“以灵隙侦探露弥娅之名起誓——请借我一用，另一个世界的力量！”")),
        _ => new CardLoc(
            "Summoning Edict",
            "Spend 3 Spirit: Enter Seance. Retain. {IfUpgraded:show:Gain 1 Spirit.|}",
            ("flavor", "By the name of Lumia, Detective of the Spirit Rift — lend me the power of the other world!"))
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

        if (IsUpgraded)
        {
            MyCharacterMechanics.GainSpirit(cardPlay.Player, 1);
        }
    }

    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}
