using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Ekran;

internal static class Native
{
    internal delegate bool EnumProc(nint hwnd, nint param);
    internal delegate void EventProc(nint hook, uint type, nint hwnd, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumProc callback, nint param);
    [DllImport("user32.dll")] internal static extern bool EnumChildWindows(nint hwnd, EnumProc callback, nint param);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(nint hwnd, StringBuilder text, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(nint hwnd, StringBuilder text, int length);
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll")] internal static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] internal static extern bool IsIconic(nint hwnd);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(nint hwnd, int attribute, out int value, int size);
    [DllImport("gdi32.dll")] internal static extern nint CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("user32.dll")] internal static extern int GetWindowRgn(nint hwnd, nint region);
    [DllImport("user32.dll")] internal static extern int SetWindowRgn(nint hwnd, nint region, bool redraw);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] internal static extern int GetStyle(nint hwnd, int index);
    [DllImport("user32.dll", SetLastError = true)] internal static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll", SetLastError = true)] internal static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("user32.dll")] internal static extern nint SetWinEventHook(uint min, uint max, nint module, EventProc proc, uint pid, uint thread, uint flags);
    [DllImport("user32.dll")] internal static extern bool UnhookWinEvent(nint hook);
    [DllImport("gdi32.dll")] internal static extern bool DeleteObject(nint handle);
    [DllImport("user32.dll")] internal static extern bool DestroyIcon(nint handle);
    [StructLayout(LayoutKind.Sequential)] internal struct Rect { public int Left, Top, Right, Bottom; }
    internal static string Class(nint h) { var s = new StringBuilder(256); GetClassName(h, s, s.Capacity); return s.ToString(); }
    internal static string Title(nint h) { var s = new StringBuilder(512); GetWindowText(h, s, s.Capacity); return s.ToString(); }
    internal static Rectangle Bounds(nint h) => GetWindowRect(h, out var r) ? Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) : Rectangle.Empty;
    internal static bool Topmost(nint h) => (GetStyle(h, -20) & 8) != 0;
    internal static bool Cloaked(nint h) => DwmGetWindowAttribute(h, 14, out int value, sizeof(int)) == 0 && value != 0;
    internal static IEnumerable<LayerWindow> Layers(IEnumerable<nint> windows, Rectangle display)
    {
        foreach (nint h in windows)
        {
            var bounds = Bounds(h);
            bool rendered = bounds.IntersectsWith(display) && IsWindowVisible(h) && !IsIconic(h) && !Cloaked(h) && !EmptyRegion(h);
            yield return new(h, bounds, rendered);
        }
    }
    internal static bool EmptyRegion(nint h)
    {
        nint region = CreateRectRgn(0, 0, 0, 0);
        if (region == 0) return false;
        try { return GetWindowRgn(h, region) == 1; }
        finally { DeleteObject(region); }
    }
    internal static List<nint> Windows()
    {
        var result = new List<nint>(); EnumWindows((h, _) => { result.Add(h); return true; }, 0); return result;
    }
    internal static bool HasChild(nint h, string name)
    {
        bool found = false;
        EnumChildWindows(h, (c, _) => { if (Class(c) != name) return true; found = true; return false; }, 0);
        return found;
    }
    internal static string ProcessName(nint h)
    {
        try { GetWindowThreadProcessId(h, out var pid); using var p = Process.GetProcessById((int)pid); return p.ProcessName; }
        catch { return ""; }
    }
    internal static bool OnMonitor(nint h, Screen monitor)
    {
        var r = Bounds(h); return r.Width > 100 && r.Height > 100 && monitor.Bounds.Contains(r.Left + r.Width / 2, r.Top + r.Height / 2);
    }
    // Deliberately only changes Z order. No moving, resizing, activating, hiding or minimizing.
    const uint LayerFlags = 0x0001 | 0x0002 | 0x0010 | 0x0200 | 0x0400 | 0x4000;
    internal static bool Layer(nint h, bool topmost) => SetWindowPos(h, topmost ? new nint(-1) : new nint(-2), 0, 0, 0, 0, LayerFlags);
    internal static bool Raise(nint h) => Layer(h, true) && SetWindowPos(h, 0, 0, 0, 0, 0, LayerFlags);
}

internal sealed record Target(nint Handle, uint Pid, string Class, Source Source)
{
    public bool Alive
    {
        get { Native.GetWindowThreadProcessId(Handle, out uint pid); return Native.IsWindow(Handle) && pid == Pid && Native.Class(Handle) == Class; }
    }
    public bool Safe(Screen screen, bool demo)
    {
        if (!Alive || !Native.OnMonitor(Handle, screen)) return false;
        if (demo) return Native.ProcessName(Handle) == "PrzelacznikEkranu" && Native.Title(Handle).StartsWith("Demo · ");
        if (Source == Source.Zoom)
            return Native.ProcessName(Handle).Equals("Zoom", StringComparison.OrdinalIgnoreCase) && Class == "ConfMultiTabContentWndClass" && !Native.HasChild(Handle, "ZPControlPanelClass") && Native.HasChild(Handle, "VideoContainerWndClass");
        return Class == "ApplicationFrameWindow" && Native.Title(Handle).Contains("JW Library", StringComparison.OrdinalIgnoreCase);
    }
}

internal sealed record Pair(Target? Library, Target? Zoom, string Message)
{
    internal Target? Get(Source source) => source == Source.Library ? Library : source == Source.Zoom ? Zoom : null;
    internal Target? Other(Source source) => source == Source.Library ? Zoom : Library;
}

internal static class Finder
{
    internal static Pair Find(Screen? screen, bool demo, List<nint>? windows = null)
    {
        if (screen == null) return new(null, null, L.T("Podłącz drugi monitor i wybierz go w ustawieniach."));
        var all = windows ?? Native.Windows();
        var zoom = new List<nint>(); var library = new List<nint>();
        if (demo)
        {
            library = all.Where(h => Native.Title(h) == "Demo · JW Library").ToList();
            zoom = all.Where(h => Native.Title(h) == "Demo · Zoom").ToList();
        }
        else
        {
            var meeting = all.Where(h => Native.Class(h) == "ConfMultiTabContentWndClass" && Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase) && Native.HasChild(h, "VideoContainerWndClass")).ToList();
            bool hasMain = meeting.Any(h => Native.HasChild(h, "ZPControlPanelClass"));
            if (hasMain) zoom = meeting.Where(h => !Native.HasChild(h, "ZPControlPanelClass") && Native.OnMonitor(h, screen)).ToList();
            library = all.Where(h => Native.Class(h) == "ApplicationFrameWindow" && Native.Title(h).Contains("JW Library", StringComparison.OrdinalIgnoreCase) && Native.OnMonitor(h, screen)).ToList();
        }
        Target? Make(List<nint> list, Source source)
        {
            if (list.Count != 1) return null;
            Native.GetWindowThreadProcessId(list[0], out uint pid);
            return new(list[0], pid, Native.Class(list[0]), source);
        }
        string message = library.Count > 1 || zoom.Count > 1 ? L.T("Na tym monitorze jest kilka pasujących okien. Pozostaw tam tylko dodatkowe okna aplikacji.") :
            library.Count == 0 ? L.T("Nie znaleziono dodatkowego okna JW Library na wybranym monitorze.") :
            zoom.Count == 0 ? L.T("Nie znaleziono dodatkowego okna Zoom. Włącz Podwójne okno i umieść je na tym monitorze.") : L.T("Oba okna są gotowe. Wybierz, co ma być na wierzchu.");
        return new(Make(library, Source.Library), Make(zoom, Source.Zoom), message);
    }
}
