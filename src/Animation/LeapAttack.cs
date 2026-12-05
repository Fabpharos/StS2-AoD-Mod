using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Settings;

namespace AngelsOfDelusion.Animation;

/// <summary>
/// The flip attack: she leaps over the target with a forward flip, crashes down on it legs-up, and hops
/// back to her place. The <c>attack_leap</c> animation (rig/animations.toml) only poses her body in place;
/// this moves and spins her across the screen on the same timeline, so she lands on the real target,
/// or in the middle of a group. Use it on an attack with <c>.WithLeap(Owner.Creature, targets)</c>.
/// </summary>
public static class LeapAttack
{
    // The timeline, in seconds, shared with attack_leap in rig/animations.toml.
    private const float TakeOff = 0.20f;
    private const float FlipEnd = 0.62f;
    private const float Impact = 0.70f;
    private const float Rebound = 0.82f;
    private const float Home = 1.20f;

    private const float JumpHeight = 260f; // apex above the landing point (screen pixels)
    private const float HopHeight = 120f;  // height of the hop back home
    private const float CrashTilt = -0.35f; // leans back (radians) as she lands on her seat

    private static readonly Dictionary<NCreatureVisuals, (Tween Tween, Vector2 Position, float Rotation, int Z)> Active = new();

    /// <summary>Plays the leap before the hit: the damage lands when she crashes onto the target(s).</summary>
    public static AttackCommand WithLeap(this AttackCommand attack, Creature attacker, IEnumerable<Creature> targets)
    {
        var list = targets.ToList();
        return attack
            .WithAttackerAnim(Character.AngelsCharacter.LeapTrigger, 0f)
            .AfterAttackerAnim(() => Leap(attacker, list));
    }

    /// <summary>Moves her over and onto the targets; finishes at the moment of impact, then hops home on its own.</summary>
    public static Task Leap(Creature attacker, IReadOnlyList<Creature> targets)
    {
        var mode = SaveManager.Instance.PrefsSave.FastMode;
        var visuals = attacker.GetCreatureNode()?.Visuals;
        var tops = targets.Select(t => t.GetCreatureNode()).Where(n => n != null).Select(n => n!.GetTopOfHitbox()).ToList();
        if (mode == FastModeType.Instant || NonInteractiveMode.IsActive || visuals == null || tops.Count == 0)
            return Task.CompletedTask;
        float speed = mode == FastModeType.Fast ? 0.5f : 1f;

        // The animation was just started by the trigger; keep it in step with the motion.
        if (visuals.SpineBody is { } spine && spine.GetAnimationState().GetCurrentAnimationName(0) == "attack_leap")
        {
            using var track = spine.GetAnimationState().GetCurrent(0);
            track?.SetTimeScale(1f / speed);
        }

        // A leap that is still hopping home snaps back first.
        if (Active.Remove(visuals, out var previous))
        {
            previous.Tween.Kill();
            visuals.Position = previous.Position;
            visuals.Rotation = previous.Rotation;
            visuals.ZIndex = previous.Z;
        }
        var saved = (Position: visuals.Position, Rotation: visuals.Rotation, Z: visuals.ZIndex);

        // Everything below moves her body's centre (CenterPos) and spins her around it.
        Vector2 centreOffset = visuals.VfxSpawnPosition.Position * visuals.GlobalScale;
        Vector2 home = visuals.VfxSpawnPosition.GlobalPosition;
        Vector2 land = new(tops.Average(p => p.X), tops.Average(p => p.Y) + 40f);   // middle of the group
        Vector2 apex = new(land.X - 30f, Math.Min(land.Y, home.Y) - JumpHeight);
        Vector2 bounce = land + new Vector2(-60f, -90f);

        void Place(Vector2 centre, float rotation)
        {
            visuals.GlobalRotation = rotation;
            visuals.GlobalPosition = centre - centreOffset.Rotated(rotation);
        }

        var impact = new TaskCompletionSource();
        // If combat ends mid-leap and her node goes away, don't leave the attack waiting forever.
        visuals.Connect(Node.SignalName.TreeExiting, Callable.From(() => impact.TrySetResult()), (uint)GodotObject.ConnectFlags.OneShot);
        var tween = visuals.CreateTween();
        visuals.ZIndex = saved.Z + 10; // in front of the enemies while she lands on them
        tween.TweenInterval(TakeOff * speed);
        // Up and over, flipping forwards once.
        tween.TweenMethod(Callable.From<float>(u =>
        {
            float x = Mathf.SmoothStep(0f, 1f, u);
            var c = home.Lerp(apex, x) - new Vector2(0, 120f * 4 * u * (1 - u));
            Place(c, Mathf.Tau * Mathf.SmoothStep(0f, 1f, u));
        }), 0f, 1f, (FlipEnd - TakeOff) * speed);
        // Drop onto the target, leaning back.
        tween.TweenMethod(Callable.From<float>(u => Place(apex.Lerp(land, u * u), CrashTilt * u)), 0f, 1f, (Impact - FlipEnd) * speed);
        tween.TweenCallback(Callable.From(() =>
        {
            NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
            impact.TrySetResult();
        }));
        // Bounce off, then hop back home.
        tween.TweenMethod(Callable.From<float>(u => Place(land.Lerp(bounce, Mathf.Sin(u * Mathf.Pi / 2)), CrashTilt * (1 - u))), 0f, 1f, (Rebound - Impact) * speed);
        tween.TweenMethod(Callable.From<float>(u => Place(bounce.Lerp(home, u) - new Vector2(0, HopHeight * 4 * u * (1 - u)), 0f)), 0f, 1f, (Home - Rebound) * speed);
        tween.TweenCallback(Callable.From(() =>
        {
            visuals.Position = saved.Position;
            visuals.Rotation = saved.Rotation;
            visuals.ZIndex = saved.Z;
            Active.Remove(visuals);
        }));
        Active[visuals] = (tween, saved.Position, saved.Rotation, saved.Z);
        return impact.Task;
    }
}
