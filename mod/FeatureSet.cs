namespace SilkSongKeyExtensionMod{
    public struct FeatureSet{
        public bool ExtraBindings, LastDirectionWins, DirectionalAttacks, DirectionalSkills;
        public bool DownDash, TurnAttack, TurnDash;

        public static FeatureSet All => new FeatureSet {
            ExtraBindings = true, LastDirectionWins = true, DirectionalAttacks = true,
            DirectionalSkills = true, DownDash = true, TurnAttack = true, TurnDash = true
        };

        public static string BindingGroup(string name){
            switch (name){
                case "UpAttack": case "DownAttack": return nameof(DirectionalAttacks);
                case "UpSkill": case "DownSkill": return nameof(DirectionalSkills);
                case "DownDash": return nameof(DownDash);
                case "TurnAttackLeft": case "TurnAttackRight": return nameof(TurnAttack);
                case "TurnDashLeft": case "TurnDashRight": return nameof(TurnDash);
                case "Attack": case "Skill": case "DashAlternate": case "NeedleAlternate": case "MapAlternate": case "InventoryAlternate":
                    return nameof(ExtraBindings);
                default: return null;
            }
        }

        public bool AllowsBinding(string name){
            switch (BindingGroup(name)){
                case nameof(DirectionalAttacks): return DirectionalAttacks;
                case nameof(DirectionalSkills): return DirectionalSkills;
                case nameof(DownDash): return DownDash;
                case nameof(TurnAttack): return TurnAttack;
                case nameof(TurnDash): return TurnDash;
                case nameof(ExtraBindings): return ExtraBindings;
                default: return false;
            }
        }

        // Opening inventory pauses gameplay. Keep only this shortcut available to close it
        public bool AddInventoryPress(bool playing, bool inventoryOpen, bool alternateHeld, bool nativeHeld)
            => ExtraBindings && (playing || inventoryOpen) && alternateHeld && !nativeHeld;

        public InputModel.Keys Filter(InputModel.Keys k){
            if (!ExtraBindings){
                k.A = k.D = k.W = k.S = k.Attack = k.Dash = k.Skill = k.Needle = k.Map = k.Tools = false;
            }
            if (!DirectionalAttacks) k.UpAttack = k.DownAttack = false;
            if (!DirectionalSkills) k.UpSkill = k.DownSkill = false;
            if (!DownDash) k.DownDash = false;
            if (!TurnAttack) k.Q = k.E = false;
            if (!TurnDash) k.Caps = k.F = false;
            return k;
        }

        public bool ShouldReplaceKeyboard(Command command, InputModel model,
            InputModel.Keys native, out bool addPress){
            addPress = false;
            if (!Controls(command)) return false;
            bool horizontal = command == Command.Left || command == Command.Right;
            if (horizontal && !model.OverridesHorizontal) return false;
            bool replace = horizontal;
            // Leave ordinary input and device tracking to the game's own binding loop
            addPress = model.State[(int)command] && (replace || !native.Held(command));
            return replace;
        }

        public bool Controls(Command command){
            if (ExtraBindings) return true;
            switch (command){
                case Command.Left: case Command.Right: return LastDirectionWins || TurnAttack || TurnDash;
                case Command.Up: case Command.Down: return DirectionalAttacks || DirectionalSkills || DownDash;
                case Command.Attack: return DirectionalAttacks || TurnAttack;
                case Command.Skill: return DirectionalSkills;
                case Command.Dash: return DownDash || TurnDash;
                default: return false;
            }
        }
    }
}
