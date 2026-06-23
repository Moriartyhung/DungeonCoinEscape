# Dungeon Coin Escape

Dungeon Coin Escape is a Unity 2D top-down dungeon collection game created as a course project about using Codex as an AI Agent to assist game development and GitHub preparation.

## Game Overview

The player explores five dungeon levels, collects all coins, avoids traps, and escapes through the exit door. The exit starts closed and opens only after the required number of coins has been collected. If the player's HP reaches zero, the game ends with a Game Over state.

## Controls

- Move: `WASD` or arrow keys
- Restart: `R`
- Next level after clearing a level: `N`
- Quit game: `Q` or `Esc`

## Download and Play

For players who do not want to open the Unity project:

1. Go to this repository on GitHub.
2. Open the `Release` folder.
3. Download `DungeonCoinEscape-Windows.zip`.
4. Extract the ZIP file.
5. Run `DungeonCoinEscape.exe`.

If Windows shows a security warning for an unsigned student project build, choose "More info" and then "Run anyway" only if you trust the downloaded repository source.

## Features

- 2D top-down player movement
- Unity Tilemap-based dungeon floor and wall layout
- Coin collection counter
- HP display
- Trap damage with cooldown
- Exit door opens after all coins are collected
- Five playable dungeon levels
- You Win state
- Level Clear state with next-level progression
- Game Over state
- Restart current level with `R`
- Quit with `Q` or `Esc`
- Basic sound effects for collection, damage, and door/game state feedback

## Tools Used

- Unity 6.5
- Codex
- ChatGPT

## Assets and Licenses

This project only uses assets with clear CC0/public-domain licensing so the project can be placed in a public GitHub repository.

- Kenney - Roguelike Characters  
  Source: https://kenney.nl/assets/roguelike-characters  
  License: Creative Commons CC0

- Kenney - UI Pack: Pixel Adventure  
  Source: https://kenney.nl/assets/ui-pack-pixel-adventure  
  License: Creative Commons CC0

- Kenney - RPG Audio  
  Source: https://kenney.nl/assets/rpg-audio  
  License: Creative Commons CC0

- OpenGameArt - Dungeon tileset by Buch  
  Source: https://opengameart.org/content/dungeon-tileset  
  License: CC0

Additional details are listed in `Assets/CREDITS.md`.

## AI Agent Assistance

Codex and ChatGPT assisted with:

- Planning the game MVP and feature modules
- Searching and checking free asset licenses
- Creating a Unity-safe project folder structure
- Writing C# scripts for player movement, game state, coins, traps, and the exit door
- Generating a playable MVP scene
- Integrating CC0 assets from Kenney and OpenGameArt
- Adding Tilemap-based dungeon structure
- Adding five-level progression and quit controls
- Adding basic sound effect hooks
- Preparing `.gitignore` and documentation for GitHub upload

## GitHub Upload Notes

The repository should include source files such as `Assets/`, `Packages/`, `ProjectSettings/`, `.gitignore`, and this `README.md`.

Generated Unity folders such as `Library/`, `Temp/`, `Obj/`, `Build/`, `Builds/`, `Logs/`, and `UserSettings/` should not be uploaded.

The playable Windows ZIP is stored in `Release/DungeonCoinEscape-Windows.zip`.
