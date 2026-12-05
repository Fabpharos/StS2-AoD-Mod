using System.Collections.Generic;
using AngelsOfDelusion.Cards;
using AngelsOfDelusion.Extensions;
using AngelsOfDelusion.Relics;
using BaseLib.Abstracts;
using Godot;
using MegaCrit.Sts2.Core.Animation;
using MegaCrit.Sts2.Core.Entities.Characters;
using MegaCrit.Sts2.Core.Models;

namespace AngelsOfDelusion.Character;

/// <summary>
/// The playable character. The player Creature is the front Angel; the other two are pets
/// spawned by <see cref="AngelsHalo"/> each combat, each with its own health bar.
/// The front Angel is an animated Spine skeleton (rig/, see docs/ANIMATION.md); its combat, merchant,
/// rest site and character select scenes are in AngelsOfDelusion/scenes. The remaining UI art (icons,
/// energy counter, map marker) still borrows Ironclad's via PlaceholderCharacterModel.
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

    // Animated front Angel. The skeleton and its animations are built from the rig/ folder.
    public override string CustomVisualPath => ModAssets.Scene("angel_front.tscn");
    public override string CustomMerchantAnimPath => ModAssets.Scene("angel_front_merchant.tscn");
    public override string CustomRestSiteAnimPath => ModAssets.Scene("angel_front_rest_site.tscn");
    public override string CustomCharacterSelectBg => ModAssets.Scene("angel_front_select_bg.tscn");

    // Seconds from the start of the animation until the hit or effect lands.
    public override float AttackAnimDelay => 0.15f;
    public override float CastAnimDelay => 0.25f;

    // Extra animations cards can trigger: (animation in rig/animations.toml, trigger name used by cards).
    public const string HeavyAttackTrigger = "HeavyAttack";
    public const float HeavyAttackDelay = 0.35f;
    public const string VolleyTrigger = "Volley";
    public const string LeapTrigger = "Leap";

    protected override List<(AnimState, string)> AnimationStates
    {
        get
        {
            var states = base.AnimationStates;
            states.Add((new AnimState("attack_heavy"), HeavyAttackTrigger));
            states.Add((new AnimState("attack_volley"), VolleyTrigger));
            states.Add((new AnimState("attack_leap"), LeapTrigger));
            return states;
        }
    }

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
