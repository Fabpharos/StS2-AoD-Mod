using System.Collections.Generic;
using System.Threading.Tasks;
using AngelsOfDelusion.Character;
using AngelsOfDelusion.Pets;
using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace AngelsOfDelusion.Relics;

/// <summary>
/// Starter relic. Brings the two back-line Angels into every combat as pets and
/// remembers each one's HP between fights (they don't share health with the player).
/// A KO'd Angel comes back at 1 HP next combat.
/// </summary>
[Pool(typeof(AngelsRelicPool))]
public sealed class AngelsHalo : CustomRelicModel
{
    private int _middleHp = -1;
    private int _backHp = -1;

    public override RelicRarity Rarity => RelicRarity.Starter;
    public override bool SpawnsPets => true;
    public override bool AddsPet => true;

    // No art yet: borrow Bound Phylactery's icon.
    protected override string IconBaseName => "bound_phylactery";

    /// <summary>Current HP of the middle Angel carried between combats; -1 = full.</summary>
    [SavedProperty]
    public int MiddleHp
    {
        get => _middleHp;
        set { AssertMutable(); _middleHp = value; }
    }

    [SavedProperty]
    public int BackHp
    {
        get => _backHp;
        set { AssertMutable(); _backHp = value; }
    }

    public override async Task BeforeCombatStart()
    {
        await Summon<AngelMiddle>(MiddleHp);
        await Summon<AngelBack>(BackHp);
    }

    public override Task AfterCombatEnd(CombatRoom room)
    {
        foreach (Creature pet in Owner.Creature.Pets)
        {
            switch (pet.Monster)
            {
                case AngelMiddle: MiddleHp = pet.CurrentHp; break;
                case AngelBack: BackHp = pet.CurrentHp; break;
            }
        }
        return Task.CompletedTask;
    }

    private async Task Summon<T>(int savedHp) where T : AngelPet
    {
        var model = (T)ModelDb.Monster<T>().ToMutable();
        Creature pet = Owner.Creature.CombatState!.CreateCreature(model, Owner.Creature.Side, null);
        if (savedHp >= 0)
        {
            pet.SetCurrentHpInternal(savedHp <= 0 ? 1 : System.Math.Min(savedHp, pet.MaxHp));
        }
        await PlayerCmd.AddPet(pet, Owner);
    }

    public override List<(string, string)>? Localization => new RelicLoc(
        Title: "Angels' Halo",
        Description: "At the start of each combat, the other two Angels join you. Each has her own HP, which carries between combats.",
        Flavor: "Three hearts, one halo.");
}
