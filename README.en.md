# SilkSong Key Extension

Use a single key in **Hollow Knight: Silksong** to attack up or down, aim a skill or tool up or down, sprint downward, or turn around and attack or sprint. Both versions support alternate keys and last-input priority for left and right (SOCD). The mod also lets you customize your bindings

[简体中文](README.md) | English

## Features

1. Attack up or down, use a skill or tool in either vertical direction, or sprint downward with a single key
2. Hold left and right together to move in the direction you pressed last without stopping
3. Use alternate keys for the harpoon, sprint, quick map, and inventory
4. Turn around and attack or sprint. Hold the key to charge an attack or keep sprinting. Release it to resume moving in the direction you are still holding

## Choose a version

| Version | Features | Configuration |
| --- | --- | --- |
| Standalone EXE | Run a separate program without installing a mod | Fixed extra bindings; requires the in-game bindings below |
| BepInEx mod | Keep your in-game controls and customize extra bindings and features | Press F2 in game to open the settings window |

**Use one version at a time** to avoid duplicate input

## BepInEx mod

Requires **BepInEx 5** suitable for Silksong; the current build environment is Windows x64

1. Exit the game and close the standalone EXE
2. Copy `SilkSongKeyExtensionMod.dll` to `BepInEx/plugins/SilkSongKeyExtensionMod/` inside the game directory, creating the folder if needed
3. Launch the game and press **F2** to change bindings, feature switches, or interface language

The mod reads your current in-game bindings automatically and **preserves native controls while adding extra bindings**; the EXE's required in-game bindings do not apply to the mod

The built-in settings window does not require Configuration Manager and supports key capture, restoring defaults, viewing native bindings, and red conflict warnings; its language follows the game by default, with manual Chinese and English options

- [Mod 中文使用说明](mod/README.zh-CN.md)
- [Mod English guide](mod/README.en.md)
- [Mod build and test notes](mod/README.dev.en.md)

Build the mod from source:

```powershell
.\mod\build.ps1 -GameDir 'Your Hollow Knight Silksong game directory'
```

The output is `mod/bin/SilkSongKeyExtensionMod.dll`

## Standalone EXE

1. Run the compiled `SilkSongKeyExtension.exe`
2. Set the corresponding in-game controls to the bindings below
3. Leave the program running and switch back to the game; exit the program to stop the extra mappings

To build from source, open `SilkSongKeyExtension.sln` in Visual Studio, select **Release / x64**, build the project, and run the generated EXE

### Required in-game bindings

| Action | In-game binding |
| --- | --- |
| Up / Left / Down / Right | W / A / S / D |
| Attack | Keypad 4 |
| Skill | Keypad 5 |
| Sprint | Keypad 6 |
| Harpoon | Keypad Enter |
| Quick map | Tab |
| Tool inventory | R |

Set other bindings as needed, avoiding Keypad 0, 1, 2, 3, 7, 8, 9, Enter, CapsLock, F, Q, E, Left Shift, Left Ctrl, and End

### Extra controls

**Numbers below refer to the numeric keypad**; Num Lock must be enabled

| Key | Action |
| --- | --- |
| Keypad 4 / 7 / 0 | Horizontal / upward / downward attack |
| Keypad 5 / 8 / 2 | Skill / Skill + Up / Skill + Down |
| Keypad 6 or Left Shift | Sprint |
| Keypad 3 | Downward sprint |
| Keypad Enter or Left Control| Harpoon |
| Tab or Keypad 9 | Quick map |
| R or End | Tool inventory |
| Q / E | Turn left / right and attack |
| CapsLock / F | Turn left / right and sprint |

The standalone EXE does not read in-game bindings automatically; **changing its fixed mappings requires editing the source and rebuilding**

## How to use turnaround attacks and sprints

These examples use the default bindings, with A / D assigned to left / right movement in game

| Input | Result |
| --- | --- |
| Hold A to move left, then tap E while still holding A | Turn right and attack; release E to continue moving left |
| Hold D to move right, then tap Q while still holding D | Turn left and attack; release Q to continue moving right |
| Hold A to move left, then tap F while still holding A | Turn right and sprint; release F to restore left movement input |
| Hold D to move right, then tap CapsLock while still holding D | Turn left and sprint; release CapsLock to restore right movement input |

Keep the movement key held and tap or release only the turnaround key; there is no need to switch directions manually

Hold Q / E to maintain attack input for charging, then release to release the input; hold CapsLock / F to maintain sprint input and release to release it, with charging, sprint distance, and available actions determined by the game

Q / CapsLock always request a left-facing action, while E / F always request a right-facing action; they do not automatically choose the opposite of your current facing direction

Releasing the turnaround key restores the movement direction you are still holding; if you have released the movement key, it does not force continued movement

## Credits

Based on [jackens-xzk/HollowKnightKeyExtension](https://github.com/jackens-xzk/HollowKnightKeyExtension), with thanks to the original author for the Hollow Knight keyboard extension implementation

Main changes:

- Adapted the original Hollow Knight key mappings for Silksong
- Updated attack and sprint press/release handling to support charged attacks and held sprints
- Improved turnaround attacks, turnaround sprints, and movement direction restoration
- Added a BepInEx mod while keeping the standalone EXE option
