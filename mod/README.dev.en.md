# SilkSong Key Extension Mod — 0.7.7

Developer documentation: [简体中文](README.dev.zh-CN.md) | English

Player guides: [简体中文](README.zh-CN.md) · [English](README.en.md)

This document covers configuration details, building, testing, and maintenance of the C# BepInEx plugin, which is built separately from the standalone C++ EXE

## Native bindings and per-entry conflict warnings (0.7.1)

The F2 window includes a **Native bindings** tab showing the current HeroActions bindings, with keyboard and other devices listed separately; this read-only view refreshes every half second and is also available under Native bindings/GameBindings in Configuration Manager, regardless of the conflict-warning switch

Conflict detection produces structured `BindingConflict` results associated with configuration entries through stable IDs; the standalone window highlights conflicting key buttons in red and shows the conflicting actions below each entry

Existing filtering rules exclude equivalent primary/alternate bindings, disabled features, and compatible native bindings; results refresh after binding or language changes, and disabling conflict warnings clears the inline index and restores normal button styles without parsing translated report text

## Standalone settings window (0.7.1)

F2 opens or closes the built-in settings window without Configuration Manager; the Features tab contains switches and descriptions, while extra bindings are edited in Keys

`General/SettingsHotkey` changes the shortcut; key buttons support capture, None, and restoring individual defaults, while Esc cancels capture or closes the window

Both interfaces share the same `ConfigFile`, with changes saved immediately; while the window is open, the input patch submits neutral states to HeroActions to block keyboard, mouse, and controller gameplay input, then waits for held inputs to be released before resuming

The window can be operated with the mouse without pausing the game; a prefix on `InputHandler.SetCursorVisible` keeps the cursor visible and unlocked while the settings window is open and the game has focus

The game world continues running; losing focus closes the window and restores cursor visibility and locking state

`SettingsWindowStateTests.cs` covers opening and closing, waiting for input release, focus-loss closure, and input blocking after reopening

## Installation

1. Exit the game and the standalone key-extension EXE
2. Copy `bin/SilkSongKeyExtensionMod.dll` into `<game>/BepInEx/plugins/SilkSongKeyExtensionMod/`, creating the folder if needed
3. Launch the game and confirm that `BepInEx/LogOutput.log` contains `SilkSong Key Extension` and `Input-layer mod loaded`, with no exceptions from this plugin
4. To uninstall, exit the game and remove the plugin DLL

## Interface language

Under **SilkSong Key Extension → General → Language**, choose:

- `Auto` (default): follows the game's selected language, using Chinese for `ZH`/`ZH_TW` and English otherwise; English is used until the game language is initialized
- `English`: always English
- `Chinese`: always Chinese, currently Simplified Chinese

Changes apply immediately; Auto refreshes after game-language changes approximately every half second

Groups, entry names, descriptions, and conflict reports support both languages; Configuration Manager's own buttons are not translated by this mod

Config section and key names remain unchanged, existing configuration needs no migration, and configuration comments are bilingual; edit `[General] Language` to `Auto`, `English`, or `Chinese` when configuring manually

## Default controls

| Key | Behavior |
| --- | --- |
| In-game left/right | Move; the last direction pressed wins when both are held |
| In-game up/down | Up/down |
| Keypad 4 / 7 / 0 | Horizontal / upward / downward attack; hold to maintain attack input, release to release a charged attack |
| In-game sprint or Left Shift | Sprint; hold to maintain input, release to stop |
| Keypad 3 | Downward sprint |
| Keypad 5 / 8 / 2 | Skill / Skill + Up / Skill + Down |
| Q / E | Turn left/right and attack; supports holding to charge |
| CapsLock / F | Turn left/right and sprint |
| In-game harpoon or Left Ctrl | Harpoon |
| In-game quick map or Keypad 9 | Quick map |
| In-game inventory key or End | Open or close the inventory |

Other actions retain their native bindings; only the inventory shortcut stays active inside the inventory. Mappings are suspended in other menus, while paused, and when unfocused, preserving native menu input without changing or saving game bindings

Turnaround actions first supply the direction, then wait for the default 20ms before issuing the action; game updates advance the wait without Sleep

Very short taps still produce at least 16ms of action input; the direction is retained during the attack-release frame so charged attacks can read it, then physical direction input is restored on the next frame

## Independent feature switches

Use **F1 → SilkSong Key Extension → Features** in Configuration Manager to enable or disable individual features; all switches default to enabled, changes apply immediately, and saved Keys bindings are preserved

| Setting | Scope |
| --- | --- |
| ExtraBindings | Extra horizontal attack and skill bindings, plus alternate sprint, harpoon, quick-map, and inventory bindings; native bindings remain available when disabled |
| LastDirectionWins | Gives the most recently pressed horizontal direction priority; when disabled, both inputs pass to the game |
| DirectionalAttacks | Upward/downward attack combinations |
| DirectionalSkills | Skill + Up / Skill + Down combinations |
| DownDash | Down + sprint |
| TurnAttack | Left/right turnaround attacks |
| TurnDash | Left/right turnaround sprints |

To add only a downward-attack key, disable ExtraBindings, LastDirectionWins, DirectionalSkills, DownDash, TurnAttack, and TurnDash, keep DirectionalAttacks enabled, and set Keys/UpAttack to None

