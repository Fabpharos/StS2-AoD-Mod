using System.Collections.Generic;
using System.Threading.Tasks;
using AngelsOfDelusion.Animation;
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace AngelsOfDelusion.Cards;

/// <summary>
/// The front Angel flips over the enemy and crashes down on it legs-up, then hops back.
/// The motion comes from <see cref="LeapAttack"/> (see docs/ANIMATION.md).
/// </summary>
public sealed class PerfectPitch : AngelsCard
{
    public PerfectPitch() : base(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy) { }

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(16m, ValueProp.Move) };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var target = cardPlay.Target!;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(target)
            .WithLeap(Owner.Creature, new[] { target })
            .WithHitFx("vfx/vfx_attack_blunt", null, "blunt_attack.mp3")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6m);

    public override List<(string, string)>? Localization => new CardLoc("Perfect Pitch", "Deal {Damage:diff()} damage.");
}
