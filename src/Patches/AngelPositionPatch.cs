using System.Collections.Generic;
using System.Linq;
using AngelsOfDelusion.Pets;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace AngelsOfDelusion.Patches;

/// <summary>
/// Vanilla stacks pets on top of their owner. Line the Angels up instead:
/// the player (front Angel) nearest the enemies, the two pet Angels behind her to the left.
/// </summary>
public static class AngelFormation
{
    /// <summary>Horizontal gap between Angels, as a fraction of the front Angel's width (= health bar width).</summary>
    private const float Spacing = 0.95f;

    /// <summary>Remembers where vanilla put the player, so repeated Arrange calls don't keep shifting her.</summary>
    private static readonly StringName HomeXMeta = "angels_home_x";

    /// <param name="freshLayout">True right after vanilla (re)positioned the player.</param>
    public static void Arrange(NCombatRoom room, Player owner, bool freshLayout = false)
    {
        NCreature? front = room.GetCreatureNode(owner.Creature);
        if (front == null) return;

        float step = front.Visuals.Bounds.Size.X * Spacing;
        var parent = front.GetParent();

        // Vanilla's slot for the player becomes the middle Angel's spot; the front Angel steps
        // forward one place so the whole line of three stays on screen.
        if (freshLayout || !front.HasMeta(HomeXMeta))
            front.SetMeta(HomeXMeta, front.Position.X);
        float homeX = front.GetMeta(HomeXMeta).AsSingle();
        front.Position = new Vector2(homeX + step, front.Position.Y);

        foreach (Creature pet in owner.Creature.Pets)
        {
            if (pet.Monster is not AngelPet angel) continue;
            NCreature? node = room.GetCreatureNode(pet);
            if (node == null) continue;

            node.Position = new Vector2(front.Position.X - step * (angel.Slot + 1), front.Position.Y);
            node.Visuals.Modulate = front.Visuals.Modulate;
            node.ToggleIsInteractable(true); // hoverable, so you can read her HP and powers
            // Draw further-back Angels behind nearer ones.
            if (node.GetParent() == parent)
                parent.MoveChild(node, Mathf.Max(0, front.GetIndex() - 1 - angel.Slot));
        }
    }
}

[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.AddCreature))]
public static class AngelAddCreaturePatch
{
    [HarmonyPostfix]
    public static void Postfix(NCombatRoom __instance, Creature creature)
    {
        if (creature.Monster is AngelPet && creature.PetOwner != null)
            AngelFormation.Arrange(__instance, creature.PetOwner);
    }
}

[HarmonyPatch(typeof(NCombatRoom), nameof(NCombatRoom.PositionPlayersAndPets))]
public static class AngelPositionPlayersPatch
{
    [HarmonyPostfix]
    public static void Postfix(List<NCreature> creatureNodes)
    {
        var room = NCombatRoom.Instance;
        if (room == null) return;
        foreach (var owner in creatureNodes
                     .Where(n => n.Entity.Monster is AngelPet && n.Entity.PetOwner != null)
                     .Select(n => n.Entity.PetOwner!)
                     .Distinct())
        {
            AngelFormation.Arrange(room, owner, freshLayout: true);
        }
    }
}
