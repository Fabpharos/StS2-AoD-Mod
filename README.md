# Angels of Delusion — Slay the Spire 2 mod

A playable character made of three Angels, each with her own health bar.

- The **front Angel** is the player creature (40 HP). Enemies only target her.
- The **other two Angels** are pets (25 HP each), spawned every combat by the starter relic **Angels' Halo**.
  Their HP carries over between combats; a KO'd Angel returns at 1 HP.
- Starter deck: 5 Strike, 5 Defend (placeholder card art).
- Cards:
  - **Halo Volley** (Common Attack, 1 energy): deal 6 (9) damage to ALL enemies with an energy bow volley.
  - **Perfect Pitch** (Uncommon Attack, 2 energy): deal 16 (22) damage. She flips over the enemy and crashes down on it legs-up.

The front Angel is fully animated (a Spine skeleton, like the base game's characters): idle, attacks, a high kick, an energy bow volley, a flip-and-crash attack, casting, getting hurt, dying, plus the shop, campfire and character select screens. How it works, and how to change it: **[docs/ANIMATION.md](docs/ANIMATION.md)**.

## Requirements

- Slay the Spire 2 v0.111+
- [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) in the game's mods folder (Steam Workshop or a [release](https://github.com/Alchyr/BaseLib-StS2/releases))
- To build: Windows, Python 3.11+ with Pillow (`python -m pip install pillow`), and the tools below

## Build & install

Once per PC, download the build tools (Godot 4.5.1 with the Spine plugin, and the .NET 9 SDK if you don't have it) into `%LOCALAPPDATA%\sts2-modding`:

```powershell
powershell -ExecutionPolicy Bypass -File tools/setup.ps1
```

Then, with the game closed:

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

This builds the animations, code and Godot assets, and installs the DLL, `.pck`, manifest and pet art into `<game>\mods\AngelsOfDelusion\`.
The game is found through Steam automatically. If yours lives elsewhere, create a `Directory.Build.props` (git-ignored) with `<Project><PropertyGroup><Sts2Path>D:\...\Slay the Spire 2</Sts2Path></PropertyGroup></Project>`.

## Art

The **front Angel** is a rig built from body-part layers in `rig/art` (see [docs/ANIMATION.md](docs/ANIMATION.md)).

The **pet Angels** are still plain PNGs loaded at runtime from `mods\AngelsOfDelusionrt\`
(source copies live in `art/characters/`):

| File | Angel |
|---|---|
| `angel_middle.png` | second (pet) |
| `angel_back.png` | third (pet) |

Missing files fall back to `angel_placeholder.png`. Sprites taller than ~450 px are scaled to ~300 px.

## Disable

Main menu → **Mod Configuration** → untick *Angels of Delusion*, or delete/rename the mod folder.

## Layout

- `src/Character` — character model (incl. animated scenes and attack triggers) and card/relic/potion pools
- `src/Pets` — the two pet Angels
- `src/Relics` — Angels' Halo (spawns pets, saves their HP)
- `src/Cards` — starter cards, Halo Volley and Perfect Pitch
- `src/Animation` — the flip attack's movement across the screen
- `src/Patches` — Harmony patch that lines the three Angels up
- `src/Vfx` — the bow volley's flying bolts
- `rig/` — the front Angel's art layers, skeleton and animations (`rig.toml`, `animations.toml`, `build_rig.py`)
- `AngelsOfDelusion/` — Godot assets packed into the `.pck`: generated skeleton, scenes, effect images
- `dev/` — animation previewer (open the repo in Godot 4.5.1 and press F5)
- `docs/ANIMATION.md` — how the animations work
- `tools/setup.ps1` — downloads the build tools; `tools/make_angel_sprite.py` — generates the placeholder sprite
- `build.ps1` — builds and installs everything
