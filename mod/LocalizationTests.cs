using System;
using SilkSongKeyExtensionMod;

internal static class LocalizationTests{
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static bool Ascii(string text){ 
        foreach (char c in text) if (c > 127) return false; return true; 
    }
    public static void Main(){
        foreach (string code in new[] { "ZH", "ZH_TW", "zh-CN", "zh-Hant", "Chinese" })
            Check(LocalText.Resolve(InterfaceLanguage.Auto, code), "Auto should use Chinese for " + code);
        foreach (string code in new[] { "EN", "JA", "FR", "DE", "KO", "ES", "", null })
            Check(!LocalText.Resolve(InterfaceLanguage.Auto, code), "Auto should fall back to English for " + code);
        Check(!LocalText.Resolve(InterfaceLanguage.English, "ZH"), "Manual English overrides game Chinese");
        Check(LocalText.Resolve(InterfaceLanguage.Chinese, "EN"), "Manual Chinese overrides game English");
        LocalText.SetLanguage(InterfaceLanguage.Auto, "ZH");
        Check(LocalText.Label("DownAttack") == "下劈", "Chinese labels");
        Check(LocalText.SetLanguage(InterfaceLanguage.Auto, "EN"), "Live game language changes");
        Check(LocalText.Label("DownAttack") == "Downward attack", "English labels");
        Check(!LocalText.SetLanguage(InterfaceLanguage.Auto, "FR"), "Same effective language needs no metadata rebuild");
        LocalText.SetLanguage(InterfaceLanguage.English, "ZH_TW");

        string[][] actions = {
            new[]{"Attack", "攻击", "Attack"}, new[]{"Dash", "冲刺", "Sprint"},
            new[]{"Super Dash", "飞针", "Harpoon"}, new[]{"Quick Map", "快速地图", "Quick map"},
            new[]{"Quick Cast", "技能/工具", "Skill/Tool"}, new[]{"Cast", "缚丝", "Bind"},
            new[]{"Dream Nail", "织忆弦针", "Needolin"}, new[]{"dream_nail", "织忆弦针", "Needolin"},
            new[]{"openInventory", "物品栏", "Inventory"}, new[]{"openInventoryMap", "地图", "Map"},
            new[]{"openInventoryJournal", "日志", "Journal"}, new[]{"openInventoryTools", "纹章", "Crest"},
            new[]{"openInventoryQuests", "任务", "Tasks"}, new[]{"Taunt", "挑战", "Challenge"},
            new[]{"Pause", "暂停", "Pause"}, new[]{"Left", "左", "Left"}, new[]{"Right", "右", "Right"},
            new[]{"Up", "上", "Up"}, new[]{"Down", "下", "Down"}
        };
        foreach (bool zh in new[]{true, false}){
            LocalText.SetLanguage(zh ? InterfaceLanguage.Chinese : InterfaceLanguage.English, null);
            foreach (var action in actions)
                Check(LocalText.NativeLabel(action[0]) == action[zh ? 1 : 2], "Native action " + action[0]);
            Check(LocalText.NativeLabel("Custom Action") == "Custom Action", "Unknown action names are preserved");
            Check(LocalText.Label("UpSkill") == (zh ? "技能+上" : "Skill + Up") &&
                LocalText.Label("DownSkill") == (zh ? "技能+下" : "Skill + Down"), "Directional skills");
            Check(LocalText.Label("InventoryAlternate") == (zh ? "物品栏备用键" : "Alternate inventory") &&
                LocalText.DefaultKeyCaption("End").Contains("End"), "Inventory key labels");
            Check(LocalText.KeysHelp.Contains("None"), "Shared key help");
            Check(LocalText.DefaultKeyCaption("Keypad7").Contains(zh ? "小键盘 7" : "Keypad 7") &&
                LocalText.DefaultKeyCaption("LeftControl").Contains(zh ? "左 Ctrl" : "Left Ctrl") &&
                LocalText.DefaultKeyCaption("Return").Contains("Enter") &&
                LocalText.DefaultKeyCaption("Q").Contains("Q"), "Default key captions");
        }

        string[][] groups = {
            new[]{"General", "Language", "SettingsHotkey", "Enabled", "TurnDelayMs", "ShowBindingConflicts"},
            new[]{"Features", "ExtraBindings", "LastDirectionWins", "DirectionalAttacks", "DirectionalSkills", "DownDash", "TurnAttack", "TurnDash"},
            new[]{"Keys", "Left", "Right", "Up", "Down", "Attack", "UpAttack", "DownAttack", "Dash", "DashAlternate", "DownDash",
                "Skill", "UpSkill", "DownSkill", "TurnAttackLeft", "TurnAttackRight", "TurnDashLeft", "TurnDashRight", "Needle", "NeedleAlternate", "Map", "MapAlternate", "InventoryAlternate"},
            new[]{"Binding conflicts", "Report"}, new[]{"Native bindings", "GameBindings"}
        };
        foreach (var group in groups){
            Check(Ascii(LocalText.Category(group[0])), "English categories must not contain Chinese");
            for (int i = 1; i < group.Length; i++){
                string description = LocalText.EnglishDescription(group[0], group[i]);
                Check(!string.IsNullOrWhiteSpace(description) && Ascii(description), "Every setting must have an English explanation: " + group[i]);
                if (group[0] == "Features") Check(!description.Contains("Default"), "Keep defaults on Keys");
                if (group[i] != "Language") Check(Ascii(LocalText.Label(group[i])), "English setting labels");
            }
        }
        var pair = new[] {
            new BindingInfo { Key = "J", Label = "Mod/Downward attack", Effect = BindingEffect.Down | BindingEffect.Attack },
            new BindingInfo { Key = "J", Label = "Game/Jump", Native = true, Condition = "Control+J" }
        };
        Check(ConflictDetector.Find(pair, false)[0].Contains("when game combo Control+J"), "English conflict conditions");
        Check(ConflictDetector.Find(pair, true)[0].Contains("同时满足时"), "Chinese conflict conditions");
        Console.WriteLine("Localization tests passed");
    }
}
