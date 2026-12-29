using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Bootstrap;
using HarmonyLib;
using InControl;
using UnityEngine;

namespace SilkSongKeyExtensionMod{
    [BepInPlugin(Id, "SilkSong Key Extension", "0.7.7")]
    public sealed class Plugin : BaseUnityPlugin{
        public const string Id = "io.github.misaka.silksongkeyextension";
        internal static Plugin Instance;
        private Harmony harmony;
        private ConfigEntry<bool> enabledSetting;
        private ConfigEntry<InterfaceLanguage> language;
        private ConfigEntry<int> turnDelay;
        private KeyBindings keys;
        private FeatureSettings features;
        private ConfigEntry<bool> showConflicts;
        private ConflictDiagnostics diagnostics;
        private SettingsWindow settingsWindow;
        private HeroActions sampledActions;
        private FeatureSet sampledFeatures;
        private InputModel.Keys native;
        private static HeroActions GameActions{
            get{
                var gm = GameManager.SilentInstance;
                return gm != null && gm.inputHandler != null ? gm.inputHandler.inputActions : null;
            }
        }
        private float nextConflictCheck;
        private string lastConflictReport;
        private bool hadConflicts;
        private readonly InputModel model = new InputModel();
        private int frame = -1;
        private bool active;
        [ThreadStatic] internal static bool SuppressKeyboard;

        private void Awake(){
            Instance = this;
            LocalizedConfig.Clear();
            language = LocalizedConfig.Bind(Config, "General", "Language", InterfaceLanguage.Auto,
                "Auto 跟随游戏语言：简体/繁体中文使用中文，其余语言使用英文");
            RefreshLanguage();
            enabledSetting = LocalizedConfig.Bind(Config, "General", "Enabled", true, "启用游戏内按键映射，菜单保持原生键位");
            turnDelay = LocalizedConfig.Bind(Config, "General", "TurnDelayMs", 20,
                "回身动作前的非阻塞等待时间", new AcceptableValueRange<int>(0, 100));
            keys = new KeyBindings(Config);
            features = new FeatureSettings(Config);
            showConflicts = LocalizedConfig.Bind(Config, "General", "ShowBindingConflicts", true, "显示按键冲突提示；仅提示，不自动更改或阻止任何绑定");
            diagnostics = new ConflictDiagnostics(Config);
            settingsWindow = new SettingsWindow(Config, diagnostics, ResetInput);
            Config.SettingChanged += OnSettingChanged;
            harmony = new Harmony(Id);
            harmony.PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo("Input-layer mod loaded. Version 0.7.7. Press F2 (default) for standalone settings. Close the standalone EXE before playing");
        }

        private void ResetInput() { frame = -1; model.Reset(); }
        private void OnGUI() { settingsWindow?.Draw(); }

        private void RefreshLanguage(){
            var gm = GameManager.SilentInstance;
            string gameLanguage = gm != null && gm.gameSettings != null ? gm.GetLanguageAsString() : null;
            if (!LocalText.SetLanguage(language.Value, gameLanguage)) return;
            LocalizedConfig.Refresh();
            // The installed manager caches setting metadata
            // Rebuild only on a language change, from Update rather than inside its OnGUI callback
            BepInEx.PluginInfo manager;
            if (Chainloader.PluginInfos.TryGetValue("com.bepis.bepinex.configurationmanager", out manager) && manager.Instance != null){
                try { AccessTools.Method(manager.Instance.GetType(), "BuildSettingList")?.Invoke(manager.Instance, null); }
                catch (Exception e) { Logger.LogWarning("Could not refresh Configuration Manager; reopen its window. " + e.Message); }
            }
        }

