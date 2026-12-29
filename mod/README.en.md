# SilkSong Key Extension

A keybinding mod for Hollow Knight: Silksong · **v0.7.7**

English | [简体中文](README.zh-CN.md)

Bind a single key to attack up or down, aim a skill or tool up or down, sprint downward, or turn around and attack or sprint. Customize your bindings and set alternate keys. With last-input priority (SOCD) enabled, holding both left and right moves you in the direction you pressed last

Enable only the features you want

## Installation

Requires the PC version of **Hollow Knight: Silksong** and a **BepInEx 5** installation suitable for Silksong. This version was built against Windows x64 and BepInEx 5.4.23.2; other environments have not been verified

The mod includes its own settings window, opened with **F2** by default. Configuration Manager is not required. If installed, it can still edit the same preferences

1. Exit the game and close the standalone key-extension EXE. **Do not run the mod and standalone EXE together.**
2. Copy `SilkSongKeyExtensionMod.dll` into the following location. Create the folder if needed:

   ```text
   Hollow Knight Silksong/
   └─ BepInEx/
      └─ plugins/
         └─ SilkSongKeyExtensionMod/
            └─ SilkSongKeyExtensionMod.dll
   ```

3. Launch the game and press **F2** to open settings. Some keyboards require **Fn + F2**. Alternatively, use Configuration Manager's shortcut (F1 by default) and find SilkSong Key Extension

Copy only the mod DLL, not test executables or game dependencies. Please verify the controls in game

## Default controls

**All numbers below refer to the numeric keypad, not the number row above the letters.** You can rebind them if your keyboard has no keypad

| Key | Action |
| --- | --- |
| In-game left / right | Move left/right; the last direction pressed wins when both are held |
| In-game up / down | Up / down |
| Keypad 4 | Horizontal attack |
| Keypad 7 / 0 | Upward / downward attack |
| In-game sprint or Left Shift | Sprint |
| Keypad 3 | Down + sprint |
| Keypad 5 | Skill/Tool |
| Keypad 8 / 2 | Skill + Up / Skill + Down |
| Q / E | Turn left/right and attack |
| CapsLock / F | Turn left/right and sprint |
| In-game harpoon or Left Ctrl | Harpoon |
| In-game quick map or Keypad 9 | Quick map |
| In-game inventory key or End | Open or close the inventory |

Holding an attack key keeps attack input held; releasing it releases the input so the game can handle charged attacks, including the Architect Crest's charged downward attack. Sprint input also follows your press and release. Actual movement, distance, and available actions depend on the game, equipped crest, and current state. The mod does not provide automatic rapid-fire attacks

Turnaround keys first supply a direction, then perform the action. Hold to maintain attack or sprint input; release to restore your current movement direction. The default turnaround delay is **20ms**, adjustable under **General**. Very short taps retain at least approximately **16ms** of action input; actual timing follows game updates

Jumping, tool controls, and other actions not listed above keep their in-game bindings. Only the inventory shortcut stays active inside the inventory. Extra mappings pause in other menus, while paused or unfocused, and while the game is listening for a new binding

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

The mod lets you rebind these controls; if you changed the native movement keys or mod turnaround keys, use those bindings instead and make sure the relevant turnaround feature is enabled

## Customize your keys

Press **F2** to open the standalone window. Change **Settings window hotkey** under General to choose another shortcut. Press the shortcut again, press Esc, or click Close to exit. During key capture, Esc cancels capture first; press it again to close the window

Click a key button and press the new key. Choose `None` to clear an extra binding. The button on the right shows the default key. Click it to restore that binding. The window hotkey has no unbind button so the window stays accessible. If you set it to None in the cfg file, restore `SettingsHotkey = F2` there

Press F2 to use the mouse without pausing. The game keeps running while the window blocks player controls. Close the window and release held keys to resume control. Losing focus closes the window

In F2, use **Features** to turn features on or off and **Keys** to change their bindings. For WASD movement, assign those directions in the game controls menu

- Set directions and primary sprint, harpoon, quick map and inventory keys in the game. Set alternate keys in the mod. The alternate harpoon key defaults to Left Ctrl. Updates preserve your saved bindings
- Press `End` again to close the inventory. The in-game key is still valid
- Select `None` to disable an extra binding. This does not remove an in-game binding
- Each entry selects one key. Directional combos are handled automatically; you do not need to specify the game's direction keys.
- Assigning one key to several actions may trigger them together. Check the conflict report when making changes

**In-game bindings always remain active; mod bindings are additional inputs only.** When you change attack, direction, sprint, or other supported keys in the game's controls menu, the mod reads the new bindings automatically. In-game bindings and extra mod bindings remain available together. **You do not need to change the game's attack key to Keypad 4 or its movement keys to WASD** 

To disable an extra binding, select `None` or turn off its feature.

## View in-game bindings

Open **Native bindings** in the F2 window to see the game's current bindings for movement, attack, sprint, skill/tool, harpoon, quick map, inventory map, jump, and other gameplay actions. Keyboard bindings and mouse/controller bindings are shown separately; keyboard actions without bindings are marked **Unbound**.

