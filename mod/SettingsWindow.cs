using System;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

namespace SilkSongKeyExtensionMod{
    internal sealed class SettingsWindow{
        private readonly SettingsWindowState state = new SettingsWindowState();
        private readonly ConfigEntry<KeyCode> hotkey;
        private readonly ConfigEntryBase[] entries;
        private readonly ConflictDiagnostics diagnostics;
        private readonly Action resetInput;
        private static readonly KeyCode[] AllKeys = (KeyCode[])Enum.GetValues(typeof(KeyCode));
        private static readonly string[] KeyBindingOrder = {
            "Attack", "AttackAlternate", "UpAttack", "UpAttackAlternate", "DownAttack", "DownAttackAlternate",
            "Skill", "SkillAlternate", "UpSkill", "UpSkillAlternate", "DownSkill", "DownSkillAlternate",
            "Dash", "DashAlternate", "DownDash", "DownDashAlternate",
            "Needle", "NeedleAlternate", "Map", "MapAlternate", "InventoryAlternate",
            "TurnAttackLeft", "TurnAttackLeftAlternate", "TurnAttackRight", "TurnAttackRightAlternate",
            "TurnDashLeft", "TurnDashLeftAlternate", "TurnDashRight", "TurnDashRightAlternate"
        };
        private readonly string[] sections = { "General", "Features", "Keys", "Native bindings", "Binding conflicts" };
        private Rect rect = new Rect(40, 40, 850, 650);
        private Vector2 scroll;
        private int tab, captureFrame;
        private ConfigEntryBase capture;
        private bool oldCursorVisible;
        private CursorLockMode oldCursorLock;
        private GUIStyle wrapped, title;
        private GUIStyle conflictButton, conflictText;

        public SettingsWindow(ConfigFile config, ConflictDiagnostics diagnostics, Action resetInput){
            this.diagnostics = diagnostics;
            this.resetInput = resetInput;
            hotkey = LocalizedConfig.Bind(config, "General", "SettingsHotkey", KeyCode.F2,
                "打开/关闭本 Mod 的独立设置窗口，默认 F2");
            entries = config.Select(x => x.Value)
                .Where(e => !e.Description.Tags.OfType<ConfigurationManagerAttributes>().Any(t => t.Browsable == false))
                .OrderBy(x => x.Definition.Section == "Keys" ? KeyOrder(x.Definition.Key) : 0)
                .ThenBy(x => x.Definition.Key).ToArray();
        }

        private static int KeyOrder(string key){
            int index = Array.IndexOf(KeyBindingOrder, key);
            return index < 0 ? int.MaxValue : index;
        }

        public bool WantsCursor => state.WantsCursor(Application.isFocused);

        public bool BlocksInput => state.BlocksInput ||
            (Application.isFocused && hotkey.Value != KeyCode.None && Input.GetKeyDown(hotkey.Value));

        public BindingInfo DescribeHotkey() => new BindingInfo {
            Id = "SettingsHotkey", Key = hotkey.Value.ToString(), Label = "Mod/" + LocalText.Label("SettingsHotkey")
        };

