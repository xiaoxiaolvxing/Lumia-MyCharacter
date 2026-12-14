using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace MyCharacter.MyCharacterCode.Cards;

/// <summary>
/// #65 百鬼开路：获得 4 点【灵能】，进入【降灵】，
/// 并使本回合【降灵】的灵障/灵祟获得倍率提升为 2 倍（替代原本 1.5 倍）。升级后费用降低 1 点。消耗。
/// </summary>
public sealed class ProcessionOfGhosts : MyCharacterCard, IStanceSwitcherCard
{
    public ProcessionOfGhosts() : base(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
    {
    }

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Spirit", 4)];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "百鬼开路",
            "获得 {Spirit} 点灵能并进入降灵。本回合灵术获得的灵障与灵祟层数变为 2 倍（替代原本 1.5 倍）；其他灵术数值不变。消耗。", 
            ("flavor", "“全体灵界委托人听令——给本侦探把路让开！”")),
        _ => new CardLoc(
            "Procession of Ghosts",
            "Gain {Spirit} Spirit and enter Seance. This turn, Spiritcraft grants 2x Spirit Barrier and Haunting instead of 1.5x; other Spiritcraft values are unchanged. Exhaust.",
            ("flavor", "\"All spirit-realm clients, make way for this detective!\""))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        MyCharacterMechanics.GainSpirit(cardPlay.Player, DynamicVars["Spirit"].IntValue);

        await MyCharacterMechanics.EnterSeance(choiceContext, cardPlay.Player, this);

        // 倍率要在进入【降灵】之后再设置，避免被 EnterSeance 的入场流程覆盖。
        var state = LumiaCombatState.TryGet(cardPlay.Player);
        if (state is not null)
        {
            state.SeanceTripleThisTurn = true;
        }
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
}
