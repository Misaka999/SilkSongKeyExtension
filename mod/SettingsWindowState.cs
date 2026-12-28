namespace SilkSongKeyExtensionMod{
    // Keep captured/closing keys from becoming gameplay presses after the window closes
    public sealed class SettingsWindowState{
        public bool IsOpen { get; private set; }
        public bool WaitingForRelease { get; private set; }
        public bool BlocksInput => IsOpen || WaitingForRelease;
        // Release the cursor immediately on close, even while waiting for key-up
        public bool WantsCursor(bool focused) => IsOpen && focused;
        public void Toggle() { if (IsOpen) Close(); else IsOpen = true; }
        public void Close() { if (IsOpen) { IsOpen = false; WaitingForRelease = true; } }
        public void Advance(bool anyKeyHeld){
            if (!IsOpen && !anyKeyHeld) WaitingForRelease = false;
        }
    }
}
