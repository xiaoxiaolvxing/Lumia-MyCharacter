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
/// #20 念灵传话：对所有敌人造成 5 (7) 点伤害。
/// 灵术 3：对所有敌人施加 5 (7) 层【灵祟】并给予 1 层【虚弱】。
/// </summary>
public sealed class ThoughtSpiritMessage() : MyCharacterCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies), ISpiritSkillCard
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DamageVar(5, DamageProps.card),
        new DynamicVar("Haunting", 5),
        // 卡面显示灵术段缩放值（降灵中 ×1.5）。
        new SpiritcraftScaledVar("ScaledHaunting", "Haunting",
            card => MyCharacterMechanics.SpiritcraftReadyForDisplay(card.Owner, 3))
    ];

    public override List<(string, string)> Localization => LocManager.Instance.Language switch
    {
        "zhs" => new CardLoc(
            "念灵传话",
            "对所有敌人造成 {Damage:diff()} 点伤害。灵术 3：对所有敌人施加 {ScaledHaunting:diff()} 层灵祟并给予 1 层虚弱。",
            ("flavor", "「喂喂，听得到吗？本侦探宣布你们已经被包围啦！」")),
        _ => new CardLoc(
            "Thought Spirit Message",
            "Deal {Damage:diff()} damage to ALL enemies. Spiritcraft 3: Apply {ScaledHaunting:diff()} Haunting and 1 Weak to ALL enemies.",
            ("flavor", "Hello hello, can you hear me? This detective announces that you are surrounded!"))
    };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        await MyCharacterMechanics.DamageAllEnemies(
            choiceContext,
            cardPlay,
            DynamicVars.Damage.BaseValue,
            this);

        var combatState = cardPlay.Card.CombatState;
        if (combatState is null)
        {
            return;
        }

        var targets = combatState.Enemies.Where(e => e.IsAlive).ToList();

        await MyCharacterMechanics.TrySpiritcraft(
            choiceContext,
            cardPlay,
            3,
            async () =>
            {
                await MyCharacterMechanics.ApplyHauntingToAll(
                    choiceContext,
                    targets,
                    MyCharacterMechanics.ScaleSpiritcraft(cardPlay.Player, DynamicVars["Haunting"].IntValue),
                    cardPlay.Player.Creature,
                    this);

                foreach (var enemy in targets.Where(e => e.IsAlive).ToList())
                {
                    await PowerCmd.Apply<WeakPower>(
                        choiceContext,
                        enemy,
                        1,
                        cardPlay.Player.Creature,
                        this);
                }
            });
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Haunting"].UpgradeValueBy(2);
    }
}
