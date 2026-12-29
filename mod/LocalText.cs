using System;
using System.Collections.Generic;

namespace SilkSongKeyExtensionMod{
    public enum InterfaceLanguage { Auto, English, Chinese }

    public static class LocalText{
        public static bool IsChinese { get; private set; }
        public static bool Resolve(InterfaceLanguage choice, string gameLanguage){
            if (choice == InterfaceLanguage.Chinese) return true;
            if (choice == InterfaceLanguage.English) return false;
            string code = (gameLanguage ?? "").Replace('-', '_').ToUpperInvariant();
            return code == "ZH" || code.StartsWith("ZH_") || code == "CHINESE";
        }
        public static bool SetLanguage(InterfaceLanguage choice, string gameLanguage){
            bool next = Resolve(choice, gameLanguage);
            if (next == IsChinese) return false;
            IsChinese = next;
            return true;
        }
        public static string Pick(string chinese, string english) => IsChinese ? chinese : english;
        public static string KeysHelp => Pick(
            "点击当前按键可改绑。选择 None 只禁用该扩展键，游戏原生按键仍然生效",
            "Click a key to rebind it. None disables only that extra key. In-game bindings stay active");

        public static string DefaultKeyCaption(string key){
            string display = key;
            if (key.StartsWith("Keypad", StringComparison.Ordinal))
                display = Pick("小键盘 ", "Keypad ") + key.Substring(6);
            else if (key == "LeftControl") display = Pick("左 Ctrl", "Left Ctrl");
            else if (key == "LeftShift") display = Pick("左 Shift", "Left Shift");
            else if (key == "CapsLock") display = "Caps Lock";
            else if (key == "Return") display = "Enter";
            return Pick("默认（" + display + "）", "Default (" + display + ")");
        }

