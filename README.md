# WebRogue

A top-down roguelike built in Godot 4.5 with C# and GDScript. Each run drops you into a freshly generated dungeon; clear the enemies to move on to the next level, where more of them spawn.

This was a team project for the Software Engineering course at Texas State University, built from September to December 2025. The team worked in sprints, tracked tasks in Jira (the `SCRUM-` numbers in the branch names) and merged through pull requests on Bitbucket. This repository is a copy of that Bitbucket project with its full history.

## What is in the game

- Procedurally generated dungeons: rooms joined by corridors, enclosed by complete walls with proper corners
- Six floor types (grass, sand, rock, dirt, snow, brick) so levels look different from one another
- A player character with walking, running, dashing and a melee attack
- Health and stamina bars, and health potions that spawn in the level
- Enemies that notice the player, chase, deal damage and can be killed
- Levels that advance once the enemies are cleared, with a higher spawn rate each time
- A start screen, a quit button, background music and sound effects

## Running it

You need:

- [Godot 4.5, .NET edition](https://godotengine.org/download)
- [.NET 8 SDK](https://dotnet.microsoft.com/download)

Then:

1. Clone the repository.
2. Open Godot, choose Import, and select `project.godot`.
3. Let Godot import the assets and build the C# solution.
4. Press F5 to run.

The project uses the Compatibility renderer, so it runs on modest hardware.

## Controls

Movement, run, dash, attack and interact are defined in Godot's Input Map. Open Project > Project Settings > Input Map to see or change the keys.

## Layout

| Path | What it holds |
| --- | --- |
| `project.godot` | Godot project settings, including the input map |
| `WebRogue.sln`, `WebRogue.csproj` | The C# solution |
| `World/` | The main game scene and enemy scene |
| `Scripts/` | Level generation scenes, enemy scripts and the enemy spawner |
| `Player_Character/` | The player scene and script |
| `RoomDungeon.cs` | The dungeon generator: rooms, corridors, floors and walls |
| `Biome.cs` | Floor and wall settings for each biome |
| `Assets/` | Sprites, tilesets, fonts, music and sound effects |

## Team

Areas are taken from the commit history.

| Person | Main areas |
| --- | --- |
| Shelby Jenkins | Project setup, dungeon and terrain generation, biomes, scene setup, camera, post-processing and attack effects |
| Bruce Homoya | Player movement and animation, HUD, health and stamina, health potions |
| Chloe Jones | Start screen, quit button, music and sound effects, level progression, tests |
| Adarsh Gurung | Enemies: movement, animation, health and damage, and the enemy spawner |

## Assets

The art comes from the Pixel Crawler free pack; its terms are in `Assets/Pixel Crawler - Free Pack 2.0.4/Pixel Crawler - Free Pack/Terms.txt`. The title font is Kottke Silkscreen, with its licence alongside it in `Assets/UI/fonts/`. Sound effects and music are third-party packs. These assets belong to their creators and are included only so the project runs.
