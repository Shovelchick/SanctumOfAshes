# Sanctum of Ashes

A prototype 3D isometric action RPG (ARPG) inspired by *Diablo III/IV* and *Path of Exile*, built with MonoGame, .NET 11, and C# 15.

## Status

**Version 0.0.6** — This repository is an early, playable **prototype**. It supports both **Procedural** mode (100% runtime-generated geometry, textures, bitmap text, and PCM sound effects with zero MGCB setup) and **Fancy** mode (realistic `.png` textures and skill icons loaded from `Assets/Fancy/`, switchable live in Settings).

## Features

- **3D Gothic Arena**: Procedurally textured flagstone courtyard, raised central sanctuary dais with a pulsing rune circle, intact and broken gothic pillars, fortress walls, crypt sarcophagi, and flaming braziers with flickering warm lighting, cool moonlit rim light, and distance fog.
- **Isometric 3D Camera**: Perspective isometric framing with smooth target follow, mouse-wheel zoom, combat screen shake, and ground-plane ray picking.
- **Articulated 3D Characters & Enemies**: Multi-part 3D hero rig plus Skeletal Warriors, Cultist Warlocks, Abyssal Brutes, and an escalating Crypt Warden boss encounter every third wave.
- **ARPG Combat & Skills**: Click-to-move/attack and WASD movement, Cleave, channeled Whirlwind, targeted Meteor Strike, Frost Nova with chill/slow, Evade Dash charges, and refilling Health Flasks.
- **Loot, Gear & HUD**: Bouncing 3D item drops with rarity-colored light beams (Common, Magic, Rare, Legendary), Health Globes, auto-equipping upgrades, clickable backpack (`Tab`), health and mana orbs, cooldown bar, boss/target bar, floating damage numbers, and a corner minimap.

## Build from Source

### Prerequisites

- [.NET 11 SDK](https://dotnet.microsoft.com/) (verified with `11.0.100`)
- NuGet access on first restore for `MonoGame.Framework.DesktopGL` (`3.8.6.1`), which targets desktop OpenGL/SDL2 (Windows, Linux, and macOS).

### Build and Run

From the repository root:

```sh
dotnet restore SanctumOfAshes.slnx
dotnet build SanctumOfAshes.slnx
dotnet run --project src/SanctumOfAshes.csproj
```

## Controls

| Input | Action |
| --- | --- |
| Left-Click (click or hold) | Move, attack hovered enemy, or pick up hovered loot |
| `W` `A` `S` `D` / Arrow Keys | Direct isometric movement |
| Right-Click or `1` | Cleave |
| Hold `2` or `Q` | Whirlwind |
| `3` or `E` | Meteor Strike (at cursor) |
| `4` or `C` | Frost Nova |
| `Space` | Evade Dash |
| `R` or `F` | Health Flask |
| `Tab` or `I` | Toggle Character Sheet & Backpack (click items to equip) |
| `Alt` | Show all ground loot labels |
| Mouse Wheel | Zoom camera |
| `Esc` | Pause / Resume |

## Project Structure

- `SanctumOfAshes.slnx` — Solution file referencing `src/SanctumOfAshes.csproj`
- `src/SanctumOfAshes.csproj` — MonoGame DesktopGL project (`net11.0`, C# 15)
- `src/Core/` — Game configuration, screen states, input/picking, and procedural PCM audio synthesizer
- `src/World/` — 3D gothic arena layout and collision resolution
- `src/Gameplay/` — Hero stats, procedural loot generation, entities, combat skills, AI, and wave director
- `src/Graphics/` — Isometric camera, procedural 3D meshes and textures, bitmap font, 3D world renderer, and gothic HUD renderer
