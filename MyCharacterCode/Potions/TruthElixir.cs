using BaseLib.Abstracts;
using MyCharacter.MyCharacterCode.Mechanics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;

namespace MyCharacter.MyCharacterCode.Potions;

/// <summary>
/// P04 真相秘药（稀有）：本回合内临时解除姿态互斥，同时立即进入【明察】与【降灵】
/// （同时获得能量、1 层人工制品保底、三选一衍生牌，以及双姿态全部常驻效果；
/// 2026-12-14 起进入降灵获得 4 层灵障）。
/// </summary>
public sealed class TruthElixir() : MyCharacterPotion
{
    public override PotionRarity Rarity => PotionRarity.Rare;
    public override PotionUsage Usage => PotionUsage.CombatOnly;
    public override TargetType TargetType => TargetType.Self;

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new PotionLoc(
            "真相秘药",
            "本回合解除姿态互斥，并立即进入明察与降灵（含两者全部入场效果）。",
            ("flavor", "「表与里的味道混在一起是什么味？大概是跳跳糖配薄荷茶吧！」")),
        _ => new PotionLoc(
            "Truth Elixir",
            "This turn, Insight and Seance no longer exclude each other. Enter both immediately, with all of their entry effects.",
            ("flavor", "What does the mortal and spirit mix taste like? Pop rocks and mint tea, probably."))
    };

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        var player = Owner;
        var combatState = player.Creature.CombatState;
        if (combatState is null)
        {
            return;
        }

        // 先解除互斥，否则后进入的姿态会把先进入的顶掉。
        var state = LumiaCombatState.Get(player);
        state.StancesUnrestrictedThisTurn = true;

        // 进入明察：扣线索 + 能量 + 人工制品。线索不足时 EnterInsight 会直接返回，
        // 因此这里先保证至少 4 点线索，让药水效果稳定。
        var clue = MyCharacterMechanics.Clue(player);
        if (clue is not null && clue.Amount < MyCharacterMechanics.InsightCost)
        {
            clue.ModifyAmount(MyCharacterMechanics.InsightCost - clue.Amount);
        }

        await MyCharacterMechanics.EnterInsight(choiceContext, combatState, player, null);

        // 进入降灵：三选一衍生牌（入场附带 4 层灵障，见 MyCharacterMechanics）。
        await MyCharacterMechanics.EnterSeance(choiceContext, player, this);
    }
}
