using BaseLib.Abstracts;
using Godot;

namespace AngelsOfDelusion.Character;

public sealed class AngelsCardPool : CustomCardPoolModel
{
    public override string Title => "angels";
    public override float H => 0.92f;
    public override float S => 0.45f;
    public override float V => 0.95f;
    public override Color DeckEntryCardColor => new("5a2a48");
    public override bool IsColorless => false;
}

public sealed class AngelsRelicPool : CustomRelicPoolModel
{
    public override Color LabOutlineColor => AngelsCharacter.Color;
}

public sealed class AngelsPotionPool : CustomPotionPoolModel
{
    public override Color LabOutlineColor => AngelsCharacter.Color;
}
