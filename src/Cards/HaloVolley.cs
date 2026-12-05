using System.Collections.Generic;
using System.Threading.Tasks;
using AngelsOfDelusion.Vfx;
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace AngelsOfDelusion.Cards;

/// <summary>
/// The front Angel draws her energy bow and fires a volley of bolts spread across every enemy.
/// The animation and bolts come from <see cref="VolleyVfx"/> (see docs/ANIMATION.md).
/// </summary>
public sealed class HaloVolley : AngelsCard
{
    public HaloVolley() : base(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies) { }

    protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar(6m, ValueProp.Move) };

    protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        var combat = CombatState!;
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).TargetingAllOpponents(combat)
            .WithVolley(Owner.Creature, combat.HittableEnemies)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3m);

    public override List<(string, string)>? Localization => new CardLoc("Halo Volley", "Deal {Damage:diff()} damage to ALL enemies.");
}
