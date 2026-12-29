using System;
using System.Collections.Generic;
using SilkSongKeyExtensionMod;

internal static class ConflictDetectorTests{
    private static BindingInfo Bind(string key, string name, bool native = false, BindingEffect? effect = null)
        => new BindingInfo { Id = native ? null : name, Key = key, Label = (native ? "游戏/" : "Mod/") + name,
            Native = native, Effect = effect ?? ConflictDetector.EffectFor(name) };
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static void Count(int expected, params BindingInfo[] bindings)
        => Check(ConflictDetector.Find(bindings).Count == expected, "Unexpected conflicts: " + string.Join("; ", ConflictDetector.Find(bindings)));

    public static void Main(){
        Count(1, Bind("J", "DownAttack"), Bind("J", "Dash"));
        Count(0, Bind("None", "DownAttack"), Bind("None", "Dash"));
        Count(0, Bind("J", "Dash"), Bind("J", "DashAlternate"));
        Count(0, Bind("K", "Needle"), Bind("K", "NeedleAlternate"));
        Count(0, Bind("End", "InventoryAlternate"), Bind("End", "openInventory", true, BindingEffect.Inventory));
        Count(1, Bind("End", "InventoryAlternate"), Bind("End", "MapAlternate"));
        Count(1, Bind("End", "InventoryAlternate"), Bind("End", "Jump", true));
        Count(0, Bind("None", "InventoryAlternate"), Bind("End", "Jump", true));
        Count(0, Bind("Keypad4", "Attack"), Bind("Pad4", "Attack", true));
        Count(0, Bind("J", "DownAttack"), Bind("J", "Attack", true));
        Count(1, Bind("Q", "TurnAttackLeft"), Bind("Q", "Attack", true));
        Count(1, Bind("F", "TurnDashRight"), Bind("F", "Dash", true));
        Count(0, Bind("Q", "TurnAttackLeft"), Bind("Q", "Left", true));
        Count(1, Bind("Space", "DownAttack"), Bind("Space", "Jump", true));
        Count(1, Bind("Keypad0", "DownAttack"), Bind("Pad0", "Dash", true));
        Count(1, Bind("Alpha1", "DownAttack"), Bind("Key1", "Dash", true));
        Count(1, Bind("LeftShift", "Dash"), Bind("Shift", "Jump", true));
        Count(0, Bind("LeftShift", "Dash"), Bind("RightShift", "Jump", true));
        Count(0, Bind("J", "Attack", true), Bind("J", "Jump", true));
        Count(1, Bind("A", "Left"), Bind("A", "Right"));
        Count(1, Bind("Keypad0", "DownAttack"), Bind("Pad0", "Dash", true), Bind("Pad0", "Dash", true));
        var combo = Bind("J", "Jump", true); combo.Condition = "Control+J";
        var messages = ConflictDetector.Find(new[] { Bind("J", "DownAttack"), combo });
        Check(messages.Count == 1 && messages[0].Contains("Control+J"), "Conditional combos must be explained");

        var defaults = new List<BindingInfo>();
        string[] names = { "Left", "Right", "Up", "Down", "Attack", "UpAttack", "DownAttack", "Dash", "DashAlternate",
            "DownDash", "Skill", "UpSkill", "DownSkill", "TurnAttackLeft", "TurnAttackRight", "TurnDashLeft", "TurnDashRight",
            "Needle", "NeedleAlternate", "Map", "MapAlternate", "InventoryAlternate" };
        string[] keys = { "A", "D", "W", "S", "Keypad4", "Keypad7", "Keypad0", "Keypad6", "LeftShift", "Keypad3",
            "Keypad5", "Keypad8", "Keypad2", "Q", "E", "CapsLock", "F", "K", "LeftControl", "Tab", "Keypad9", "End" };
        for (int i = 0; i < names.Length; i++) defaults.Add(Bind(keys[i], names[i]));
        defaults.Add(Bind("Pad4", "Attack", true)); defaults.Add(Bind("Pad6", "Dash", true));
        Check(ConflictDetector.Find(defaults).Count == 0, "Existing default mappings must not conflict");
        defaults[6].Key = "Space";
        defaults.Add(Bind("Space", "Jump", true));
        Check(ConflictDetector.Find(defaults).Count == 1, "Updated key must refresh diagnostics");
        defaults[6].Key = "None";
        Check(ConflictDetector.Find(defaults).Count == 0, "Unbinding must clear diagnostics");

        var down = Bind("J", "DownAttack");
        var dash = Bind("J", "Dash");
        var detail = ConflictDetector.FindDetails(new[] { down, dash });
        var index = ConflictDetector.IndexByBinding(detail, false);
        Check(index.Count == 2 && index["DownAttack"].Contains("Mod/Dash") &&
            index["Dash"].Contains("Mod/DownAttack"), "Both conflicting buttons must show the other action");
        down.Label = "Mod/下劈";
        dash.Label = "Mod/冲刺";
        index = ConflictDetector.IndexByBinding(ConflictDetector.FindDetails(new[] { down, dash }, true), true);
        Check(index.ContainsKey("DownAttack") && index["DownAttack"].Contains("冲刺"),
            "Localized labels must not change stable config IDs");
        var jump = Bind("J", "Jump", true);
        jump.Id = "Jump"; 
        index = ConflictDetector.IndexByBinding(ConflictDetector.FindDetails(new[] { down, jump }), false);
        Check(index.Count == 1 && index["DownAttack"].Contains("Jump") && !index.ContainsKey("Jump"),
            "Native conflicts mark only the affected mod button");
        Check(ConflictDetector.FindDetails(new[] { down, jump })[0].Involves("DownAttack"), "Stable per-row lookup");
        down.Key = "K";
        index = ConflictDetector.IndexByBinding(ConflictDetector.FindDetails(new[] { down, jump }), false);
        Check(index.Count == 0, "Resolving a conflict must clear all red button markers");
        var hotkey = Bind("Space", "SettingsHotkey");
        jump.Key = "Space";
        index = ConflictDetector.IndexByBinding(ConflictDetector.FindDetails(new[] { hotkey, jump }), false);
        Check(index.ContainsKey("SettingsHotkey"), "The window hotkey must support inline conflicts too");
        down.Key = "J";
        dash.Key = "J";
        var duplicate = Bind("J", "Dash");
        duplicate.Label = dash.Label;
        index = ConflictDetector.IndexByBinding(ConflictDetector.FindDetails(new[] { down, dash, duplicate }), false);
        Check(!index["DownAttack"].Contains("\n"), "Repeated equivalent sources must not duplicate inline messages");
        Console.WriteLine("Binding conflict tests passed");
    }
}