        // Run diagnostics away from the input patch, at most twice per second
        private void Update(){
            settingsWindow.Update();
            if (Time.unscaledTime < nextConflictCheck) return;
            nextConflictCheck = Time.unscaledTime + 0.5f;
            RefreshLanguage();
            var settings = features.Read();
            var lastActions = GameActions;
            diagnostics.RefreshNativeBindings(lastActions);
            if (!showConflicts.Value){
                diagnostics.ClearConflictDetails();
                diagnostics.SetReport(LocalText.Pick("冲突提示已关闭，绑定仍正常生效", "Conflict warnings are off. Bindings remain active"));
                return;
            }
            var bindings = keys.Describe(settings);
            bindings.Add(settingsWindow.DescribeHotkey());
            if (lastActions != null) ConflictDiagnostics.AddNative(bindings, lastActions);
            var details = ConflictDetector.FindDetails(bindings, LocalText.IsChinese);
            diagnostics.SetConflictDetails(details);
            var conflicts = new System.Collections.Generic.List<string>();
            foreach (var conflict in details) conflicts.Add(conflict.Text(LocalText.IsChinese));
            string text = conflicts.Count == 0 ? LocalText.Pick("未发现按键冲突", "No binding conflicts found") :
                LocalText.Pick("发现 " + conflicts.Count + " 项潜在冲突（不会阻止输入）：\n",
                    conflicts.Count + " potential conflict(s); input is not blocked:\n") + string.Join("\n", conflicts);
            if (lastActions == null) text += LocalText.Pick("\n游戏输入尚未初始化，当前仅检查 Mod 内部绑定", "\nGame input is not initialized; checking mod bindings only");
            if (!enabledSetting.Value) text += LocalText.Pick("\nMod 已关闭；以上为启用后的潜在冲突", "\nThe mod is disabled. These conflicts would apply when enabled");
            text += LocalText.Pick("\n可保留当前绑定继续使用；也可更换按键或设为 None", "\nKeep these bindings, choose other keys, or select None to unbind");
            diagnostics.SetReport(text, conflicts.Count > 0);
            if (text == lastConflictReport) return;
            lastConflictReport = text;
            if (conflicts.Count > 0) Logger.LogWarning(text);
            else if (hadConflicts) Logger.LogInfo(LocalText.Pick("按键冲突已清除", "Binding conflicts cleared"));
            hadConflicts = conflicts.Count > 0;
        }

        private void OnDestroy(){
            settingsWindow?.Close();
            Config.SettingChanged -= OnSettingChanged;
            harmony?.UnpatchSelf();
            model.Reset();
            Instance = null;
            LocalizedConfig.Clear();
        }

        private void OnSettingChanged(object sender, SettingChangedEventArgs args){
            nextConflictCheck = 0;
            if (args.ChangedSetting.Definition.Section == "Binding conflicts" ||
                args.ChangedSetting.Definition.Section == "Native bindings" ||
                args.ChangedSetting.Definition.Key == "Language" ||
                args.ChangedSetting.Definition.Key == "ShowBindingConflicts") return;
            frame = -1;
            model.Reset();
        }

        // Read actual binding sources. PlayerAction
        // IsPressed may still contain the previous tick or this mod's own generated contribution
        private static bool NativeHeld(PlayerAction action){
            var bindings = action.UnfilteredBindings;
            for (int i = 0; i < bindings.Count; i++){
                var keyboard = bindings[i] as KeyBindingSource;
                if (keyboard != null && keyboard.GetState(action.ActiveDevice)) return true;
            }
            return false;
        }

