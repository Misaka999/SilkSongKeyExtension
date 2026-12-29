using System;
using SilkSongKeyExtensionMod;

internal static class FeatureSetTests{
    private static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private static bool State(InputModel m, Command c) => m.State[(int)c];

    public static void Main(){
        var settings = FeatureSet.All;
        Check(settings.AddInventoryPress(true, false, true, false), "End opens inventory during gameplay");
        Check(settings.AddInventoryPress(false, true, true, false), "End closes inventory while gameplay is paused");
        Check(!settings.AddInventoryPress(false, false, true, false), "Ordinary pause menus ignore End");
        Check(!settings.AddInventoryPress(true, false, false, false), "Released or unbound key adds no input");
        Check(!settings.AddInventoryPress(true, false, true, true), "Do not duplicate native inventory input");
        var input = new InputModel.Keys { DownAttack = true, UpSkill = true, DownDash = true,
            Q = true, F = true, A = true, Attack = true, Dash = true, Skill = true, Map = true };
        var output = settings.Filter(input);
        Check(output.DownAttack && output.UpSkill && output.DownDash && output.Q && output.F && output.A,
            "Defaults preserve all existing features");
        settings.DirectionalAttacks = false;
        output = settings.Filter(input);
        Check(!output.DownAttack && output.UpSkill && output.DownDash && output.Q && output.Attack,
            "Attack combos switch must not disable basic attacks or other macros");
        Check(!settings.AllowsBinding("DownAttack") && settings.AllowsBinding("TurnAttackLeft"),
            "Disabled combo bindings must not appear in conflict checks");
        settings = FeatureSet.All; settings.DirectionalSkills = false;
        output = settings.Filter(input);
        Check(!output.UpSkill && output.Skill && output.DownAttack, "Skill combos switch is independent");
        settings = FeatureSet.All; settings.DownDash = false;
        output = settings.Filter(input);
        Check(!output.DownDash && output.Dash && output.F, "Down dash switch is independent");
        settings = FeatureSet.All; settings.TurnAttack = false;
        output = settings.Filter(input);
        Check(!output.Q && output.F && output.DownAttack, "Turn attack switch is independent");
        settings = FeatureSet.All; settings.TurnDash = false;
        output = settings.Filter(input);
        Check(!output.F && output.Q && output.Dash, "Turn dash switch is independent");

        settings = FeatureSet.All; settings.ExtraBindings = false;
        Check(!settings.AddInventoryPress(true, false, true, false) &&
            !settings.AddInventoryPress(false, true, true, false) && !settings.AllowsBinding("InventoryAlternate"),
            "Disabling extras removes inventory input and conflict markers");
        output = settings.Filter(input);
        Check(!output.A && !output.Attack && !output.Dash && !output.Skill && !output.Map &&
            output.DownAttack && output.UpSkill && output.DownDash && output.Q && output.F,
            "Disabling ordinary extra bindings preserves all macros");
        output = InputModel.MergeNative(output, new InputModel.Keys { D = true, Dash = true });
        Check(output.D && output.Dash && output.DownAttack, "Native inputs coexist with remaining macros");

        var native = new InputModel.Keys { A = true, D = true, W = true, S = true, Dash = true,
            Needle = true, Map = true, Attack = true, Skill = true };
        foreach (var enabledFeatures in new[] { FeatureSet.All, settings, default(FeatureSet) }){
            output = InputModel.MergeNative(enabledFeatures.Filter(default(InputModel.Keys)), native);
            Check(output.A && output.D && output.W && output.S && output.Dash && output.Needle && output.Map &&
                output.Attack && output.Skill, "Native keys remain active with extras enabled, disabled, or all features disabled");
        }
        output = InputModel.MergeNative(new InputModel.Keys { Dash = true, Needle = true, Map = true },
            new InputModel.Keys { D = true, Attack = true });
        Check(output.D && !output.A && output.Attack && output.Dash && output.Needle && output.Map,
            "Rebound directions and attack work alongside alternate keys");

        var model = new InputModel();
        bool add;
        settings = FeatureSet.All;
        foreach (var direction in new[] { Command.Left, Command.Right, Command.Up, Command.Down }){
            var move = new InputModel.Keys { A = direction == Command.Left, D = direction == Command.Right,
                W = direction == Command.Up, S = direction == Command.Down };
            model.Reset();
            model.Step(move, 0, .02);
            Check(!settings.ShouldReplaceKeyboard(direction, model, move, out add) && !add,
                "Ordinary WASD stays entirely native");
            model.Reset();
            Check(!settings.ShouldReplaceKeyboard(direction, model, default(InputModel.Keys), out add) && !add,
                "Missing native sample cannot swallow a game movement key");
        }
        model.Step(new InputModel.Keys { DownAttack = true }, 0, .02);
        foreach (var c in new[] { Command.Down, Command.Attack })
            Check(!settings.ShouldReplaceKeyboard(c, model, default(InputModel.Keys), out add) && add,
                "Down attack adds both actions without suppressing native bindings");
        model.Reset();
        model.Step(native, 0, .02);
        foreach (var command in new[] { Command.Attack, Command.Skill, Command.Dash, Command.Needle, Command.Map })
            Check(!settings.ShouldReplaceKeyboard(command, model, native, out add) && !add,
                "Native actions are never suppressed or duplicated by ordinary extra bindings");
        foreach (var key in new[] { "UpAttack", "DownAttack", "UpSkill", "DownSkill", "DownDash",
            "TurnAttackLeft", "TurnAttackRight", "TurnDashLeft", "TurnDashRight", "Attack", "Skill",
            "DashAlternate", "NeedleAlternate", "MapAlternate", "InventoryAlternate" })
            Check(settings.AllowsBinding(key), "Missing feature group: " + key);
        foreach (var key in new[] { "Left", "Right", "Up", "Down", "Dash", "Needle", "Map" })
            Check(FeatureSet.BindingGroup(key) == null, "Native keys stay out of mod editors");
        var both = new InputModel.Keys { A = true, D = true };
        model.Step(both, 0, .02, false);
        Check(State(model, Command.Left) && State(model, Command.Right),
            "Priority off forwards both directions to the game");
        model.Reset();
        model.Step(new InputModel.Keys { A = true }, 0, .02);
        model.Step(both, .1, .02);
        Check(!State(model, Command.Left) && State(model, Command.Right), "Priority on still uses last direction");
        Check(settings.ShouldReplaceKeyboard(Command.Left, model, both, out add) && !add &&
            settings.ShouldReplaceKeyboard(Command.Right, model, both, out add) && add,
            "Priority must override both keyboard directions");
        model.Step(new InputModel.Keys { A = true }, .2, .02);
        Check(!model.OverridesHorizontal, "Releasing one direction restores native movement");
        model.Reset();
        model.Step(new InputModel.Keys { A = true, F = true }, 0, .02, false);
        Check(!State(model, Command.Left) && State(model, Command.Right),
            "Priority off must not break a turnaround's explicit direction");

        Check(model.OverridesHorizontal, "Turnaround controls direction");
        model.Step(default(InputModel.Keys), .03, .02);
        model.Step(default(InputModel.Keys), .06, .02);
        Check(model.OverridesHorizontal, "Keep the turnaround through release");
        model.Step(default(InputModel.Keys), .08, .02);
        Check(!model.OverridesHorizontal, "Native movement resumes after turnaround");

        foreach (bool attack in new[] { false, true })
        foreach (bool started in new[] { false, true }){
            model.Reset(); settings = FeatureSet.All;
            var held = new InputModel.Keys { Q = attack, F = !attack, A = true };
            model.Step(held, 0, .02);
            if (started) model.Step(held, .03, .02);
            if (attack) settings.TurnAttack = false; else settings.TurnDash = false;
            model.Reset(); // Same cancellation performed by the settings-change handler
            model.Step(settings.Filter(held), .04, .02);
            model.Step(settings.Filter(held), 1, .02);
            Check(!State(model, Command.Attack) && !State(model, Command.Dash) &&
                State(model, Command.Left) && !State(model, Command.Right),
                "Disabling a pending/held turnaround must cancel it without stale movement");
        }
        settings = default(FeatureSet);
        foreach (Command command in Enum.GetValues(typeof(Command)))
            Check(!settings.Controls(command), "All features off must leave actions to the game");
        settings.DirectionalAttacks = true;
        Check(settings.Controls(Command.Attack) && settings.Controls(Command.Down) &&
            !settings.Controls(Command.Dash) && !settings.Controls(Command.Map),
            "Only required actions are intercepted for a standalone combo feature");
        Console.WriteLine("Feature switch tests passed");
    }
}
