# Angels of Delusion — Slay the Spire 2 mod

A playable character made of three Angels, each with her own health bar.

- The **front Angel** is the player creature (40 HP). Enemies only target her.
- The **other two Angels** are pets (25 HP each), spawned every combat by the starter relic **Angels' Halo**.
  Their HP carries over between combats; a KO'd Angel returns at 1 HP.
- Starter deck: 5 Strike, 5 Defend (placeholder card art).

## Requirements

- Slay the Spire 2 v0.111+
- [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) (Steam Workshop)
- .NET 9 SDK to build

## Build & install

```powershell
dotnet build -c Release -p:Install=true
```

This copies the DLL, manifest and art into `<game>\mods\AngelsOfDelusion\`.
Override paths with `-p:Sts2Dir=...` / `-p:BaseLibDir=...` if your install differs.

## Art

Combat sprites are plain PNGs loaded at runtime from `mods\AngelsOfDelusion\art\`
(source copies live in `art/characters/`):

| File | Angel |
|---|---|
| `angel_front.png` | front (player) |
| `angel_middle.png` | second (pet) |
| `angel_back.png` | third (pet) |

Missing files fall back to `angel_placeholder.png`. Sprites taller than ~450 px are scaled to ~300 px.

## Disable

Main menu → **Mod Configuration** → untick *Angels of Delusion*, or delete/rename the mod folder.

## Layout

- `src/Character` — character model and card/relic/potion pools
- `src/Pets` — the two pet Angels
- `src/Relics` — Angels' Halo (spawns pets, saves their HP)
- `src/Cards` — starter cards
- `src/Patches` — Harmony patch that lines the three Angels up
- `tools/make_angel_sprite.py` — generates the placeholder sprite