        private bool Sample(HeroActions actions){
            if (sampledActions != actions){
                ResetInput();
                sampledActions = actions;
            }
            if (frame == Time.frameCount) return active;
            frame = Time.frameCount;
            var gm = GameManager.SilentInstance;
            active = enabledSetting.Value && Application.isFocused && gm != null &&
                gm.GameState == GlobalEnums.GameState.PLAYING && !gm.isPaused && !actions.IsListeningForBinding;
            if (!active) { model.Reset(); return false; }
            sampledFeatures = features.Read();
            var input = sampledFeatures.Filter(keys.Read());
            native = new InputModel.Keys {
                A = NativeHeld(actions.Left), D = NativeHeld(actions.Right),
                W = NativeHeld(actions.Up), S = NativeHeld(actions.Down),
                Attack = NativeHeld(actions.Attack), Dash = NativeHeld(actions.Dash),
                Skill = NativeHeld(actions.QuickCast), Needle = NativeHeld(actions.SuperDash),
                Map = NativeHeld(actions.QuickMap)
            };
            input = InputModel.MergeNative(input, native);
            model.Step(input, Time.unscaledTime, turnDelay.Value / 1000.0, sampledFeatures.LastDirectionWins);
            return true;
        }

        private bool ShouldReplaceKeyboard(PlayerAction action, out bool held){
            held = false;
            var actions = action.Owner as HeroActions;
            // The game can create multiple HeroActions sets during startup
            if (actions == null || actions != GameActions) return false;
            if (action == actions.OpenInventory){
                var gm = GameManager.SilentInstance;
                if (enabledSetting.Value && Application.isFocused && gm != null && !actions.IsListeningForBinding){
                    held = features.Read().AddInventoryPress(
                        gm.GameState == GlobalEnums.GameState.PLAYING && !gm.isPaused,
                        gm.playerData != null && gm.playerData.isInventoryOpen,
                        keys.InventoryHeld, NativeHeld(action));
                }
                return false; // InControl still handles the game's inventory key
            }
            if (!Sample(actions) || actions.IsListeningForBinding) return false;
            Command command;
            if (action == actions.Left) command = Command.Left;
            else if (action == actions.Right) command = Command.Right;
            else if (action == actions.Up) command = Command.Up;
            else if (action == actions.Down) command = Command.Down;
            else if (action == actions.Attack) command = Command.Attack;
            else if (action == actions.Dash) command = Command.Dash;
            else if (action == actions.QuickCast) command = Command.Skill;
            else if (action == actions.SuperDash) command = Command.Needle;
            else if (action == actions.QuickMap) command = Command.Map;
            else return false;
            return sampledFeatures.ShouldReplaceKeyboard(command, model, native, out held);
        }

        // InputHandler.Update locks the pointer every gameplay frame. Change its
        // request before it sets the Unity cursor and notifies visibility listeners
        [HarmonyPatch(typeof(InputHandler), "SetCursorVisible")]
        private static class CursorPatch{
            private static void Prefix(ref bool __0){
                if (!__0 && Instance != null && Instance.settingsWindow?.WantsCursor == true)
                    __0 = true;
            }
        }

        // Add the mapped keyboard contribution BEFORE InControl commits the tick
        // The original method still aggregates mouse/controller bindings and computes
        // WasPressed/WasReleased, axes, owner enable state, and normal game timing
        [HarmonyPatch(typeof(PlayerAction), "UpdateBindings")]
        private static class ActionPatch{
            private static bool Prefix(PlayerAction __instance, ulong __0, float __1, out bool __state){
                __state = SuppressKeyboard;
                if (__instance.Owner is HeroActions && Instance != null && Instance.settingsWindow != null &&
                    Instance.settingsWindow.BlocksInput){
                    // Commit a neutral tick for every game action (including jump,
                    // mouse and controller), without running its binding aggregation
                    __instance.CommitWithState(false, __0, __1);
                    return false;
                }
                bool held = false;
                SuppressKeyboard = Instance != null && Instance.ShouldReplaceKeyboard(__instance, out held);
                if (held) __instance.UpdateWithState(true, __0, __1);
                return true;
            }
            private static Exception Finalizer(Exception __exception, bool __state){
                SuppressKeyboard = __state;
                return __exception;
            }
        }

        [HarmonyPatch(typeof(KeyBindingSource), "GetValue")]
        private static class KeyboardPatch{
            private static bool Prefix(ref float __result){
                if (!SuppressKeyboard) return true;
                __result = 0;
                return false;
            }
        }
    }
}
