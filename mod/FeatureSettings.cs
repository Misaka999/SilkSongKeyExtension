using BepInEx.Configuration;

namespace SilkSongKeyExtensionMod{
    internal sealed class FeatureSettings{
        private readonly ConfigEntry<bool> extra, priority, attacks, skills, downDash, turnAttack, turnDash;
        public FeatureSettings(ConfigFile config){
            extra = LocalizedConfig.Bind(config, "Features", "ExtraBindings", true,
                "普通扩展键位：额外的横劈、技能键，以及冲刺、飞针、快速地图和物品栏的备用键。关闭只停用这些额外绑定，游戏原生键位始终有效；组合键和回身功能可独立使用");
            priority = LocalizedConfig.Bind(config, "Features", "LastDirectionWins", true,
                "左右方向同时按住时，以后按下的方向为准，而不是停下。不影响回身动作指定方向");
            attacks = LocalizedConfig.Bind(config, "Features", "DirectionalAttacks", true, "单键使出上劈或下劈");
            skills = LocalizedConfig.Bind(config, "Features", "DirectionalSkills", true, "单键使出技能+上或技能+下");
            downDash = LocalizedConfig.Bind(config, "Features", "DownDash", true, "单键同时输入下和冲刺");
            turnAttack = LocalizedConfig.Bind(config, "Features", "TurnAttack", true, "左右回身劈。关闭会取消正在等待或保持的回身劈");
            turnDash = LocalizedConfig.Bind(config, "Features", "TurnDash", true, "左右回身冲刺。关闭会取消正在等待或保持的回身冲刺");
        }

        public FeatureSet Read() => new FeatureSet {
            ExtraBindings = extra.Value, LastDirectionWins = priority.Value,
            DirectionalAttacks = attacks.Value, DirectionalSkills = skills.Value,
            DownDash = downDash.Value, TurnAttack = turnAttack.Value, TurnDash = turnDash.Value
        };
    }
}
