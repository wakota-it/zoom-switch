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
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll")] internal static extern nint GetForegroundWindow();
    internal static bool FocusChat(nint window, Point center)
    {
        if (GetForegroundWindow() != window || WindowFromPoint(center) != window ||
            GetAsyncKeyState(1) < 0) return false;
        return ClickClient(window, new Rectangle(center.X - 1, center.Y - 1, 2, 2));
    }
    internal static bool WriteChatLine(nint window, string line, Func<bool> isPublicEditorFocused)
    {
        if (line.Any(char.IsControl) || Class(window) != "ConfMultiTabContentWndClass") return false;
        var inputs = new Input[line.Length * 2];
        int i = 0;
        foreach (char ch in line)
        {
            inputs[i++] = new Input { Type = 1, Data = new InputData { Key = new KeyboardInput { Scan = ch, Flags = 4 } } };
            inputs[i++] = new Input { Type = 1, Data = new InputData { Key = new KeyboardInput { Scan = ch, Flags = 6 } } };
        }
        if (!isPublicEditorFocused() || GetForegroundWindow() != window ||
            GetAsyncKeyState(17) < 0 || GetAsyncKeyState(18) < 0 || GetAsyncKeyState(16) < 0) return false;
        return SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>()) == inputs.Length;
    }
    [DllImport("user32.dll")] internal static extern bool PostMessage(nint hwnd, uint message, nint wparam, nint lparam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
    internal static readonly uint StartupReadyMessage = RegisterWindowMessage("ManagerSpotkaniaSdk.StartupReady.v1");
    internal static readonly uint StartupStartedMessage = RegisterWindowMessage("ManagerSpotkaniaSdk.StartupStarted.v1");
    internal static readonly uint StartupLibraryReadyMessage = RegisterWindowMessage("ManagerSpotkaniaSdk.StartupLibraryReady.v1");
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(uint processId);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(uint eventId, uint flags, string item, nint other);
    internal static void RefreshShortcutIcon(string path) => SHChangeNotify(0x00002000, 0x0005, path, 0);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] static extern int GetSystemMetricsForDpi(int index, uint dpi);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "SendMessageTimeoutW")] static extern nint SendValue(nint hwnd, uint message, nint wparam, nint lparam, uint flags, uint timeout, out nint result);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] static extern int GetFrameAttribute(nint hwnd, int attribute, out Rect bounds, int size);
    internal static Rectangle VisibleBounds(nint hwnd) => GetFrameAttribute(hwnd, 9, out var r, Marshal.SizeOf<Rect>()) == 0 ? Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) : Bounds(hwnd);
    internal static bool PlaceVisibleWindow(nint hwnd, Rectangle desired)
    {
        var outer = Bounds(hwnd); var visible = VisibleBounds(hwnd);
        int left = Math.Clamp(visible.Left - outer.Left, 0, 32), right = Math.Clamp(outer.Right - visible.Right, 0, 32);
        int top = Math.Clamp(visible.Top - outer.Top, 0, 32), bottom = Math.Clamp(outer.Bottom - visible.Bottom, 0, 32);
        return SetWindowPos(hwnd, 0, desired.Left - left, desired.Top - top, desired.Width + left + right, desired.Height + top + bottom, 0x0004 | 0x0010 | 0x0200);
    }
    internal static Size DesktopIconSpacing(nint reference)
    {
        foreach (nint h in Windows().Where(h => Class(h) is "Progman" or "WorkerW"))
        {
            nint list = FindChild(h, "SysListView32");
            if (list != 0 && SendValue(list, 0x1033, 0, 0, 2, 200, out nint spacing) != 0)
            {
                int width = (int)((long)spacing & 0xFFFF), height = (int)(((long)spacing >> 16) & 0xFFFF);
                if (width >= 48 && width <= 600 && height >= 48 && height <= 600) return new(width, height);
            }
        }
        uint dpi = GetDpiForWindow(reference);
        return new(GetSystemMetricsForDpi(38, dpi == 0 ? 96 : dpi), GetSystemMetricsForDpi(39, dpi == 0 ? 96 : dpi));
    }
    internal static IEnumerable<nint> ZoomHomeWindows() => Windows().Where(h => Class(h) == "ZPPTMainFrmWndClassEx" && ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase));
    static IEnumerable<nint> StartupPanels() => Windows().Where(h => Title(h) == ZoomSdk.Title &&
        ProcessName(h).Equals("ManagerSpotkaniaSdk", StringComparison.OrdinalIgnoreCase));
    internal static bool PinStartupLibrary(nint library) => StartupLibraryReadyMessage != 0 &&
        StartupPanels().Any(panel => SendValue(panel, StartupLibraryReadyMessage, library, 0, 3, 1500, out nint accepted) != 0 && accepted == 1);
    internal static void NotifyPanelStartup(bool ready, bool succeeded = true)
    {
        foreach (nint h in StartupPanels())
        {
            GetWindowThreadProcessId(h, out uint pid);
            AllowSetForegroundWindow(pid);
            ShowWindowAsync(h, IsIconic(h) ? 9 : 5);
            PostMessage(h, ready ? StartupReadyMessage : StartupStartedMessage, ready && !succeeded ? -1 : 0, 0);
        }
    }
    [DllImport("user32.dll")] static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] internal static extern nint GetWindow(nint hwnd, uint command);
    [DllImport("user32.dll")] internal static extern bool GetCursorPos(out Point point);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern uint SendInput(uint count, Input[] input, int size);
    [DllImport("user32.dll")] internal static extern bool ShowWindowAsync(nint hwnd, int command);
    [StructLayout(LayoutKind.Sequential)] struct MouseInput { public int X, Y; public uint Data, Flags, Time; public nuint Extra; }
    [StructLayout(LayoutKind.Sequential)] struct KeyboardInput { public ushort Key, Scan; public uint Flags, Time; public nuint Extra; }
    [StructLayout(LayoutKind.Explicit)] struct InputData { [FieldOffset(0)] public MouseInput Mouse; [FieldOffset(0)] public KeyboardInput Key; }
    [StructLayout(LayoutKind.Sequential)] struct Input { public uint Type; public InputData Data; }
    [StructLayout(LayoutKind.Sequential)] struct CursorInfo { public int Size, Flags; public nint Handle; public Point Position; }
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref CursorInfo info);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    internal static bool SendZoomFullScreenShortcut(nint window)
    {
        const ushort alt = 0x12, f = 0x46;
        if (GetForegroundWindow() != window || GetAsyncKeyState(alt) < 0 ||
            GetAsyncKeyState(0x10) < 0 || GetAsyncKeyState(0x11) < 0 || GetAsyncKeyState(f) < 0) return false;
        var input = new (ushort Key, uint Flags)[] { (alt, 0), (f, 0), (f, 2), (alt, 2) }
            .Select(key => new Input { Type = 1, Data = new InputData { Key = new KeyboardInput { Key = key.Key, Flags = key.Flags } } }).ToArray();
        return SendInput((uint)input.Length, input, Marshal.SizeOf<Input>()) == input.Length;
    }
    internal static bool DragPanelDivider(nint root, Point from, Point to)
    {
        bool AtZoom(Point p) => GetAncestor(WindowFromPoint(p), 2) == root;
        if (!AtZoom(from) || !AtZoom(to) || !GetCursorPos(out var previous) || GetAsyncKeyState(1) < 0) return false;
        var current = from;
        try
        {
            if (!SetCursorPos(from.X, from.Y)) return false;
            Thread.Sleep(100);
            var info = new CursorInfo { Size = Marshal.SizeOf<CursorInfo>() };
            if (!GetCursorInfo(ref info) || info.Position != from || !AtZoom(from) || !AtZoom(to) ||
                info.Handle != Cursors.SizeNS.Handle || GetAsyncKeyState(1) < 0) return false;
            bool Mouse(uint flags) => SendInput(1, new[] { new Input { Data = new InputData { Mouse = new MouseInput { Flags = flags } } } }, Marshal.SizeOf<Input>()) == 1;
            if (!Mouse(2)) return false;
            try
            {
                for (int step = 1; step <= 8; step++)
                {
                    Thread.Sleep(18);
                    if (!GetCursorPos(out var p) || p != current) return false;
                    var next = new Point(from.X, from.Y + (to.Y - from.Y) * step / 8);
                    if (!AtZoom(next) || !SetCursorPos(next.X, next.Y)) return false;
                    current = next;
                }
                Thread.Sleep(40);
            }
            finally { Mouse(4); }
            return true;
        }
        finally { if (GetCursorPos(out var p) && p == current) SetCursorPos(previous.X, previous.Y); }
    }
    internal static bool DoubleClickPresentation(nint root, Rectangle display)
    {
        Point center = new(display.Left + display.Width / 2, display.Top + display.Height / 2);
        if (GetAncestor(WindowFromPoint(center), 2) != root) return false;
        GetCursorPos(out Point previous);
        try
        {
            if (!SetCursorPos(center.X, center.Y)) return false;
            Thread.Sleep(120);
            if (GetAncestor(WindowFromPoint(center), 2) != root) return false;
            var clicks = new uint[] { 0x0002, 0x0004, 0x0002, 0x0004 }.Select(flag => new Input { Type = 0, Data = new InputData { Mouse = new MouseInput { Flags = flag } } }).ToArray();
            bool sent = SendInput((uint)clicks.Length, clicks, Marshal.SizeOf<Input>()) == clicks.Length;
            Thread.Sleep(300);
            return sent;
        }
        finally { if (GetCursorPos(out Point current) && current == center) SetCursorPos(previous.X, previous.Y); }
    }
    internal static bool PlacePresentation(nint hwnd, Screen screen)
    {
        var area = screen.WorkingArea;
        return SetWindowPos(hwnd, 0, area.Left + 40, area.Top + 40, Math.Min(1000, Math.Max(200, area.Width - 80)), Math.Min(640, Math.Max(150, area.Height - 80)), 0x0004 | 0x0010 | 0x0200);
    }
    [DllImport("user32.dll")] internal static extern nint WindowFromPoint(Point point);
    [DllImport("user32.dll")] internal static extern nint GetAncestor(nint hwnd, uint flag);
    [DllImport("user32.dll")] static extern bool ScreenToClient(nint hwnd, ref Point point);
    [DllImport("user32.dll")] static extern nint ChildWindowFromPointEx(nint hwnd, Point point, uint flags);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint thread, ref GuiThreadInfo info);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern nint SendMessageTimeout(nint hwnd, uint message, nint wparam, string value, uint flags, uint timeout, out nint result);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern nint SendMessageTimeout(nint hwnd, uint message, nint wparam, StringBuilder value, uint flags, uint timeout, out nint result);
    internal static string ControlText(nint hwnd)
    {
        var buffer = new StringBuilder(512);
        return SendMessageTimeout(hwnd, 0x000D, buffer.Capacity, buffer, 2, 200, out _) != 0 ? buffer.ToString() : "";
    }
    [StructLayout(LayoutKind.Sequential)] struct GuiThreadInfo
    {
        public int Size, Flags;
        public nint Active, Focus, Capture, MenuOwner, MoveSize, Caret;
        public Rect CaretRect;
    }
    internal static bool ClickClient(nint root, Rectangle field)
    {
        if (!IsWindow(root) || field.Width < 2 || field.Height < 2) return false;
        Point screen = new(field.Left + field.Width / 2, field.Top + field.Height / 2);
        nint target = root;
        for (int i = 0; i < 16; i++)
        {
            Point local = screen; if (!ScreenToClient(target, ref local)) return false;
            nint child = ChildWindowFromPointEx(target, local, 7);
            if (child == 0 || child == target) break;
            target = child;
        }
        if (GetAncestor(target, 2) != root) return false;
        Point point = screen; if (!ScreenToClient(target, ref point)) return false;
        nint packed = (nint)((uint)(ushort)point.X | ((uint)(ushort)point.Y << 16));
        return PostMessage(target, 0x0201, 1, packed) && PostMessage(target, 0x0202, 0, packed);
    }
    internal static bool SetDialogEdit(nint root, Rectangle field, string value)
    {
        SetForegroundWindow(root);
        if (!ClickClient(root, field)) return false;
        uint thread = GetWindowThreadProcessId(root, out uint pid);
        Point center = new(field.Left + field.Width / 2, field.Top + field.Height / 2);
        for (int i = 0; i < 10; i++)
        {
            Thread.Sleep(40);
            var info = new GuiThreadInfo { Size = Marshal.SizeOf<GuiThreadInfo>() };
            if (!GetGUIThreadInfo(thread, ref info) || info.Focus == 0) continue;
            GetWindowThreadProcessId(info.Focus, out uint focusedPid);
            // Write only to an actual edit owned by the validated dialog and in
            // the selected field's rectangle. Never type into the active app globally.
            if (focusedPid != pid || GetAncestor(info.Focus, 2) != root || Class(info.Focus) is not ("Edit" or "MeetingNumberEditWnd") || !Bounds(info.Focus).Contains(center)) continue;
            return SendMessageTimeout(info.Focus, 0x000C, 0, value, 2, 500, out _) != 0;
        }
        return false;
    }
    internal static string FocusDescription(nint root)
    {
        uint thread = GetWindowThreadProcessId(root, out uint pid);
        var info = new GuiThreadInfo { Size = Marshal.SizeOf<GuiThreadInfo>() };
        bool ok = GetGUIThreadInfo(thread, ref info);
        GetWindowThreadProcessId(info.Focus, out uint focusedPid);
        return $"FOCUS ok={ok} class={Class(info.Focus)} pidMatch={pid == focusedPid} rootMatch={GetAncestor(info.Focus, 2) == root} bounds={Bounds(info.Focus)}";
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] internal static extern nint FindWindowEx(nint parent, nint after, string? windowClass, string? title);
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
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MonitorInfo
    {
        public int Size;
        public Rect Monitor, Work;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
    }
    internal static string MonitorDevice(nint window)
    {
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>(), Device = "" };
        nint monitor = MonitorFromWindow(window, 0);
        return monitor != 0 && GetMonitorInfo(monitor, ref info) ? info.Device : "";
    }
    internal static bool OwnedBy(nint window, nint owner)
    {
        for (int i = 0; i < 16 && window != 0; i++)
        { window = GetWindow(window, 4); if (window == owner) return true; }
        return false;
    }
    internal static string Class(nint h) { var s = new StringBuilder(256); GetClassName(h, s, s.Capacity); return s.ToString(); }
    internal static string Title(nint h) { var s = new StringBuilder(512); GetWindowText(h, s, s.Capacity); return s.ToString(); }
    internal static Rectangle Bounds(nint h) => GetWindowRect(h, out var r) ? Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) : Rectangle.Empty;
    internal static bool Topmost(nint h) => (GetStyle(h, -20) & 8) != 0;
    internal static bool Cloaked(nint h) => DwmGetWindowAttribute(h, 14, out int value, sizeof(int)) == 0 && value != 0;
    internal static int CloakReason(nint h) => DwmGetWindowAttribute(h, 14, out int value, sizeof(int)) == 0 ? value : 0;
    [ComImport, Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVirtualDesktopManager
    {
        [PreserveSig] int IsWindowOnCurrentVirtualDesktop(nint hwnd, [MarshalAs(UnmanagedType.Bool)] out bool current);
        [PreserveSig] int GetWindowDesktopId(nint hwnd, out Guid desktop);
        [PreserveSig] int MoveWindowToDesktop(nint hwnd, in Guid desktop);
    }
    internal static bool? OnCurrentDesktop(nint h)
    {
        object? manager = null;
        try
        {
            manager = Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("AA509086-5CA9-4C25-8F95-589D3C07B48A"))!);
            return ((IVirtualDesktopManager)manager!).IsWindowOnCurrentVirtualDesktop(h, out bool current) == 0 ? current : null;
        }
        catch { return null; }
        finally { if (manager != null) Marshal.FinalReleaseComObject(manager); }
    }
    internal static IEnumerable<LayerWindow> Layers(IEnumerable<nint> windows, Rectangle display)
    {
        foreach (nint h in windows)
        {
            var bounds = Bounds(h);
            // These shell input surfaces have visible HWNDs but draw no content.
            // They occupy a protected shell band and must not cause endless raising.
            string cls = Class(h);
            bool inputSurface = cls is "EdgeUiInputWndClass" or "EdgeUiInputTopWndClass";
            bool rendered = !inputSurface && bounds.IntersectsWith(display) && IsWindowVisible(h) && !IsIconic(h) && !Cloaked(h) && !EmptyRegion(h);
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
        // EnumWindows omits some UWP presentation frames. FindWindowEx also sees
        // those frames, in window order, even while another app covers them.
        var result = new List<nint>(); var seen = new HashSet<nint>();
        for (nint h = FindWindowEx(0, 0, null, null); h != 0 && result.Count < 8192 && seen.Add(h); h = FindWindowEx(0, h, null, null)) result.Add(h);
        return result;
    }
    internal static bool HasChild(nint h, string name)
    {
        bool found = false;
        EnumChildWindows(h, (c, _) => { if (Class(c) != name) return true; found = true; return false; }, 0);
        return found;
    }
    internal static nint FindChild(nint h, string name)
    {
        nint found = 0;
        EnumChildWindows(h, (c, _) => { if (Class(c) != name) return true; found = c; return false; }, 0);
        return found;
    }
    internal static string ProcessName(nint h)
    {
        try { GetWindowThreadProcessId(h, out var pid); using var p = Process.GetProcessById((int)pid); return p.ProcessName; }
        catch { return ""; }
    }
    internal static bool OnMonitor(nint h, Screen monitor)
    {
        var r = Bounds(h); return r.Width > 100 && r.Height > 100 && MonitorDevice(h).Equals(monitor.DeviceName, StringComparison.OrdinalIgnoreCase);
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
        if (demo) return Native.ProcessName(Handle) == "ManagerSpotkaniaSdk" && Native.Title(Handle).StartsWith("Demo · ");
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
