using BepInEx.Configuration;
using UnityEngine;

namespace SilkSongKeyExtensionMod
{
    // KeyCode entries are editable as enum selectors in BepInEx Configuration Manager
    public sealed class KeyBindings
    {
        private readonly ConfigEntry<KeyCode> left, right, up, down, attack, upAttack, downAttack;
        private readonly ConfigEntry<KeyCode> dash, dashAlternate, downDash, skill, upSkill, downSkill;
        private readonly ConfigEntry<KeyCode> turnAttackLeft, turnAttackRight, turnDashLeft, turnDashRight;
        private readonly ConfigEntry<KeyCode> needle, needleAlternate, map, mapAlternate;

        public KeyBindings(ConfigFile config)
        {
            left = Bind(config, "Left", KeyCode.A, "向左移动");
            right = Bind(config, "Right", KeyCode.D, "向右移动");
            up = Bind(config, "Up", KeyCode.W, "向上");
            down = Bind(config, "Down", KeyCode.S, "向下");
            attack = Bind(config, "Attack", KeyCode.Keypad4, "普通攻击，按住蓄力，松开释放");
            upAttack = Bind(config, "UpAttack", KeyCode.Keypad7, "上劈");
            downAttack = Bind(config, "DownAttack", KeyCode.Keypad0, "下劈，支持蓄力");
            dash = Bind(config, "Dash", KeyCode.Keypad6, "冲刺，松开停止");
            dashAlternate = Bind(config, "DashAlternate", KeyCode.LeftShift, "冲刺备用键");
            downDash = Bind(config, "DownDash", KeyCode.Keypad3, "下冲");
            skill = Bind(config, "Skill", KeyCode.Keypad5, "技能 QuickCast");
            upSkill = Bind(config, "UpSkill", KeyCode.Keypad8, "向上技能");
            downSkill = Bind(config, "DownSkill", KeyCode.Keypad2, "向下技能");
            turnAttackLeft = Bind(config, "TurnAttackLeft", KeyCode.Q, "向左回身劈");
            turnAttackRight = Bind(config, "TurnAttackRight", KeyCode.E, "向右回身劈");
            turnDashLeft = Bind(config, "TurnDashLeft", KeyCode.CapsLock, "向左回身冲刺");
            turnDashRight = Bind(config, "TurnDashRight", KeyCode.F, "向右回身冲刺");
            needle = Bind(config, "Needle", KeyCode.K, "飞针 SuperDash");
            needleAlternate = Bind(config, "NeedleAlternate", KeyCode.Return, "飞针备用键");
            map = Bind(config, "Map", KeyCode.Tab, "地图");
            mapAlternate = Bind(config, "MapAlternate", KeyCode.Keypad9, "地图备用键");
        }

        private static ConfigEntry<KeyCode> Bind(ConfigFile config, string name, KeyCode value, string description)
            => config.Bind("Keys", name, value, description + ", None = 禁用此扩展绑定；游戏原生绑定单独生效");

        private static bool Held(ConfigEntry<KeyCode> entry)
            => entry.Value != KeyCode.None && Input.GetKey(entry.Value);

        public InputModel.Keys Read() => new InputModel.Keys {
            A = Held(left), D = Held(right), W = Held(up), S = Held(down),
            Attack = Held(attack), UpAttack = Held(upAttack), DownAttack = Held(downAttack),
            Dash = Held(dash) || Held(dashAlternate), DownDash = Held(downDash),
            Skill = Held(skill), UpSkill = Held(upSkill), DownSkill = Held(downSkill),
            Q = Held(turnAttackLeft), E = Held(turnAttackRight), Caps = Held(turnDashLeft), F = Held(turnDashRight),
            Needle = Held(needle) || Held(needleAlternate), Map = Held(map) || Held(mapAlternate)
        };
    }
}