        public static string Category(string category){
            if (!IsChinese) return category;
            switch (category) {
                case "General": return "常规";
                case "Keys": return "按键绑定";
                case "Features": return "功能开关";
                case "Binding conflicts": return "按键冲突";
                case "Native bindings": return "游戏原生键位";
                default: return category;
            }
        }
        // Stable config IDs are intentionally not translated
        private static readonly Dictionary<string, string[]> Labels = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) {
            {"Language", new[]{"Language / 语言", "Language / 语言"}},
            {"SettingsHotkey", new[]{"独立设置窗口快捷键", "Settings window hotkey"}},
            {"Enabled", new[]{"启用 Mod", "Enable mod"}},
            {"TurnDelayMs", new[]{"回身等待（毫秒）", "Turnaround delay (ms)"}},
            {"ShowBindingConflicts", new[]{"显示按键冲突", "Show binding conflicts"}},
            {"Report", new[]{"冲突报告", "Conflict report"}},
            {"GameBindings", new[]{"当前游戏绑定", "Current game bindings"}},
            {"ExtraBindings", new[]{"普通扩展键位", "Extra bindings"}},
            {"LastDirectionWins", new[]{"左右后按优先", "Last direction wins"}},
            {"DirectionalAttacks", new[]{"上/下劈组合键", "Directional attacks"}},
            {"DirectionalSkills", new[]{"上下技能/工具组合键", "Directional skills"}},
            {"TurnAttack", new[]{"回身劈", "Turnaround attacks"}},
            {"TurnDash", new[]{"回身冲刺", "Turnaround sprints"}},
            {"Left", new[]{"左", "Left"}}, {"Right", new[]{"右", "Right"}},
            {"Up", new[]{"上", "Up"}}, {"Down", new[]{"下", "Down"}},
            {"Attack", new[]{"横劈", "Horizontal attack"}}, {"UpAttack", new[]{"上劈", "Upward attack"}},
            {"DownAttack", new[]{"下劈", "Downward attack"}}, {"Dash", new[]{"冲刺", "Sprint"}},
            {"DashAlternate", new[]{"冲刺备用键", "Alternate sprint"}}, {"DownDash", new[]{"下冲", "Downward sprint"}},
            {"Skill", new[]{"技能", "Skill"}}, {"UpSkill", new[]{"技能+上", "Skill + Up"}},
            {"DownSkill", new[]{"技能+下", "Skill + Down"}},
            {"TurnAttackLeft", new[]{"向左回身劈", "Turn left and attack"}},
            {"TurnAttackRight", new[]{"向右回身劈", "Turn right and attack"}},
            {"TurnDashLeft", new[]{"向左回身冲刺", "Turn left and sprint"}},
            {"TurnDashRight", new[]{"向右回身冲刺", "Turn right and sprint"}},
            {"Needle", new[]{"飞针", "Harpoon"}}, {"NeedleAlternate", new[]{"飞针备用键", "Alternate harpoon"}},
            {"Map", new[]{"快速地图", "Quick map"}}, {"MapAlternate", new[]{"快速地图备用键", "Alternate quick map"}},
            {"InventoryAlternate", new[]{"物品栏备用键", "Alternate inventory"}}
        };
        // InControl names can contain spaces or underscores (e.g. Dream Nail).
        private static readonly Dictionary<string, string[]> NativeLabels = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase) {
            {"Attack", new[]{"攻击", "Attack"}},
            {"Jump", new[]{"跳跃", "Jump"}},
            {"DreamNail", new[]{"织忆弦针", "Needolin"}},
            {"Cast", new[]{"缚丝", "Bind"}},
            {"QuickCast", new[]{"技能/工具", "Skill/Tool"}},
            {"OpenInventory", new[]{"物品栏", "Inventory"}},
            {"OpenInventoryMap", new[]{"地图", "Map"}},
            {"OpenInventoryJournal", new[]{"日志", "Journal"}},
            {"OpenInventoryTools", new[]{"纹章", "Crest"}},
            {"OpenInventoryQuests", new[]{"任务", "Tasks"}},
            {"Pause", new[]{"暂停", "Pause"}},
            {"Taunt", new[]{"挑战", "Challenge"}}
        };
        public static string NativeLabel(string name){
            string id = name.Replace(" ", "").Replace("_", "");
            string[] pair;
            if (NativeLabels.TryGetValue(id, out pair)) return pair[IsChinese ? 0 : 1];
            if (id.Equals("SuperDash", StringComparison.OrdinalIgnoreCase)) return Label("Needle");
            if (id.Equals("QuickMap", StringComparison.OrdinalIgnoreCase)) return Label("Map");
            return Labels.ContainsKey(id) ? Label(id) : name;
        }

        public static string Label(string id){
            string[] pair;
            return Labels.TryGetValue(id, out pair) ? pair[IsChinese ? 0 : 1] : id;
        }
        private static readonly Dictionary<string, string> Descriptions = new Dictionary<string, string> {
            {"Native bindings.GameBindings", "Read-only bindings from the game's current settings. Edit them in the game's controls menu. Refreshes every half second. In-game bindings always remain active"},
            {"General.SettingsHotkey", "Open/close this mod's standalone settings window. Default: F2"},
            {"General.Language", "Auto follows the language selected in the game: Chinese for ZH/ZH_TW, English for all other languages. Changes apply live"},
            {"General.Enabled", "Enable gameplay key mapping. Menus keep their original bindings"},
            {"General.TurnDelayMs", "Nonblocking delay before a turnaround action"},
            {"General.ShowBindingConflicts", "Show binding conflict warnings. Warnings never change or block bindings"},
            {"Features.ExtraBindings", "Extra horizontal attack and skill keys, plus alternate sprint, harpoon, quick map and inventory keys. Turning this off disables only these extra bindings. In-game bindings always remain active. Directional combos and turnarounds remain independently available"},
            {"Features.LastDirectionWins", "When both horizontal directions are held, use the most recently pressed instead of stopping. Turn off to forward both to the game. Turnaround directions are unaffected"},
            {"Features.DirectionalAttacks", "Use a single key for an upward or downward attack"},
            {"Features.DirectionalSkills", "Use a single key for Skill + Up or Skill + Down"},
            {"Features.DownDash", "Press down and sprint with one key"},
            {"Features.TurnAttack", "Turn left or right and attack. Disabling cancels a pending or held turnaround attack"},
            {"Features.TurnDash", "Turn left or right and sprint. Disabling cancels a pending or held turnaround sprint"},
            {"Binding conflicts.Report", "Warnings only. Keep your bindings to continue using them, or choose another key / None to resolve a conflict"},
            {"Keys.Left", "Left"}, {"Keys.Right", "Right"}, {"Keys.Up", "Up"}, {"Keys.Down", "Down"},
            {"Keys.Attack", "Horizontal attack. Hold to charge; release to unleash"}, {"Keys.UpAttack", "Upward attack"},
            {"Keys.DownAttack", "Downward attack, including charged attacks"}, {"Keys.Dash", "Sprint. Release to stop"},
            {"Keys.DashAlternate", "Alternate sprint key"}, {"Keys.DownDash", "Down + sprint"},
            {"Keys.Skill", "Skill"}, {"Keys.UpSkill", "Skill + Up"}, {"Keys.DownSkill", "Skill + Down"},
            {"Keys.TurnAttackLeft", "Turn left and attack"}, {"Keys.TurnAttackRight", "Turn right and attack"},
            {"Keys.TurnDashLeft", "Turn left and sprint"}, {"Keys.TurnDashRight", "Turn right and sprint"},
            {"Keys.Needle", "Harpoon"}, {"Keys.NeedleAlternate", "Alternate harpoon key. Defaults to Left Ctrl. The in-game harpoon key stays active"},
            {"Keys.Map", "Quick map"}, {"Keys.MapAlternate", "Alternate quick map key"},
            {"Keys.InventoryAlternate", "Open or close the inventory with End by default. Choose None to disable only this extra key"}
        };
        public static string EnglishDescription(string section, string key) => Descriptions[section + "." + key];
    }
}
