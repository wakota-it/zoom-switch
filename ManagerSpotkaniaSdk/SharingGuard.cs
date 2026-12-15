namespace Ekran;

internal sealed class SharingGuard
{
    long releaseAfter;
    public bool Locked { get; private set; }
    public bool PickerOpen { get; private set; }
    public static bool IsToolbar(string process, string windowClass) =>
        process.Equals("Zoom", StringComparison.OrdinalIgnoreCase) && windowClass == "ZPFloatToolbarClass";

    public void Scan(IEnumerable<nint> windows)
    {
        bool picker = false, toolbar = false;
        foreach (nint h in windows)
        {
            string name = Native.Class(h);
            if (name is not ("ZPShareEntranceClass" or "ZPFloatToolbarClass") || !Native.IsWindowVisible(h)) continue;
            string process = Native.ProcessName(h);
            if (!process.Equals("Zoom", StringComparison.OrdinalIgnoreCase)) continue;
            picker |= name == "ZPShareEntranceClass";
            toolbar |= IsToolbar(process, name);
        }
        Update(picker, toolbar, Environment.TickCount64);
    }

    // Keep the lock across the short gap between the share picker and the sharing toolbar.
    internal void Update(bool picker, bool toolbar, long now)
    {
        PickerOpen = picker;
        if (picker || toolbar) releaseAfter = now + 1000;
        Locked = picker || toolbar || now < releaseAfter;
    }
}
