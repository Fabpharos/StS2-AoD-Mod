using System.Collections.Generic;
using AngelsOfDelusion.Cards;
using AngelsOfDelusion.Relics;
using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace AngelsOfDelusion.Character;

/// <summary>
/// The playable character. The player Creature is the front Angel; the other two are pets
/// spawned by <see cref="AngelsHalo"/> each combat, each with its own health bar.
/// UI art (icons, select screen, rest site, merchant) still borrows Ironclad's via PlaceholderCharacterModel.
/// </summary>
public sealed class AngelsCharacter : PlaceholderCharacterModel
{
    public static readonly Color Color = new("ff7eb6");

    public override Color NameColor => Color;
    public override CharacterGender Gender => CharacterGender.Feminine;

    /// <summary>HP of the front Angel (the player). Back Angels' HP lives on AngelPet subclasses.</summary>
    public override int StartingHp => 40;

    public override IEnumerable<CardModel> StartingDeck => new CardModel[]
    {
        ModelDb.Card<StrikeAngels>(), ModelDb.Card<StrikeAngels>(), ModelDb.Card<StrikeAngels>(),
        ModelDb.Card<StrikeAngels>(), ModelDb.Card<StrikeAngels>(),
        ModelDb.Card<DefendAngels>(), ModelDb.Card<DefendAngels>(), ModelDb.Card<DefendAngels>(),
        ModelDb.Card<DefendAngels>(), ModelDb.Card<DefendAngels>(),
    };

    public override IReadOnlyList<RelicModel> StartingRelics => new RelicModel[] { ModelDb.Relic<AngelsHalo>() };

    public override CardPoolModel CardPool => ModelDb.CardPool<AngelsCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<AngelsRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<AngelsPotionPool>();

    public override NCreatureVisuals? CreateCustomVisuals() => AngelArt.CreateVisuals(AngelArt.Front);

    public override List<(string, string)>? Localization => new CharacterLoc(
        Title: "The Angels of Delusion",
        TitleObject: "the Angels of Delusion",
        Description: "Three Angels fighting as one. Each has her own health.",
        PronounObject: "them",
        PronounSubject: "they",
        PronounPossessive: "theirs",
        PossessiveAdjective: "their",
        AromaPrinciple: "[sine][pink]sweet delusions[/pink][/sine]",
        EndTurnPingAlive: "Ready!",
        EndTurnPingDead: "...",
        EventDeathPrevention: "Not yet!",
        GoldMonologue: "Shiny!",
        CardsModifierTitle: "Angels Cards",
        CardsModifierDescription: "Angels of Delusion cards will now appear in rewards and shops.");
}
