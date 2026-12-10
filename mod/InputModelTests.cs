using System;
using SilkSongKeyExtensionMod;

internal static class InputModelTests
{
    private static void Check(bool condition, string description)
    { if (!condition) throw new Exception(description); }
    private static bool Get(InputModel m, Command c) => m.State[(int)c];
    public static void Main()
    {
        var m = new InputModel();
        var k = new InputModel.Keys { DownAttack = true };
        m.Step(k, 0, .02);
        Check(Get(m, Command.Attack) && Get(m, Command.Down), "Down attack starts together");
        m.Step(k, 2, .02);
        Check(Get(m, Command.Attack), "Holding charges instead of repeating");
        k.DownAttack = false;
        m.Step(k, 2.1, .02);
        Check(!Get(m, Command.Attack) && Get(m, Command.Down), "Release keeps direction for the game tick");
        m.Step(k, 2.2, .02);
        Check(!Get(m, Command.Down), "Direction restores next tick");
        k.Dash = true;
        m.Step(k, 3, .02);
        m.Step(k, 5, .02);
        Check(Get(m, Command.Dash), "Long dash stays held");
        k.Dash = false;
        m.Step(k, 5.01, .02);
        Check(!Get(m, Command.Dash), "Dash releases immediately");
        foreach (bool attack in new[] { false, true })
        {
            m.Reset();
            k = new InputModel.Keys { A = true };
            m.Step(k, 0, .02);
            if (attack) k.E = true; else k.F = true;
            m.Step(k, .1, .02);
            var action = attack ? Command.Attack : Command.Dash;
            Check(Get(m, Command.Right) && !Get(m, action), "Turn before acting");
            m.Step(k, .13, .02);
            Check(Get(m, action), "Action begins after turning");
            for (int i = 1; i < 100; i++) m.Step(k, .13 + i * .02, .02);
            Check(Get(m, action), "Hold without restarting");
            k.A = k.E = k.F = false;
            m.Step(k, 3, .02);
            Check(!Get(m, action), "Release action");
            m.Step(k, 3.1, .02);
            Check(!Get(m, Command.Left) && !Get(m, Command.Right), "No stale movement after release");
        }
        m.Reset();
        k = new InputModel.Keys { A = true };
        m.Step(k, 0, .02);
        k.D = true;
        m.Step(k, .1, .02);
        Check(Get(m, Command.Right) && !Get(m, Command.Left), "Last physical direction wins");
        k.D = false;
        m.Step(k, .2, .02);
        Check(Get(m, Command.Left), "Remaining direction restores");
        m.Reset();
        Check(!Get(m, Command.Left) && !Get(m, Command.Attack), "Pause/focus reset");

        // A changed game binding contributes input immediately
        var custom = new InputModel.Keys { DownAttack = true };
        var native = new InputModel.Keys { A = true, Attack = true, Dash = true };
        var combined = InputModel.MergeNative(custom, native);
        m.Step(combined, 10, .02);
        Check(Get(m, Command.Left) && Get(m, Command.Down) &&
            Get(m, Command.Attack) && Get(m, Command.Dash), "Native bindings coexist with custom macros");
        custom.DownAttack = false;
        m.Step(InputModel.MergeNative(custom, native), 10.1, .02);
        Check(Get(m, Command.Attack), "Releasing a macro does not release a held native attack");
        native = default(InputModel.Keys);
        m.Step(InputModel.MergeNative(custom, native), 10.2, .02);
        Check(!Get(m, Command.Attack) && !Get(m, Command.Dash) && !Get(m, Command.Left),
            "Native release is not latched from generated state");
        native.D = true;
        m.Step(InputModel.MergeNative(custom, native), 10.3, .02);
        Check(Get(m, Command.Right), "New native binding is picked up without reload");
        m.Reset();
        m.Step(default(InputModel.Keys), 11, .02);
        foreach (bool held in m.State) Check(!held, "Disabled/unbound inputs produce no action");
        Console.WriteLine("Mod input model tests passed");
    }
}
