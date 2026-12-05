# How the Angels' animations work

The front Angel (the player) is animated like the base game's characters: she is a **Spine 4.2 skeleton**. Instead of the paid Spine editor, a Python script builds the skeleton from plain PNG layers and two text files you can edit. Godot then packs it into the mod's `.pck`.

The two pet Angels are animated the same way from their own folders, `rig_middle/` and `rig_back/`: see [The pet Angels](#the-pet-angels).

> **Work in progress:** all three character sprites (art, cut and rigs) are first versions and can still be improved.

## Contents

- [The pipeline](#the-pipeline)
- [Setup](#setup)
- [Everyday workflow](#everyday-workflow)
- [The rig: `rig/rig.toml`](#the-rig-rigrigtoml)
- [Animations: `rig/animations.toml`](#animations-riganimationstoml)
- [Where the game uses each animation](#where-the-game-uses-each-animation)
- [Making a new attack](#making-a-new-attack)
- [The bow volley](#the-bow-volley)
- [Adding painted art for a pose (inpainting)](#adding-painted-art-for-a-pose-inpainting)
- [The scenes](#the-scenes)
- [Gotchas](#gotchas)
- [The pet Angels](#the-pet-angels)
- [Adding another rigged character](#adding-another-rigged-character)

## The pipeline

```
rig/art/*.png          body-part layers (full canvas, stacked = the whole character)
rig/rig.toml           joints, draw order, legs, cloth
rig/animations.toml    timed poses for every animation
        |
        |  python rig/build_rig.py rig        (build.ps1 runs it for rig/, rig_middle/ and rig_back/)
        v
AngelsOfDelusion/animations/angel_front.spine-json   the skeleton and animations
AngelsOfDelusion/animations/angel_front.atlas/.png   all parts packed into one texture
        |
        |  Godot 4.5.1 + Spine plugin: import, then export AngelsOfDelusion.pck
        v
AngelsOfDelusion/scenes/angel_front*.tscn             combat, merchant, rest site, character select
        |
        v
src/Character/AngelsCharacter.cs                      points the game at those scenes
```

The output files in `AngelsOfDelusion/animations/` are committed. That way the project builds even without Python, but **always rebuild them after editing `rig/`**, and commit them alongside.

## Setup

Once per PC, from the repo folder:

```powershell
powershell -ExecutionPolicy Bypass -File tools/setup.ps1
```

This downloads Godot 4.5.1 (.NET) and the Spine plugin into `%LOCALAPPDATA%\sts2-modding`, plus the .NET 9 SDK if you don't have one. It also copies the plugin into `dev/spine/windows`, which is git-ignored. You also need **Python 3.11+ with Pillow** (`python -m pip install pillow`).

## Everyday workflow

| To | Run |
|---|---|
| Rebuild everything and install into the game | `powershell -ExecutionPolicy Bypass -File build.ps1` (close the game first) |
| Rebuild only the animations, for the previewer | `build.ps1 -RigOnly` |
| Watch animations | Open the repo folder in Godot 4.5.1 (`%LOCALAPPDATA%\sts2-modding\godot\...`) and press **F5**. Click an animation's name to play it. For the pets, run the console exe with `--path . dev/preview.tscn -- --character=middle` (or `back`). |
| Save frames of every animation as images | `<godot console exe> --path . dev/preview.tscn -- --sheet=C:/some/folder` |

Change `rig/*.toml` or `rig/art`, run `build.ps1 -RigOnly`, and press F5 again in Godot.

## The rig: `rig/rig.toml`

**Coordinates.** Everything is in pixels on the art canvas (`canvas = [832, 1216]`): x goes right, y goes down. She faces right. `ground` is the point that stands on the floor in game.

**Art layers.** Every PNG in `rig/art` is canvas-sized, with the part drawn where it sits in the resting pose. Stacking all of them recreates the whole character, so you can draw her in Krita with one layer per part and export each layer. The script trims the empty space. Parts that something else covers (the top of a thigh under the body, say) need their hidden area painted in, so no hole appears when the part moves.

**Bones** (`[bones]`):

| Key | Meaning |
|---|---|
| `parent` | The bone it hangs from. It moves when the parent moves. |
| `at` | The joint it rotates around. |
| `tip` | Where it points: the next joint along. Bones without a tip (`hips`, the feet) point right. |

"near" is the side closest to the viewer, "far" the other side.

**Legs** (`[legs]`). Each leg is IK: the foot bone stays planted, and the knee bends by itself when the hips move. Move `foot_near` / `foot_far` to take steps or kick.

**Cloth** (`[cloth]`). These bones get Spine physics, so they swing by themselves in every animation. Higher `strength` is stiffer; `damping` closer to 1 keeps swinging longer; `inertia` is how much they lag behind.

**Parts** (`[[parts]]`) are listed back to front, which is also the draw order. A part's image is `rig/art/<name>.png`, and by default it follows the bone with the same name. Options:

| Key | Meaning |
|---|---|
| `bone` | Follow a different bone (the bows follow `pelvis`). |
| `bend` | A list of bones. The image becomes a mesh that bends smoothly along them (the body bends at the waist). |
| `image` | Use another part's image. |
| `hidden = true` | Only appears when an animation shows it (the bolt on the string). |
| `alpha = 0` | Starts invisible until an animation fades it in (the bow). |
| `slot` | An alternative image for an existing part, which an animation can swap in (`hand_far_grip` replaces `hand_far` while she grips the bow). |
| `pose` | The image was painted on a screenshot of a pose rather than on the resting canvas. See [inpainting](#adding-painted-art-for-a-pose-inpainting). |

**Poses** (`[poses.<name>]`) record a pose screenshot's size, where `ground` sits in it, and where some bones were in that pose: x and y (right, up from the ground point) and their angle. The previewer prints these for you.

## Animations: `rig/animations.toml`

Each animation is a list of timed poses:

```toml
[attack]
poses = [
  { t = 0.0 },
  { t = 0.08, ease = "out", "hips.x" = -50, torso = 10, arm_near = -25 },
  { t = 0.16, ease = "snap", "hips.x" = 170, arm_near = 118, forearm_near = 18 },
  { t = 0.65 },
]
```

| Key | Meaning |
|---|---|
| `t` | Seconds from the start. |
| `<bone> = 30` | Rotate 30° from the resting pose. Positive is counter-clockwise, so on her arms positive swings forward and up. |
| `"<bone>.x"`, `"<bone>.y"` | Move, in art pixels: right/left, up/down. Use them on `hips` (the whole body) and the feet. |
| `"<bone>.sx"`, `"<bone>.sy"` | Stretch along / across the bone (1 = normal). |
| `"<part>.alpha"` | Fade a part, from 0 (invisible) to 1. |
| `"<part>.image"` | Swap a part's image, e.g. `"hand_far_grip"`. `""` shows nothing. |
| `ease` | How she arrives at *this* pose: `smooth` (default), `in`, `out`, `snap` (fast then settle), `linear`. |
| `end = "hold"` | Stay in the last pose instead of returning to rest (loops and `die`). |
| `copy = "other"` | Reuse another animation (the three rest site loops are the same sitting pose). |
| `shots` | A part that flies along an arc: `{ part, t, land, from, to, arc }`, with `from`/`to` in pixels right and up from the ground point. Only the bolt on the string uses this now; flying bolts are code (see [the bow volley](#the-bow-volley)). |

A bone you leave out of a pose keeps moving towards the next pose that mentions it. Every bone starts at rest, and returns to rest at the last pose unless `end = "hold"`.

Timing tips: the base game's attacks hit 0.15 s in, and whole attacks last 0.5–1 s. Overshoot a little and settle back (`snap`, then a calmer pose) for the punchy StS feel.

## Where the game uses each animation

| Animation | Used for | Trigger (in code) |
|---|---|---|
| `idle_loop` | Combat idle | `Idle` |
| `low_health_loop` | Combat idle at 25% HP or less | `Idle` |
| `attack` | Every attack card by default (Strike) | `Attack` |
| `cast` | Skills and powers by default | `Cast`, `PowerUp` |
| `hurt` | Taking damage | `Hit` |
| `die` | Death (holds the last pose) | `Dead` |
| `attack_heavy` | High kick, for cards that ask for it | `HeavyAttack` |
| `attack_volley` | Energy bow volley, for cards that ask for it | `Volley` |
| `relaxed_loop` | Standing in the merchant's shop | (scene) |
| `overgrowth_loop`, `hive_loop`, `glory_loop` | Sitting at the campfire in acts 1, 2, 3 | (scene) |

Combat animations go back to idle by themselves when they finish. The idle loop's speed is varied slightly at random, like the base game.

## Making a new attack

1. In `rig/animations.toml`, copy `[attack_heavy]`, rename it (say `[attack_spin]`), and change the poses. Check it in the previewer.
2. In `src/Character/AngelsCharacter.cs`, add a trigger name and register it in `AnimationStates`:
   ```csharp
   public const string SpinTrigger = "Spin";
   ...
   states.Add((new AnimState("attack_spin"), SpinTrigger));
   ```
3. A card plays it with `WithAttackerAnim(trigger, seconds until the hit lands)`:
   ```csharp
   await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target!)
       .WithAttackerAnim(AngelsCharacter.SpinTrigger, 0.3f)
       .WithHitFx("vfx/vfx_attack_slash")
       .Execute(choiceContext);
   ```
   The game waits that long before dealing damage: half as long on Fast speed (at most 0.25 s), and not at all on Instant.

## The bow volley

`attack_volley` draws a glowing bow, holds a bolt on the string, and lets go at **0.40 s**. The five flying bolts are **not** part of the skeleton. `src/Vfx/VolleyVfx.cs` fires them as separate effects at the release, from the bolt on the string's position, so:

- they keep flying even if another volley restarts her animation,
- they aim at the real targets,
- the damage lands with the first bolt at every game speed (on Fast, she skips straight to the release; on Instant, no bolts are fired).

A card uses it with one line:

```csharp
using AngelsOfDelusion.Vfx;
...
await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, cardPlay).Targeting(cardPlay.Target!)
    .WithVolley(Owner.Creature, [cardPlay.Target!])
    .WithHitFx("vfx/vfx_attack_slash")
    .Execute(choiceContext);
```

For a card that hits every enemy, pass them all (`Owner.Creature.CombatState!.HittableEnemies`). The bolt count, spread and flight time are constants at the top of `VolleyVfx.cs`. The bolt picture is `AngelsOfDelusion/images/vfx/bolt.png`. If you change the release time in `animations.toml`, change `VolleyVfx.ReleaseTime` to match.

The volley's bow and hands came from inpainting (next section). The hands are swapped with `"hand_far.image"` / `"hand_near.image"` keys, and the bow fades with `"bow.alpha"`.

## Adding painted art for a pose (inpainting)

Some poses need art the resting sprite doesn't have, like a bow or a gripping hand. Paint it over a screenshot of the pose, and the rig attaches it to the right bone:

1. Save the pose at full art size on white, leaving out parts you'll repaint:
   ```powershell
   & "$env:LOCALAPPDATA\sts2-modding\godot\Godot_v4.5.1-stable_mono_win64\Godot_v4.5.1-stable_mono_win64_console.exe" --path . dev/preview.tscn -- --pose=attack_volley@0.38 --out=C:/temp/pose.png --hide=bolt,bow
   ```
   `--size=1024x1024` and `--ground=270,1250` (where her ground point goes in the image) are optional. It prints a `[poses.<name>]` block: paste that into `rig/rig.toml` and name it. You can trim `bones` down to the ones you attach art to.
2. Paint or inpaint the new art on that image. Don't move or resize the image.
3. Cut each new piece out to its own PNG **at the screenshot's size and position**, with a transparent background. Save it in `rig/art`. Glowing effects painted on white need their glow separated from the white, or they vanish on the game's dark backgrounds. For `bow.png`, each pixel's transparency came from how far it is from white, its solid inside was made fully opaque, and the semi-transparent edges were tinted light mint.
4. Add a part with `pose = "<name>"`. Add `slot = "<part>"` if it replaces an existing part's image, or `alpha = 0` / `hidden = true` if it should only appear in certain animations. Also set `bone` if the part's name isn't a bone.
5. Show it in the animation with `"<part>.image"` or `"<part>.alpha"` keys.

`rig/poses/bow_pose.png` is the screenshot the bow was painted on.

## The scenes

`AngelsOfDelusion/scenes/` holds one scene per place the game shows her. BaseLib converts each one into the game's node type when it loads.

| Scene | What it is | Scale |
|---|---|---|
| `angel_front.tscn` | Combat. A `SpineSprite` named `Visuals`, plus `Bounds` (hitbox / health bar width), `CenterPos` (where hit effects appear) and `IntentPos`. | 0.25 |
| `angel_front_merchant.tscn` | The shop. The sprite **must be the root**, and BaseLib applies the root's scale twice, so 0.5 shows as 0.25. | 0.5 |
| `angel_front_rest_site.tscn` | The campfire. Needs `ControlRoot/Hitbox` for the click area. | 0.36 |
| `angel_front_select_bg.tscn` | Character select background. `auto_play.gd` starts `idle_loop`. | 0.75 |

The art is drawn at 4× its combat size, so it stays sharp on the character select screen. The texture's mipmaps setting (`angel_front.png.import`) keeps it smooth when shrunk; keep it on.

## Gotchas

- **Godot must be exactly 4.5.1**, the version the game runs on. A `.pck` exported by a newer Godot won't load.
- The game's Spine runtime is **4.2**, and the generated JSON says so. Don't hand-edit `angel_front.spine-json`; rebuild it.
- The very first Godot import only registers the Spine plugin. `build.ps1` imports twice for that reason, so ignore "Failed loading resource ... .atlas" on a fresh clone.
- If the game is open while you build, the mod files are locked. Close it first.
- Pose screenshots wait 3 s so the cloth can settle. Cloth is still slightly random, so two screenshots of the same pose can differ a little in the ears and skirt.

## The pet Angels

| | Second Angel | Third Angel |
|---|---|---|
| Rig folder | `rig_middle/` | `rig_back/` |
| Output (`name` in rig.toml) | `angel_middle` | `angel_back` |
| Combat scene (scale 0.24) | `scenes/angel_middle.tscn` | `scenes/angel_back.tscn` |
| Class (`src/Pets/AngelPet.cs`) | `AngelMiddle` | `AngelBack` |
| Cloth | ponytail, wing, skirt | twin tail, wing, skirt |
| Idle | 4 s: slow sway, then up on her toes | 3 s: two quick bobs, rocking forward and back, head tilting against it; her halo floats on its own beat |
| Attack | hammer swing (below) | not yet |

Each rig folder works exactly like `rig/` and also holds `source.png`, the image she was cut from. Each class points at its scene with `CustomVisualPath` and returns `null` from `CreateCustomVisuals` (so the old PNG isn't used).

Things that differ from the front Angel:

- **Tiptoe feet (second Angel).** `toe_far` / `toe_near` sit at the front of each sole, and the ankles (`foot_far` / `foot_near`, which the legs reach for) hang from them. Rotating the toes negative lifts her heels; raise `"hips.y"` a little at the same time so her legs stay straight. Her shoes follow the toe bones.
- **Cloth:** ponytail, wing and skirt.
- **Arms.** At rest the second Angel's crossed arms are part of `torso`; her attack swaps in separate arm parts (below); the third Angel's arms are separate (`arm_far`, `arm_near`) but drawn clasped behind her back. Attacks that move the arms will need new art (for example painted over a pose screenshot, like the bow).
- **Knees (third Angel).** Her legs are nearly straight, so the knee joints sit exactly on her knees and her idle only lowers her hips a few pixels; bending them further shows seams in her stockings.
- **Pets are monsters to the game.** It doesn't use the player's `AnimationStates`; it plays these names automatically when they exist:

  | Animation | When |
  |---|---|
  | `idle_loop` | always |
  | `hurt` | she takes damage (trigger `Hit`) |
  | `attack`, `cast` | triggers `Attack`, `Cast` |
  | `die` | death (trigger `Dead`) |

  Missing ones are skipped with a warning in the log; she just keeps idling. To play other names, override `SetupCustomAnimationStates` in her class (BaseLib's `CustomMonsterModel`).

### The second Angel's hammer swing (`attack`)

A heavy overhead swing with a hammer that isn't drawn yet. The game plays it on her `Attack` trigger and returns to `idle_loop` afterwards.

| Time (s) | What happens |
|---|---|
| 0.00–0.06 | She swaps to the attack parts: `torso_open` (arms uncrossed), the `arm_near` / `forearm_near` arm, and `head_shout` (eyes squeezed shut, shouting). |
| 0.06–0.40 | Wind-up: up on her toes, leaning back, the arm going back and up behind her head with the elbow cocked. |
| 0.40–0.46 | The strike: the arm comes over the top in one fast arc and stops out in front of her. |
| **0.46** | **Impact**: she sinks into a crouch with a squash of the torso, and a small shudder until 0.58. |
| 0.72–1.18 | She straightens up slowly; the arm swings down to her side. |
| 1.25 | Back to the crossed arms and her normal face. |

Her arm turns clockwise the whole way (`arm_near` goes from 0 to −360 degrees), so the swing never reverses.

The attack parts were cut from `rig_middle/source_attack.png`, the same pose with arms down and a shouting face, so they line up with the rest of her. They are swapped in with `"<part>.image"` keys: `torso_open` and `head_shout` are alternative images on the `torso` and `head` parts (`slot = ...` in `rig.toml`), and the arm parts are `hidden = true` until the attack shows them.

**Adding the hammer.** The `hammer` bone sits in her hand, at the grip. To draw it:
1. Put a full-canvas layer `rig_middle/art/hammer.png` with the hammer drawn in her hanging right hand as it is in `source_attack.png`: grip at the hand, head hanging down.
2. Add a part right after `forearm_near` in `rig_middle/rig.toml`: `name = "hammer"`, `bone = "hammer"`, `hidden = true`.
3. In `[attack]`, add `"hammer.image" = "hammer"` to the 0.06 pose and `"hammer.image" = ""` to the last one.

**Using it.** Pets don't act yet, so nothing in the game triggers it. When one does, play it with `CreatureCmd.TriggerAnim(petCreature, "Attack", 0.46f)` before dealing the damage, so the hit lands at the impact.

## Adding another rigged character

1. Make a rig folder, e.g. `rig_new/`, with a `rig.toml` (set `name = "angel_new"`), an `animations.toml` with at least `idle_loop`, and the layers in `art/`. Add it to the rig list at the top of `build.ps1`.
2. Copy `angel_back_skel_data.tres` and `angel_back.tscn` for it, pointing at the new files. Run `build.ps1` once, then set `mipmaps/generate=true` in the new `angel_new.png.import` and build again.
3. In the model's class, point `CustomVisualPath` at the scene and return `null` from `CreateCustomVisuals`, as `AngelMiddle` and `AngelBack` do.
