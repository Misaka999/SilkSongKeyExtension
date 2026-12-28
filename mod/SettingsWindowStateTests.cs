using System;
using SilkSongKeyExtensionMod;

internal static class SettingsWindowStateTests{
    private static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    public static void Main(){
        var state = new SettingsWindowState();
        Check(!state.WantsCursor(true), "Gameplay keeps control of the cursor by default");
        Check(!state.IsOpen && !state.BlocksInput, "Closed settings leave game input available");
        state.Toggle();
        Check(state.IsOpen && state.BlocksInput, "Opening settings blocks game input");
        state.Advance(false);
        Check(state.BlocksInput, "Open window blocks even without any held keys");
        state.Advance(true);
        Check(state.WantsCursor(true), "An open window keeps the cursor during gameplay and key capture");
        Check(!state.WantsCursor(false), "Never force the cursor while unfocused");
        state.Toggle();
        Check(!state.WantsCursor(true), "Closing releases the cursor without waiting for key-up");
        Check(!state.IsOpen && state.WaitingForRelease && state.BlocksInput, "Closing does not leak held capture keys");
        state.Advance(true);
        Check(state.BlocksInput, "Keep blocking until release");
        state.Advance(false);
        Check(!state.BlocksInput, "Restore game input after release");
        state.Toggle();
        state.Close(); // The same path used for focus loss and the Close button
        state.Close();
        Check(state.BlocksInput && !state.IsOpen, "Repeated close calls are safe");
        state.Advance(false);
        state.Toggle();
        Check(state.IsOpen && state.BlocksInput && state.WantsCursor(true), "Window can reopen after focus loss");
        Console.WriteLine("Settings window input-gate tests passed");
    }
}