        public void Update(){
            state.Advance(Input.anyKey);
            if (!Application.isFocused) { Close(); return; }
            if (capture != null){
                if (Time.frameCount <= captureFrame) return;
                if (Input.GetKeyDown(KeyCode.Escape)) { capture = null; return; }
                foreach (KeyCode key in AllKeys)
                    if (key != KeyCode.None && Input.GetKeyDown(key)){
                        capture.BoxedValue = key;
                        capture = null;
                        return;
                    }
                return;
            }
            if (hotkey.Value != KeyCode.None && Input.GetKeyDown(hotkey.Value)){
                if (state.IsOpen) Close(); else Open();
            }
            else if (state.IsOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
        }

        private void Open(){
            oldCursorVisible = Cursor.visible;
            oldCursorLock = Cursor.lockState;
            state.Toggle();
            resetInput();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close(){
            if (!state.IsOpen) return;
            state.Close();
            capture = null;
            resetInput();
            Cursor.lockState = oldCursorLock;
            Cursor.visible = oldCursorVisible;
        }

        public void Draw(){
            if (!state.IsOpen) return;
            if (wrapped == null){
                wrapped = new GUIStyle(GUI.skin.label) { wordWrap = true };
                title = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            }
            rect.width = Mathf.Min(900, Mathf.Max(250, Screen.width - 24));
            rect.height = Mathf.Min(720, Mathf.Max(200, Screen.height - 24));
            rect.x = Mathf.Clamp(rect.x, 0, Mathf.Max(0, Screen.width - rect.width));
            rect.y = Mathf.Clamp(rect.y, 0, Mathf.Max(0, Screen.height - rect.height));
            rect = GUILayout.Window(0x534B45, rect, DrawContents, "");
        }

        private void DrawContents(int id){
            // Paint inside the window so the backdrop follows dragging and respects window order
            var oldColor = GUI.color;
            GUI.color = new Color(0.12f, 0.12f, 0.14f, 1f);
            GUI.DrawTexture(new Rect(0, 0, rect.width, rect.height), Texture2D.whiteTexture);
            GUI.color = oldColor;
            GUI.Label(new Rect(0, 0, rect.width, 22), "SilkSong Key Extension", title);
            GUILayout.BeginHorizontal();
            GUILayout.Label(LocalText.Pick("设置实时保存。窗口打开时会屏蔽角色操作，游戏仍在运行",
                "Changes save immediately. This window blocks player controls while the game runs"), wrapped);
            if (GUILayout.Button(LocalText.Pick("关闭", "Close"), GUILayout.Width(80))) Close();
            GUILayout.EndHorizontal();
            var labels = sections.Select(LocalText.Category).ToArray();
            int nextTab = GUILayout.Toolbar(tab, labels);
            if (nextTab != tab) { tab = nextTab; scroll = Vector2.zero; capture = null; }
            if (sections[tab] == "Keys") GUILayout.Label(LocalText.KeysHelp, wrapped);
            scroll = GUILayout.BeginScrollView(scroll);
            if (sections[tab] == "Binding conflicts") diagnostics.DrawReport();
            else if (sections[tab] == "Native bindings") diagnostics.DrawNativeBindings();
            else foreach (var entry in entries)
                if (entry.Definition.Section == sections[tab]) DrawEntry(entry);
            GUILayout.EndScrollView();
            if (capture != null)
                GUILayout.Label(LocalText.Pick("按下新按键，Esc 取消：", "Press a new key; Esc cancels: ") + LocalText.Label(capture.Definition.Key), wrapped);
            GUILayout.Label(LocalText.Pick("开关快捷键：", "Window hotkey: ") + hotkey.Value + "  |  Esc", wrapped);
            GUI.DragWindow(new Rect(0, 0, rect.width, 22));
        }

        private void DrawEntry(ConfigEntryBase entry){
            string conflicts = entry.SettingType == typeof(KeyCode) ? diagnostics.ForBinding(entry.Definition.Key) : null;
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.BeginHorizontal();
            string label = LocalText.Label(entry.Definition.Key);
            if (entry.SettingType == typeof(bool)){
                bool value = (bool)entry.BoxedValue;
                bool updated = GUILayout.Toggle(value, label);
                if (updated != value) entry.BoxedValue = updated;
            }
            else{
                GUILayout.Label(label, wrapped, GUILayout.MinWidth(140));
                if (entry.SettingType == typeof(KeyCode)){
                    if (conflictButton == null){
                        conflictButton = new GUIStyle(GUI.skin.button);
                        foreach (var s in new[] { conflictButton.normal, conflictButton.hover, conflictButton.active,
                            conflictButton.focused, conflictButton.onNormal, conflictButton.onHover, conflictButton.onActive, conflictButton.onFocused })
                            s.textColor = Color.red;
                        conflictText = new GUIStyle(wrapped);
                        conflictText.normal.textColor = Color.red;
                    }
                    if (GUILayout.Button(capture == entry ? "..." : entry.BoxedValue.ToString(),
                        conflicts != null ? conflictButton : GUI.skin.button, GUILayout.Width(150))){ 
                            capture = entry; captureFrame = Time.frameCount; 
                    }
                    if (entry != hotkey && GUILayout.Button("None", GUILayout.Width(65))){ 
                        entry.BoxedValue = KeyCode.None; if (capture == entry) capture = null; 
                    }
                }
                else if (entry.SettingType == typeof(InterfaceLanguage)){
                    int value = (int)(InterfaceLanguage)entry.BoxedValue;
                    int updated = GUILayout.Toolbar(value, new[] { "Auto", "English", "Chinese" });
                    if (updated != value) entry.BoxedValue = (InterfaceLanguage)updated;
                }
                else if (entry.SettingType == typeof(int)){
                    int value = (int)entry.BoxedValue;
                    int updated = Mathf.RoundToInt(GUILayout.HorizontalSlider(value, 0, 100));
                    GUILayout.Label(updated.ToString(), GUILayout.Width(35));
                    if (updated != value) entry.BoxedValue = updated;
                }
            }
            bool isBinding = entry.Definition.Section == "Keys";
            string resetLabel = isBinding ? LocalText.DefaultKeyCaption(entry.DefaultValue.ToString())
                                          : LocalText.Pick("默认", "Default");
            if (GUILayout.Button(resetLabel, GUILayout.Width(isBinding ? 170 : 75))){
                entry.BoxedValue = entry.DefaultValue;
                if (capture == entry) capture = null;
            }
            GUILayout.EndHorizontal();
            if (conflicts != null) GUILayout.Label(conflicts, conflictText);
            if (!isBinding){
                var tag = entry.Description.Tags.OfType<ConfigurationManagerAttributes>().FirstOrDefault();
                GUILayout.Label(tag != null ? tag.Description : entry.Description.Description, wrapped);
            }
            GUILayout.EndVertical();
        }
    }
}
