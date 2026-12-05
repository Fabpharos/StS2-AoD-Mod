using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AngelsOfDelusion.Extensions;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;


namespace AngelsOfDelusion.Vfx;

/// <summary>
/// The energy bow volley. Her animation draws the bow; the flying bolts are separate effects
/// fired at the release, so they keep flying even when the next volley restarts the animation.
/// Use it on an attack with <c>.WithVolley(Owner.Creature, [cardPlay.Target!])</c>.
/// </summary>
public static class VolleyVfx
{
    /// <summary>When attack_volley lets go of the string (rig/animations.toml).</summary>
    public const float ReleaseTime = 0.40f;

    private const int Bolts = 5;
    private const float Stagger = 0.035f;   // seconds between bolts
    private const float FlightTime = 0.22f; // seconds from the bow to the target
    private static readonly string TexturePath = ModAssets.Image("vfx/bolt.png");

    /// <summary>Plays the volley before the hit: she draws, the bolts fly, and the damage lands with the first one.</summary>
    public static AttackCommand WithVolley(this AttackCommand attack, Creature shooter, IEnumerable<Creature> targets)
    {
        var list = targets.ToList();
        return attack
            .WithAttackerAnim(Character.AngelsCharacter.VolleyTrigger, ReleaseTime)
            .AfterAttackerAnim(() => Fire(shooter, list));
    }

    /// <summary>Fires the bolts from her bow at the targets and waits until the first one arrives.</summary>
    public static async Task Fire(Creature shooter, IReadOnlyList<Creature> targets)
    {
        var mode = SaveManager.Instance.PrefsSave.FastMode;
        var node = shooter.GetCreatureNode();
        var container = NCombatRoom.Instance?.CombatVfxContainer;
        if (mode == FastModeType.Instant || NonInteractiveMode.IsActive || node?.Visuals.SpineBody is not { } spine || container == null)
            return;

        // The game waits less than the full draw in Fast mode, so skip ahead to the release.
        var state = spine.GetAnimationState();
        if (state.GetCurrentAnimationName(0) == "attack_volley")
        {
            using var track = state.GetCurrent(0);
            if (track != null && track.GetTrackTime() < ReleaseTime) track.SetTrackTime(ReleaseTime);
        }

        // Start from the bolt on the string, at its size on screen.
        var skeleton = ((Node)spine.BoundObject).Call("get_skeleton").AsGodotObject();
        var bone = skeleton?.Call("find_bone", "bolt").AsGodotObject();
        if (bone == null) return;
        var start = bone.Call("get_global_transform").AsTransform2D();
        var scale = start.Scale.Abs();

        var aims = targets.Select(t => t.GetCreatureNode()).Where(n => n != null).Select(n => n!.VfxSpawnPosition).ToList();
        if (aims.Count == 0) aims.Add(start.Origin + new Vector2(900, 0));

        float speed = mode == FastModeType.Fast ? 0.5f : 1f;
        var texture = PreloadManager.Cache.GetTexture2D(TexturePath);
        for (int i = 0; i < Bolts; i++)
        {
            var end = aims[i % aims.Count] + new Vector2((float)GD.RandRange(-20, 20), (float)GD.RandRange(-45, 45)) * scale.Y * 4;
            float arc = (float)GD.RandRange(20, 140) * scale.Y * 4;
            Launch(container, texture, start.Origin, end, arc, scale, i * Stagger * speed, FlightTime * speed);
        }
        await Cmd.CustomScaledWait(FlightTime * 0.5f, FlightTime);
    }

    private static void Launch(Node container, Texture2D texture, Vector2 from, Vector2 to, float arc, Vector2 scale, float delay, float flight)
    {
        var bolt = new Sprite2D { Texture = texture, Scale = scale, Visible = false, GlobalPosition = from };
        container.AddChild(bolt);
        var tween = bolt.CreateTween();
        tween.TweenInterval(delay);
        tween.TweenMethod(Callable.From<float>(f =>
        {
            // A straight line lifted into an arc, pointing the way it is going.
            var at = from.Lerp(to, f) - new Vector2(0, 4 * arc * f * (1 - f));
            var heading = (to - from) - new Vector2(0, 4 * arc * (1 - 2 * f));
            bolt.GlobalPosition = at;
            bolt.Rotation = heading.Angle();
            bolt.Visible = true;
        }), 0f, 1f, flight);
        tween.TweenProperty(bolt, "modulate:a", 0f, 0.08f);
        tween.TweenCallback(Callable.From(bolt.QueueFree));
    }
}
