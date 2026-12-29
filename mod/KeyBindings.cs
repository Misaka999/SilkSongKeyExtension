using BepInEx.Configuration;
using UnityEngine;
using System.Collections.Generic;

namespace SilkSongKeyExtensionMod{
    public sealed class KeyBindings{
        private readonly List<ConfigEntry<KeyCode>> entries = new List<ConfigEntry<KeyCode>>();
        private readonly ConfigEntry<KeyCode> attack, upAttack, downAttack;
        private readonly ConfigEntry<KeyCode> dashAlternate, downDash, skill, upSkill, downSkill;
        private readonly ConfigEntry<KeyCode> turnAttackLeft, turnAttackRight, turnDashLeft, turnDashRight;
        private readonly ConfigEntry<KeyCode> needleAlternate, mapAlternate, inventoryAlternate;

        public KeyBindings(ConfigFile config){
            KeepLegacy(config, "Left", KeyCode.A, "左");
            KeepLegacy(config, "Right", KeyCode.D, "右");
            KeepLegacy(config, "Up", KeyCode.W, "上");
            KeepLegacy(config, "Down", KeyCode.S, "下");
            attack = Bind(config, "Attack", KeyCode.Keypad4, "横劈");
            upAttack = Bind(config, "UpAttack", KeyCode.Keypad7, "上劈");
            downAttack = Bind(config, "DownAttack", KeyCode.Keypad0, "下劈");
            KeepLegacy(config, "Dash", KeyCode.Keypad6, "冲刺");
            dashAlternate = Bind(config, "DashAlternate", KeyCode.LeftShift, "冲刺备用键");
            downDash = Bind(config, "DownDash", KeyCode.Keypad3, "下冲");
            skill = Bind(config, "Skill", KeyCode.Keypad5, "技能");
            upSkill = Bind(config, "UpSkill", KeyCode.Keypad8, "技能+上");
            downSkill = Bind(config, "DownSkill", KeyCode.Keypad2, "技能+下");
            turnAttackLeft = Bind(config, "TurnAttackLeft", KeyCode.Q, "向左回身劈");
            turnAttackRight = Bind(config, "TurnAttackRight", KeyCode.E, "向右回身劈");
            turnDashLeft = Bind(config, "TurnDashLeft", KeyCode.CapsLock, "向左回身冲刺");
            turnDashRight = Bind(config, "TurnDashRight", KeyCode.F, "向右回身冲刺");
            KeepLegacy(config, "Needle", KeyCode.K, "飞针");
            needleAlternate = Bind(config, "NeedleAlternate", KeyCode.LeftControl, "飞针备用键，默认左 Ctrl。游戏内的飞针主键仍然有效");
            KeepLegacy(config, "Map", KeyCode.Tab, "快速地图");
            mapAlternate = Bind(config, "MapAlternate", KeyCode.Keypad9, "快速地图备用键");
            inventoryAlternate = Bind(config, "InventoryAlternate", KeyCode.End, "打开或关闭物品栏，默认 End。设为 None 可单独禁用此备用键");
        }

        // Preserve old cfg values for compatibility without registering a second primary key
        private static void KeepLegacy(ConfigFile config, string name, KeyCode value, string description){
            config.Bind("Keys", name, value, new ConfigDescription(
                description + "（旧版配置，已改用游戏键位） / Legacy only. Set this key in game",
                null, new ConfigurationManagerAttributes { Browsable = false }));
        }

        private ConfigEntry<KeyCode> Bind(ConfigFile config, string name, KeyCode value, string description){
            var entry = LocalizedConfig.Bind(config, "Keys", name, value, description);
            entries.Add(entry);
            return entry;
        }

        public List<BindingInfo> Describe(FeatureSet features){
            var result = new List<BindingInfo>();
            foreach (var entry in entries){
                if (!features.AllowsBinding(entry.Definition.Key)) continue;
                result.Add(new BindingInfo { Id = entry.Definition.Key, Key = entry.Value.ToString(), Label = "Mod/" + LocalText.Label(entry.Definition.Key),
                    Effect = ConflictDetector.EffectFor(entry.Definition.Key) });
            }
            return result;
        }

        private static bool Held(ConfigEntry<KeyCode> entry)
            => entry.Value != KeyCode.None && Input.GetKey(entry.Value);

        public bool InventoryHeld => Held(inventoryAlternate);

        public InputModel.Keys Read() => new InputModel.Keys {
            Attack = Held(attack), UpAttack = Held(upAttack), DownAttack = Held(downAttack),
            Dash = Held(dashAlternate), DownDash = Held(downDash),
            Skill = Held(skill), UpSkill = Held(upSkill), DownSkill = Held(downSkill),
            Q = Held(turnAttackLeft), E = Held(turnAttackRight), Caps = Held(turnDashLeft), F = Held(turnDashRight),
            Needle = Held(needleAlternate), Map = Held(mapAlternate)
        };
    }
}
