using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using InControl;
using UnityEngine;

namespace SilkSongKeyExtensionMod
{
    [BepInPlugin(Id, "SilkSong Key Extension", "0.2.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Id = "io.github.misaka.silksongkeyextension";
        internal static Plugin Instance;
        private Harmony harmony;
        private ConfigEntry<bool> enabledSetting;
        private ConfigEntry<int> turnDelay;
        private ConfigEntry<bool> followGameBindings;
        private KeyBindings keys;
        private readonly InputModel model = new InputModel();
        private int frame = -1;
        private bool active;
        [ThreadStatic] internal static bool SuppressKeyboard;

        private void Awake()
        {
            Instance = this;
            enabledSetting = Config.Bind("General", "Enabled", true, "Enable gameplay key mapping. Menus keep their original bindings.");
            turnDelay = Config.Bind("General", "TurnDelayMs", 20,
                new ConfigDescription("Nonblocking delay before a turnaround action.", new AcceptableValueRange<int>(0, 100)));
            followGameBindings = Config.Bind("General", "FollowGameBindings", true,
                "自动读取并保留游戏当前的键盘绑定。设为 false 时，接管的动作仅使用 Keys 配置。鼠标、手柄和菜单不受影响");
            keys = new KeyBindings(Config);
            Config.SettingChanged += OnSettingChanged;
            harmony = new Harmony(Id);
            harmony.PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo("Input-layer mod loaded; configurable keys + live game bindings. Version 0.2.0. Close the standalone EXE before playing.");
        }

        private void OnDestroy()
        {
            Config.SettingChanged -= OnSettingChanged;
            harmony?.UnpatchSelf();
            model.Reset();
            Instance = null;
        }

        private void OnSettingChanged(object sender, SettingChangedEventArgs args)
        {
            frame = -1;
            model.Reset();
        }

        // Read the actual binding sources.IsPressed: that property may
        // still contain the previous tick or this mod's own generated contribution
        private static bool NativeHeld(PlayerAction action)
        {
            var bindings = action.Bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                var keyboard = bindings[i] as KeyBindingSource;
                if (keyboard != null && keyboard.GetState(action.ActiveDevice)) return true;
            }
            return false;
        }

        private bool Sample(HeroActions actions)
        {
            if (frame == Time.frameCount) return active;
            frame = Time.frameCount;
            var gm = GameManager.SilentInstance;
            active = enabledSetting.Value && Application.isFocused && gm != null &&
                gm.GameState == GlobalEnums.GameState.PLAYING && !gm.isPaused && !actions.IsListeningForBinding;
            if (!active) { model.Reset(); return false; }
            var input = keys.Read();
            if (followGameBindings.Value)
                input = InputModel.MergeNative(input, new InputModel.Keys {
                    A = NativeHeld(actions.Left), D = NativeHeld(actions.Right),
                    W = NativeHeld(actions.Up), S = NativeHeld(actions.Down),
                    Attack = NativeHeld(actions.Attack), Dash = NativeHeld(actions.Dash),
                    Skill = NativeHeld(actions.QuickCast), Needle = NativeHeld(actions.SuperDash),
                    Map = NativeHeld(actions.QuickMap)
                });
            model.Step(input, Time.unscaledTime, turnDelay.Value / 1000.0);
            return true;
        }

        private bool TryValue(PlayerAction action, out bool held)
        {
            held = false;
            var actions = action.Owner as HeroActions;
            if (actions == null || !Sample(actions) || actions.IsListeningForBinding) return false;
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
            held = model.State[(int)command];
            return true;
        }

        // Add the mapped keyboard contribution BEFORE InControl commits the tick
        // The original method still aggregates mouse/controller bindings and computes
        // WasPressed/WasReleased, axes, owner enable state, and normal game timing
        [HarmonyPatch(typeof(PlayerAction), "UpdateBindings")]
        private static class ActionPatch
        {
            private static void Prefix(PlayerAction __instance, ulong __0, float __1, out bool __state)
            {
                __state = SuppressKeyboard;
                bool held = false;
                SuppressKeyboard = Instance != null && Instance.TryValue(__instance, out held);
                if (SuppressKeyboard) __instance.UpdateWithState(held, __0, __1);
            }
            private static Exception Finalizer(Exception __exception, bool __state)
            {
                SuppressKeyboard = __state;
                return __exception;
            }
        }

        [HarmonyPatch(typeof(KeyBindingSource), "GetValue")]
        private static class KeyboardPatch
        {
            private static bool Prefix(ref float __result)
            {
                if (!SuppressKeyboard) return true;
                __result = 0;
                return false;
            }
        }
    }
}
