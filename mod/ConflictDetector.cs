using System;
using System.Collections.Generic;

namespace SilkSongKeyExtensionMod{
    [Flags]
    public enum BindingEffect { None = 0, Left = 1, Right = 2, Up = 4, Down = 8,
        Attack = 16, Dash = 32, Skill = 64, Needle = 128, Map = 256, Inventory = 512 }

    public sealed class BindingInfo{
        public string Key, Label, Condition, Id;
        public BindingEffect Effect;
        public bool Native;
    }

    public sealed class BindingConflict{
        public BindingInfo First, Second;
        public string Key;
        public string Text(bool chinese){
            var native = First.Native ? First : Second.Native ? Second : null;
            string condition = native != null && !string.IsNullOrEmpty(native.Condition) ?
                (chinese ? "（游戏组合键 " + native.Condition + " 同时满足时）" :
                    " (when game combo " + native.Condition + " is also satisfied)") : "";
            return Key + ": " + First.Label + " ↔ " + Second.Label + condition;
        }
        public bool Involves(string id) => !string.IsNullOrEmpty(id) &&
            (!First.Native && First.Id == id || !Second.Native && Second.Id == id);
    }

    public static class ConflictDetector{
        public static Dictionary<string, string> IndexByBinding(IList<BindingConflict> conflicts, bool chinese){
            var index = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (var conflict in conflicts)
            foreach (var binding in new[] { conflict.First, conflict.Second }){
                if (binding.Native || string.IsNullOrEmpty(binding.Id)) continue;
                SortedSet<string> messages;
                if (!index.TryGetValue(binding.Id, out messages))
                    index.Add(binding.Id, messages = new SortedSet<string>(StringComparer.Ordinal));
                messages.Add(conflict.Text(chinese));
            }
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in index) result.Add(pair.Key, string.Join("\n", pair.Value));
            return result;
        }
        private static readonly string[] Modifiers = { "Shift", "Control", "Alt", "Command" };
        public static BindingEffect EffectFor(string name){
            switch (name){
                case "Left": return BindingEffect.Left;
                case "Right": return BindingEffect.Right;
                case "Up": return BindingEffect.Up;
                case "Down": return BindingEffect.Down;
                case "Attack": return BindingEffect.Attack;
                case "Dash": case "DashAlternate": return BindingEffect.Dash;
                case "Skill": return BindingEffect.Skill;
                case "Needle": case "NeedleAlternate": return BindingEffect.Needle;
                case "Map": case "MapAlternate": return BindingEffect.Map;
                case "InventoryAlternate": return BindingEffect.Inventory;
                case "UpAttack": return BindingEffect.Up | BindingEffect.Attack;
                case "DownAttack": return BindingEffect.Down | BindingEffect.Attack;
                case "UpSkill": return BindingEffect.Up | BindingEffect.Skill;
                case "DownSkill": return BindingEffect.Down | BindingEffect.Skill;
                case "DownDash": return BindingEffect.Down | BindingEffect.Dash;
                case "TurnAttackLeft": return BindingEffect.Left | BindingEffect.Attack;
                case "TurnAttackRight": return BindingEffect.Right | BindingEffect.Attack;
                case "TurnDashLeft": return BindingEffect.Left | BindingEffect.Dash;
                case "TurnDashRight": return BindingEffect.Right | BindingEffect.Dash;
                default: return BindingEffect.None;
            }
        }

        // Unity and InControl use different names for number/keypad keys
        public static string CanonicalKey(string key){
            if (key.StartsWith("Keypad", StringComparison.Ordinal)) key = "Pad" + key.Substring(6);
            else if (key.StartsWith("Alpha", StringComparison.Ordinal)) key = "Key" + key.Substring(5);
            switch (key){
                case "PadSubtract": return "PadMinus";
                case "PadAdd": return "PadPlus";
                case "PadDecimal": return "PadPeriod";
                case "PadReturn": return "PadEnter";
                case "LeftMeta": case "LeftApple": case "LeftWindows": return "LeftCommand";
                case "RightMeta": case "RightApple": case "RightWindows": return "RightCommand";
                default: return key;
            }
        }

        private static bool SameKey(string a, string b){
            a = CanonicalKey(a); b = CanonicalKey(b);
            if (a == b) return true;
            // InControl also supports either-side modifiers
            foreach (string modifier in Modifiers)
                if (a == modifier && (b == "Left" + modifier || b == "Right" + modifier) ||
                    b == modifier && (a == "Left" + modifier || a == "Right" + modifier)) return true;
            return false;
        }

        public static List<string> Find(IList<BindingInfo> bindings, bool chinese = false){
            var messages = new List<string>();
            foreach (var conflict in FindDetails(bindings, chinese)) messages.Add(conflict.Text(chinese));
            return messages;
        }

        public static List<BindingConflict> FindDetails(IList<BindingInfo> bindings, bool chinese = false){
            var messages = new SortedDictionary<string, BindingConflict>(StringComparer.Ordinal);
            for (int i = 0; i < bindings.Count; i++)
            for (int j = i + 1; j < bindings.Count; j++){
                var a = bindings[i]; var b = bindings[j];
                if (string.IsNullOrEmpty(a.Key) || string.IsNullOrEmpty(b.Key) ||
                    a.Key == "None" || b.Key == "None" || a.Native && b.Native || !SameKey(a.Key, b.Key)) continue;
                if (!a.Native && !b.Native && a.Effect != BindingEffect.None && a.Effect == b.Effect) continue;
                var native = a.Native ? a : b.Native ? b : null;
                var custom = a.Native ? b : a;
                bool bypassesTurnDelay = native != null &&
                    (custom.Effect & (BindingEffect.Left | BindingEffect.Right)) != 0 &&
                    (native.Effect & (BindingEffect.Attack | BindingEffect.Dash)) != 0;
                // A down-attack bound to the native attack key is intentional
                if (native != null && native.Effect != BindingEffect.None &&
                    (custom.Effect & native.Effect) == native.Effect && !bypassesTurnDelay) continue;
                var conflict = new BindingConflict { First = a, Second = b, Key = CanonicalKey(custom.Key) };
                messages[conflict.Text(chinese)] = conflict;
            }
            return new List<BindingConflict>(messages.Values);
        }
    }
}
