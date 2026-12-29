using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using InControl;
using UnityEngine;

namespace SilkSongKeyExtensionMod{
    // Configuration Manager reads tags by field name; no dependency on that plugin
    internal sealed class ConfigurationManagerAttributes{
        public Action<ConfigEntryBase> CustomDrawer;
        public bool? HideDefaultButton, Browsable;
        public string Description;
        public string DispName;
        public string Category;
    }

    internal sealed class ConflictDiagnostics{
        private string report = "";
        private bool hasConflicts;
        private GUIStyle style;
        private GUIStyle conflictStyle;
        private Dictionary<string, string> perBinding = new Dictionary<string, string>();
        private sealed class NativeRow { public string Action, Keyboard, Other; }
        private readonly List<NativeRow> nativeRows = new List<NativeRow>();
        private bool nativeReady;
        public ConflictDiagnostics(ConfigFile config){
            LocalizedConfig.Bind(config, "Binding conflicts", "Report", "Runtime diagnostics",
                "仅提示，不会修改或禁止绑定。保留当前键位即表示继续使用；改为其他键或 None 可消除冲突", null, Draw);
            LocalizedConfig.Bind(config, "Native bindings", "GameBindings", "Runtime bindings",
                "显示从游戏当前设置读取的原生键位，只读。请到游戏控制设置中修改；每半秒刷新。原生键位始终有效", null,
                setting => {
                    // Configuration Manager hosts drawers in a horizontal row
                    GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
                    DrawNativeBindings();
                    GUILayout.EndVertical();
                });
        }

        public void SetConflictDetails(IList<BindingConflict> conflicts){ 
            perBinding = ConflictDetector.IndexByBinding(conflicts, LocalText.IsChinese); 
        }

        public void ClearConflictDetails() { 
            perBinding.Clear();
        }

        public string ForBinding(string id){
            string value;
            return perBinding.TryGetValue(id, out value) ? value : null;
        }

        public void RefreshNativeBindings(HeroActions actions){
            nativeRows.Clear();
            nativeReady = actions != null;
            if (!nativeReady) return;
            foreach (var action in actions.Actions){
                if (MenuOnly(action, actions) || HiddenInNativeList(action, actions)) continue;
                var keyboard = new SortedSet<string>(StringComparer.Ordinal);
                var other = new SortedSet<string>(StringComparer.Ordinal);
                foreach (var binding in action.UnfilteredBindings){
                    var key = binding as KeyBindingSource;
                    if (key != null) keyboard.Add(key.Control.ToString());
                    else other.Add(binding.Name);
                }
                string label = LocalText.NativeLabel(action.Name);
                nativeRows.Add(new NativeRow { Action = label, Keyboard = string.Join(", ", keyboard), Other = string.Join(", ", other) });
            }
        }

        public void DrawNativeBindings(){
            if (style == null) style = new GUIStyle(GUI.skin.label) { wordWrap = true };
            GUILayout.Label(LocalText.Pick("游戏原生绑定（只读）：请到游戏的控制设置修改，修改后会自动刷新",
                "In-game bindings (read-only). Change them in the game's controls menu; this list refreshes automatically"), style);
            if (!nativeReady){
                GUILayout.Label(LocalText.Pick("等待游戏输入系统初始化…", "Waiting for game input to initialize..."), style);
                return;
            }
            foreach (var row in nativeRows){
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label(row.Action, style);
                GUILayout.Label(LocalText.Pick("键盘：", "Keyboard: ") +
                    (row.Keyboard.Length == 0 ? LocalText.Pick("未绑定", "Unbound") : row.Keyboard), style);
                if (row.Other.Length > 0) GUILayout.Label(LocalText.Pick("鼠标/手柄：", "Mouse/controller: ") + row.Other, style);
                GUILayout.EndVertical();
            }
        }

        // Hide Evade and internal inventory gestures from the player-facing list only
        // Their bindings and conflict detection remain unchanged
        private static bool HiddenInNativeList(PlayerAction action, HeroActions a) =>
            action == a.Evade || action == a.SwipeInventoryMap || action == a.SwipeInventoryJournal ||
            action == a.SwipeInventoryTools || action == a.SwipeInventoryQuests;

        private static bool MenuOnly(PlayerAction action, HeroActions a) =>
            action == a.MenuSubmit || action == a.MenuCancel || action == a.MenuExtra || action == a.MenuSuper ||
            action == a.PaneLeft || action == a.PaneRight || action == a.RsLeft || action == a.RsRight ||
            action == a.RsUp || action == a.RsDown;

        private void Draw(ConfigEntryBase setting){
            DrawReport();
        }

        public void DrawReport(){
            if (style == null) style = new GUIStyle(GUI.skin.label) { wordWrap = true };
            if (conflictStyle == null){
                conflictStyle = new GUIStyle(style);
                conflictStyle.normal.textColor = Color.red;
            }
            GUILayout.Label(report, hasConflicts ? conflictStyle : style);
        }

        public void SetReport(string text, bool conflicts = false){
            report = text;
            hasConflicts = conflicts;
        }

        private static BindingEffect Effect(PlayerAction action, HeroActions a){
            if (action == a.Left) return BindingEffect.Left;
            if (action == a.Right) return BindingEffect.Right;
            if (action == a.Up) return BindingEffect.Up;
            if (action == a.Down) return BindingEffect.Down;
            if (action == a.Attack) return BindingEffect.Attack;
            if (action == a.Dash) return BindingEffect.Dash;
            if (action == a.QuickCast) return BindingEffect.Skill;
            if (action == a.SuperDash) return BindingEffect.Needle;
            if (action == a.QuickMap) return BindingEffect.Map;
            if (action == a.OpenInventory) return BindingEffect.Inventory;
            return BindingEffect.None;
        }

        public static void AddNative(List<BindingInfo> result, HeroActions actions){
            foreach (var action in actions.Actions){
                // navigation actions in a different context from gameplay macros
                if (MenuOnly(action, actions)) continue;
                var effect = Effect(action, actions);
                string label = LocalText.Pick("游戏/", "Game/") + LocalText.NativeLabel(action.Name);
                foreach (var binding in action.UnfilteredBindings){
                    var keyboard = binding as KeyBindingSource;
                    if (keyboard == null) continue;
                    var combo = keyboard.Control;
                    string condition = combo.IncludeCount > 1 || combo.ExcludeCount > 0 ? combo.ToString() : null;
                    for (int i = 0; i < combo.IncludeCount; i++){
                        var key = combo.GetInclude(i);
                        result.Add(new BindingInfo { Key = key.ToString(), Label = label,
                            Native = true, Effect = effect, Condition = condition });
                    }
                }
            }
        }
    }
}
