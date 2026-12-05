using System.Collections.Generic;
using AngelsOfDelusion.Extensions;
using BaseLib.Abstracts;
using MegaCrit.Sts2.Core.Nodes.Combat;

namespace AngelsOfDelusion.Pets;

/// <summary>
/// One of the two back-line Angels. A pet like Osty/Byrdpip: own Creature, own HP bar,
/// does nothing on its own yet. Enemies only target the player creature, so these are not attacked.
/// </summary>
public abstract class AngelPet : CustomPetModel, ILocalizationProvider
{
    protected AngelPet() : base(true) { }

    /// <summary>Max HP this Angel starts the run with.</summary>
    public abstract int BaseMaxHp { get; }

    /// <summary>0 = right behind the player, 1 = furthest back.</summary>
    public abstract int Slot { get; }

    protected abstract string SpriteFile { get; }
    protected abstract string DisplayName { get; }

    public override int MinInitialHp => BaseMaxHp;
    public override int MaxInitialHp => BaseMaxHp;
    public override bool IsHealthBarVisible => true;

    public override NCreatureVisuals? CreateCustomVisuals() => AngelArt.CreateVisuals(SpriteFile);

    public List<(string, string)>? Localization => new MonsterLoc(DisplayName, new (string, string)[0]);
}

/// <summary>
/// The second Angel is an animated Spine skeleton (rig_middle/, see docs/ANIMATION.md) rather than a PNG.
/// </summary>
public sealed class AngelMiddle : AngelPet
{
    public override int BaseMaxHp => 25;
    public override int Slot => 0;
    protected override string SpriteFile => AngelArt.Middle;
    protected override string DisplayName => "Second Angel";

    public override string CustomVisualPath => ModAssets.Scene("angel_middle.tscn");
    public override NCreatureVisuals? CreateCustomVisuals() => null;
}

/// <summary>
/// The third Angel is an animated Spine skeleton (rig_back/, see docs/ANIMATION.md) rather than a PNG.
/// </summary>
public sealed class AngelBack : AngelPet
{
    public override int BaseMaxHp => 25;
    public override int Slot => 1;
    protected override string SpriteFile => AngelArt.Back;
    protected override string DisplayName => "Third Angel";

    public override string CustomVisualPath => ModAssets.Scene("angel_back.tscn");
    public override NCreatureVisuals? CreateCustomVisuals() => null;
}