Disabling a turnaround feature cancels pending or held turnaround actions and restores current directional input; disabled bindings do not trigger extra actions or participate in conflict checks, but a physical key can still trigger its native game binding

ExtraBindings controls only extra input; native keyboard input always remains available, and directional combinations and turnaround features can be used independently

Actions untouched by enabled features pass directly to the native input flow; LastDirectionWins is independent of turnaround actions, so disabling it does not break the direction requested by a turnaround action

## Custom bindings and reading native controls

Launching the updated mod adds `[Keys]` entries to `BepInEx/config/io.github.misaka.silksongkeyextension.cfg`, using the defaults above while preserving existing Enabled and TurnDelayMs values

In Configuration Manager, select **SilkSong Key Extension → Keys** to change bindings live, or exit the game and edit the configuration file:

```ini
[Keys]
DownAttack = J
NeedleAlternate = LeftControl
InventoryAlternate = End
UpAttack = U
DashAlternate = LeftShift
TurnAttackLeft = Q
TurnAttackRight = E
MapAlternate = None
```

`Keypad0` means numeric keypad 0, `Alpha0` means number-row 0, and `LeftControl` means Left Ctrl; `None` disables only that extra binding, and alternate keys can be set independently

Each entry accepts one key rather than a multi-key shortcut; assigning the same key to multiple actions triggers them together

### Binding conflict warnings

In Configuration Manager, open **SilkSong Key Extension → Binding conflicts → Report** to view results

For example, assigning J to both downward attack and alternate sprint reports `J: Mod/DownAttack ↔ Mod/DashAlternate`; assigning Space to downward attack while Space remains bound to Jump reports a native Jump conflict

Warnings do not change bindings, block input, or request confirmation; keep the bindings, change the extra or native bindings, or set unwanted extra bindings to None

`[General] ShowBindingConflicts = false` disables warnings

Checks run every half second outside the input patch and refresh after configuration or native-binding changes; warnings are logged only when results change, with a notification when conflicts clear

Equivalent primary/alternate bindings and compatible native bindings are excluded; native key combinations are marked as potential conflicts that apply when their keys are held together, and number-row keys are distinct from keypad keys

Native keyboard bindings always participate in checks; menu-only actions, other mods' shortcuts, and operating-system shortcuts are excluded

Before game input initializes, only internal mod conflicts are checked and the interface indicates that native input is not ready

Each frame reads the current HeroActions keyboard binding sources directly, including native multi-key bindings, rather than reading previous-frame action states that may contain mod output

Changing direction, attack, sprint, skill, harpoon, quick-map, or inventory bindings in game takes effect automatically; **extra Keys bindings remain active**, without reconfiguring the output of combination actions

The follow-native-bindings switch has been removed and its old configuration value no longer affects behavior; horizontal attacks and skills always retain native bindings, with mod bindings providing extra input

Primary direction, sprint, harpoon, quick-map, and inventory bindings come from the game; legacy configuration values are retained only for compatibility

Mouse, controller, jumping, and other actions outside the mod's scope remain under game control; the mod does not modify saved game bindings and suspends extra mappings during native key capture. `InventoryAlternate` adds input to `HeroActions.OpenInventory` during gameplay and while `isInventoryOpen` is true. Set it to `None` to disable the alternate key

`[General] Enabled` is the master switch, and `TurnDelayMs` controls turnaround waiting time; neither requires rebuilding

## Build and test

No NuGet download or new .NET SDK is required; the build uses the local Visual Studio C# compiler and reference assemblies from the installed game:

```powershell
.\mod\build.ps1 -GameDir 'D:\APP\Steam\steamapps\common\Hollow Knight Silksong'
```

Output is written to `mod/bin/`; the script only writes inside this repository and **does not install the plugin or modify the game directory**

If Visual Studio cannot be located automatically, use `-Compiler` to specify `csc.exe`

- `InputModelTests.cs` covers holding/releasing inputs, downward-attack release direction, turnaround actions, direction overrides and resets, native/custom input merging, shared-key release, and native-input updates without launching the game
- `FeatureSetTests.cs` covers independent feature switches, preserving native input, disabling direction priority, cancelling pending/held turnaround actions, and returning control to native input when all features are disabled
- `LocalizationTests.cs` covers game-language parsing, manual overrides, runtime language switching, complete English descriptions for configuration entries, and bilingual conflict formatting

In-game verification is still required for normal and Architect charged downward attacks, short/long sprints with native sprint and Left Shift, Q/E/F/Caps turning and release behavior, and recovery after menus, scene changes, and focus loss

Other input-related plugins may conflict and require testing; do not run the standalone EXE at the same time

## Input integration

Harmony adds a prefix to `InControl.PlayerAction.UpdateBindings` in the actual game assemblies, limited to the current `GameManager.inputHandler.inputActions`

Ordinary actions retain the game's input flow, with extra bindings supplying actions as needed rather than replacing native attacks or skills; horizontal direction is temporarily replaced only during turnaround actions or last-direction priority

Native keyboard sources are read separately through `KeyBindingSource.GetState` to avoid suppression by the `GetValue` patch; the original system continues handling `WasPressed`, `WasReleased`, movement axes, and game action restrictions

There is no Windows global keyboard hook, simulated keystroke injection, window-title query, or separate polling thread

Game updates may change interfaces; rebuilding verifies reference compatibility only, so Harmony patches and actual controls must still be checked in game

The DLL does not include game code or game dependencies
