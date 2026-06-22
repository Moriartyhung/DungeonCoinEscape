# Dungeon Coin Escape MVP Setup

This Unity project contains the MVP scripts for a 2D top-down collection game:

- Player movement with WASD or arrow keys
- Coin collection
- HP display
- Trap damage
- Exit opens after all coins are collected
- You Win / Game Over state
- Press R to restart

## Generate the playable MVP scene

Unity batchmode could not complete in this environment because the Unity Licensing Client stalled during initialization. To generate the scene inside the Unity Editor:

1. Open this project in Unity.
2. Wait for scripts to compile.
3. Click `Dungeon Coin Escape > Build MVP Scene`.
4. Open `Assets/Scenes/DungeonMVP.unity`.
5. Press Play.

The generated scene now uses a Unity Tilemap for the floor and walls, plus CC0 source assets from Kenney and OpenGameArt when those files are present. A few simple generated placeholder sprites remain for MVP-only objects such as coins, spikes, and the exit door.

## Asset licensing note

External assets should only be imported after confirming their license. Prefer CC0 sources such as Kenney or OpenGameArt CC0 assets. Do not import itch.io or Unity Asset Store assets into a public GitHub repository unless their license clearly allows redistribution of the source asset files.

See `Assets/CREDITS.md` for the sources currently included in this project.