This page is read-only. Change bindings in the game's controls menu; the list refreshes within approximately half a second. Before game input initializes, it shows a waiting message.

## Feature switches

Open **Features**. All switches are enabled by default. Turning a feature off does not erase its saved keys.

| Switch | What it controls |
| --- | --- |
| Extra bindings (`ExtraBindings`) | Extra attack and skill keys plus alternate sprint, harpoon, quick map, and inventory keys; disabling removes only these extra inputs and leaves native bindings active |
| Last direction wins (`LastDirectionWins`) | Whether the last horizontal direction takes priority when both are held; disabling leaves both inputs for the game to handle |
| Directional attacks (`DirectionalAttacks`) | Upward/downward attack combos |
| Upward/downward skills and tools (`DirectionalSkills`) | Skill + Up and Skill + Down |
| Downward sprint (`DownDash`) | Down + sprint |
| Turnaround attacks (`TurnAttack`) | Left/right turnaround attacks |
| Turnaround sprints (`TurnDash`) | Left/right turnaround sprints |

**Only want a downward attack key?** Turn off every switch except **Directional attacks**, then set **Upward attack** to `None` under **Keys**. Your in-game controls remain available, with just the downward attack binding added

Disabling Extra bindings disables only that group of additional inputs. In-game bindings remain active

## Interface language

Open **General → Language / 语言**:

| Option | Interface language |
| --- | --- |
| `Auto` (default) | Simplified Chinese when the game uses Simplified or Traditional Chinese; English for other game languages |
| `English` | Always English |
| `Chinese` | Always Simplified Chinese |

Changes apply live. Auto also follows language changes made in the game. English is used temporarily before the game's language is available. This setting changes this mod's interface, not Configuration Manager's own buttons.

## Binding conflict warnings

Open **Binding conflicts → Conflict report**. The report checks duplicate mod bindings and potential conflicts with in-game actions, such as assigning both downward attack and jump to Space.

The report turns **red** when conflicts are found and returns to its normal color when they are resolved. Warnings **do not change bindings or block input**. Keep the bindings if you want that behavior, choose different keys, or select `None`. The report refreshes automatically. Other mods' shortcuts and operating-system shortcuts are not checked.

In the F2 **Keys** tab, conflicting **key buttons also turn red**, with the conflicting action listed below each entry. The settings-window hotkey in General supports the same warning. Rebinding, unbinding, or disabling a feature clears its markers as the report refreshes. Turning off **Show binding conflicts** hides these inline markers as well.

Turn off **Show binding conflicts** under **General** if you do not want warnings.

## Configuration file

The file is created after the first launch:

```text
BepInEx/config/io.github.misaka.silksongkeyextension.cfg
```

If you prefer editing the file, exit the game first. For example, to bind downward attack to J, set Left Ctrl as the alternate harpoon key and use English:

```ini
[General]
Language = English
SettingsHotkey = F2

[Keys]
DownAttack = J
NeedleAlternate = LeftControl
InventoryAlternate = End
```

These are example entries to change, not a replacement for the entire file. `Keypad0` means numeric keypad 0, `Alpha0` means number-row 0, `LeftShift` means Left Shift, and `LeftControl` means Left Ctrl. Config section and key names stay in English regardless of the interface language.

## Update, uninstall, or reset

- **Update:** Exit the game and replace the old DLL. Do not keep multiple versions installed. Existing preferences are preserved.
- **Uninstall:** Exit the game and remove `SilkSongKeyExtensionMod.dll`.
- **Reset:** Exit the game, rename this mod's `.cfg` file as a backup, and launch again to generate defaults. This resets mod preferences, not the game's own bindings.

## Troubleshooting

**F2 does nothing, or I cannot find settings**

Check that the mod loaded, try Fn + F2, and check whether `[General] SettingsHotkey` was changed or set to None. F2 opens this mod's own window; F1 requires the separate Configuration Manager plugin. You can also edit the `.cfg` file directly.

**The mod does not work**

Check the DLL location, the main enable switch, the relevant feature switch, and whether the key is set to `None`. In `BepInEx/LogOutput.log`, look for `Loading [SilkSong Key Extension 0.7.7]` and `Input-layer mod loaded`. Keep the log when reporting any exception associated with this mod.

**A key still works after I disable its binding**

It may also be an in-game binding. `None` and feature switches disable the relevant extra mod behavior. Change native bindings in the game's controls menu if needed.

**One key triggers multiple actions, or controls behave unexpectedly**

Check the conflict report and ensure the standalone EXE is closed. Other input-related mods may also conflict; their shortcuts are not covered by the report.

**Turnaround actions feel unreliable**

Adjust the turnaround delay under General. A delay that is too short may not allow the direction change to register; a longer delay makes the action respond later. When reporting a problem, include the game version, mod version, other input-related mods, keys used, and reproduction steps.
