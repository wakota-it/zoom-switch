namespace Ekran;

// Clip only the numbered monitor-selection overlay to an empty drawing region.
// Leave its visibility, dimensions, styles and Zoom's share controls untouched.
// Apply once per HWND: if Zoom overrides it, do not fight it or cause a flashing loop.
internal sealed class SelectionHints : IDisposable
{
    sealed record Saved(uint Pid, string Class, nint OriginalRegion, bool Applied);
    readonly Dictionary<nint, Saved> saved = new();
    string monitor = "";
    public int HiddenCount { get; private set; }
    static bool PickerOpen() => Native.Windows().Any(h => Native.Class(h) == "ZPShareEntranceClass" && Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase) && Native.IsWindowVisible(h));
    static bool OwnsHint(nint h)
    {
        if (!Rules.IsSelectionHintClass(Native.Class(h))) return false;
        var process = Native.ProcessName(h);
        return process.Equals("Zoom", StringComparison.OrdinalIgnoreCase) || process.Equals("CptHost", StringComparison.OrdinalIgnoreCase);
    }
    public void Update(Screen? screen, bool enabled)
    {
        if (!enabled || screen == null || !PickerOpen()) { Restore(); return; }
        if (monitor != screen.DeviceName) { Restore(); monitor = screen.DeviceName; }
        foreach (nint h in Native.Windows())
        {
            if (!OwnsHint(h) || !Native.OnMonitor(h, screen) || !Native.IsWindowVisible(h)) continue;
            Native.GetWindowThreadProcessId(h, out uint pid);
            string className = Native.Class(h);
            if (saved.TryGetValue(h, out var previous))
            {
                if (previous.Pid == pid && previous.Class == className) continue;
                if (previous.OriginalRegion != 0) Native.DeleteObject(previous.OriginalRegion);
                saved.Remove(h);
            }
            nint original = Native.CreateRectRgn(0, 0, 0, 0);
            if (original == 0) continue;
            if (Native.GetWindowRgn(h, original) == 0) { Native.DeleteObject(original); original = 0; }
            nint mask = Native.CreateRectRgn(0, 0, 0, 0);
            bool applied = mask != 0 && Native.SetWindowRgn(h, mask, true) != 0;
            // Windows owns the mask on success. Our original-region copy stays ours until restore.
            if (!applied && mask != 0) Native.DeleteObject(mask);
            saved[h] = new(pid, className, original, applied);
        }
        HiddenCount = saved.Count(item => item.Value.Applied && Native.IsWindow(item.Key) && Native.EmptyRegion(item.Key));
    }
    void Restore()
    {
        foreach (var item in saved)
        {
            Native.GetWindowThreadProcessId(item.Key, out uint pid);
            bool valid = Native.IsWindow(item.Key) && pid == item.Value.Pid && Native.Class(item.Key) == item.Value.Class && OwnsHint(item.Key);
            bool transferred = item.Value.Applied && valid && Native.SetWindowRgn(item.Key, item.Value.OriginalRegion, true) != 0;
            if (!transferred && item.Value.OriginalRegion != 0) Native.DeleteObject(item.Value.OriginalRegion);
        }
        saved.Clear(); HiddenCount = 0;
    }
    public void Dispose() => Restore();
}
