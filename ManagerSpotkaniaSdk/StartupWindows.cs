namespace Ekran;

internal static class StartupWindows
{
    internal static (Rectangle Library, Rectangle Zoom) PrimaryBounds(Rectangle area, Size iconSpacing, WindowLayout layout)
    {
        int left = Math.Clamp(layout.Left ?? iconSpacing.Width, 0, area.Width / 4), right = Math.Clamp(layout.Right, 0, area.Width / 4);
        int gap = Math.Clamp(layout.Gap, 0, area.Width / 4), bottom = Math.Clamp(layout.Bottom, 0, area.Height / 4);
        int top = area.Top + Math.Clamp(layout.Top ?? iconSpacing.Height, 0, area.Height / 4);
        int jw = (area.Width - left - right - gap) * Math.Clamp(layout.JwPercent, 10, 90) / 100;
        var library = new Rectangle(area.Left + left, top, jw, area.Bottom - bottom - top);
        var zoom = Rectangle.FromLTRB(library.Right + gap, top, area.Right - right, area.Bottom - bottom);
        return (library, zoom);
    }
    internal static Point PanelLocation(Rectangle library, Size panel, Rectangle work) => new(
        Math.Clamp(library.Right - panel.Width, work.Left, Math.Max(work.Left, work.Right - panel.Width)),
        Math.Clamp(library.Bottom - panel.Height, work.Top, Math.Max(work.Top, work.Bottom - panel.Height)));

    internal static void PositionPanel(Form panel, bool planned, bool beforeShow = false)
    {
        var screen = Screen.PrimaryScreen;
        if (screen == null) return;
        var anchor = PrimaryBounds(screen.WorkingArea, Native.DesktopIconSpacing(panel.Handle), Settings.Load().Windows).Library;
        if (!planned)
        {
            var library = Native.Windows().Where(h => Native.Class(h) == "ApplicationFrameWindow" && Native.Title(h).Contains("JW Library", StringComparison.OrdinalIgnoreCase) && Native.OnMonitor(h, screen) && Native.IsWindowVisible(h) && !Native.Cloaked(h)).ToArray();
            if (library.Length == 1) anchor = Native.VisibleBounds(library[0]);
        }
        if (beforeShow) panel.Location = PanelLocation(anchor, panel.Size, screen.WorkingArea);
        else
        {
            var bounds = Native.VisibleBounds(panel.Handle);
            var position = PanelLocation(anchor, bounds.Size, screen.WorkingArea);
            Native.PlaceVisibleWindow(panel.Handle, new Rectangle(position, bounds.Size));
        }
    }
    internal static void PlacePanel(Form panel, bool planned = false)
    {
        if (panel.IsDisposed || panel.Disposing) return;
        if (panel.WindowState == FormWindowState.Minimized) panel.WindowState = FormWindowState.Normal;
        panel.Show();
        PositionPanel(panel, planned);
        panel.BringToFront(); panel.Activate();
    }
    internal static bool KeepProgressVisible(nint window)
    {
        if (!Native.IsWindow(window) || !Native.IsWindowVisible(window) || Native.IsIconic(window)) return false;
        Native.GetWindowThreadProcessId(window, out uint pid);
        if (pid != Environment.ProcessId) return false;
        var bounds = Native.VisibleBounds(window);
        if (!Native.Topmost(window) || Rules.IsCovered(window, bounds, Native.Layers(Native.Windows(), bounds))) return Native.Raise(window);
        return true;
    }
    static List<nint> Meetings() => Native.Windows().Where(h => Native.Class(h) == "ConfMultiTabContentWndClass" && Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase) && Native.HasChild(h, "VideoContainerWndClass")).ToList();
    static bool FullScreenOn(nint window, Screen screen)
    {
        Native.GetWindowThreadProcessId(window, out uint pid);
        return new Target(window, pid, Native.Class(window), Source.Zoom).Safe(screen, false) && Native.IsWindowVisible(window) && !Native.IsIconic(window) &&
            !Native.Cloaked(window) && (Native.GetStyle(window, -16) & 0x00C00000) == 0 && Native.VisibleBounds(window) == screen.Bounds;
    }

    // Cheap check before showing Zoom: false only when the second meeting window exists and is not full screen on the presentation monitor.
    internal static bool SecondaryZoomReady(Settings settings)
    {
        if (LibraryPresentation.Display(settings) is not Screen screen) return true;
        var windows = Meetings();
        var candidates = windows.Where(h => !Native.HasChild(h, "ZPControlPanelClass")).ToArray();
        return !windows.Any(h => Native.HasChild(h, "ZPControlPanelClass")) || candidates.Length != 1 || FullScreenOn(candidates[0], screen);
    }

    internal static void PrepareSecondaryZoom(Settings settings, CancellationToken token)
    {
        var screen = LibraryPresentation.Display(settings);
        if (screen == null) return;
        nint secondary = 0;
        for (int i = 0; i < 40; i++)
        {
            token.ThrowIfCancellationRequested();
            var windows = Meetings();
            var candidates = windows.Where(h => !Native.HasChild(h, "ZPControlPanelClass")).ToArray();
            if (windows.Any(h => Native.HasChild(h, "ZPControlPanelClass")) && candidates.Length == 1) { secondary = candidates[0]; break; }
            token.WaitHandle.WaitOne(100);
        }
        if (secondary == 0) throw new InvalidOperationException(L.T("Nie znaleziono dodatkowego okna Zoom. Włącz drugi ekran Zoom i umieść go na tym monitorze."));
        Native.GetWindowThreadProcessId(secondary, out uint pid);
        var target = new Target(secondary, pid, Native.Class(secondary), Source.Zoom);
        bool FullScreen() => FullScreenOn(secondary, screen);
        if (FullScreen()) return;
        if (!Native.OnMonitor(secondary, screen) || Native.IsIconic(secondary))
        {
            Native.ShowWindowAsync(secondary, 9); token.WaitHandle.WaitOne(150); token.ThrowIfCancellationRequested();
            if (!target.Alive || Native.HasChild(secondary, "ZPControlPanelClass") || !Native.PlacePresentation(secondary, screen)) throw new InvalidOperationException(L.T("Nie udało się ustawić drugiego okna Zoom."));
            token.WaitHandle.WaitOne(150); token.ThrowIfCancellationRequested();
            if (!target.Safe(screen, false)) throw new InvalidOperationException(L.T("Nie udało się ustawić drugiego okna Zoom."));
        }
        if (!target.Safe(screen, false) || !Native.IsWindowVisible(secondary) || Native.Cloaked(secondary))
            throw new InvalidOperationException(L.T("Nie udało się ustawić drugiego okna Zoom."));
        Native.SetForegroundWindow(secondary);
        for (int i = 0; i < 8 && Native.GetForegroundWindow() != secondary; i++)
        {
            token.ThrowIfCancellationRequested();
            token.WaitHandle.WaitOne(50);
        }
        token.ThrowIfCancellationRequested();
        if (!target.Safe(screen, false) || !Native.SendZoomFullScreenShortcut(secondary))
            throw new InvalidOperationException(L.T("Nie udało się włączyć pełnego ekranu w drugim oknie Zoom."));
        for (int i = 0; i < 24; i++)
        {
            token.ThrowIfCancellationRequested();
            if (FullScreen()) return;
            token.WaitHandle.WaitOne(60);
        }
        throw new InvalidOperationException(L.T("Nie udało się włączyć pełnego ekranu w drugim oknie Zoom."));
    }
    internal static void ArrangePrimary(CancellationToken token, Action<string>? progress = null,
        bool participantsOpened = false, Action<string>? timing = null)
    {
        var screen = Screen.PrimaryScreen ?? throw new InvalidOperationException(L.T("Nie udało się ustawić okien na głównym ekranie."));
        var library = Native.Windows().Where(h => Native.Class(h) == "ApplicationFrameWindow" && Native.Title(h).Contains("JW Library", StringComparison.OrdinalIgnoreCase) && Native.OnMonitor(h, screen) && Native.IsWindowVisible(h) && !Native.Cloaked(h)).ToArray();
        var meeting = Meetings().Where(h => Native.HasChild(h, "ZPControlPanelClass")).ToArray();
        if (library.Length != 1 || meeting.Length != 1) throw new InvalidOperationException(L.T("Nie udało się ustawić okien na głównym ekranie."));
        var panels = new MeetingControls(token);
        if (!participantsOpened)
        {
            progress?.Invoke(L.T("Otwieram panele uczestników i prowadzącego…"));
            panels.EnsureParticipantsOpen();
            timing?.Invoke("Participants opened from the toolbar");
        }
        progress?.Invoke(L.T("Ustawiam okna na monitorach…"));
        var bounds = PrimaryBounds(screen.WorkingArea, Native.DesktopIconSpacing(library[0]), Settings.Load().Windows);
        Native.ShowWindowAsync(library[0], 9); Native.ShowWindowAsync(meeting[0], 9);
        token.WaitHandle.WaitOne(180); token.ThrowIfCancellationRequested();
        bool Near(Rectangle actual, Rectangle desired) => Math.Abs(actual.Left - desired.Left) <= 3 && Math.Abs(actual.Top - desired.Top) <= 3 && Math.Abs(actual.Width - desired.Width) <= 3 && Math.Abs(actual.Height - desired.Height) <= 3;
        // A window coming from another monitor or a maximized state can land a few pixels off
        // on the first move (frame and DPI change mid-move); a second move lands exactly.
        for (int attempt = 1; ; attempt++)
        {
            if (!Native.PlaceVisibleWindow(library[0], bounds.Library) || !Native.PlaceVisibleWindow(meeting[0], bounds.Zoom)) throw new InvalidOperationException(L.T("Nie udało się ustawić okien na głównym ekranie."));
            token.WaitHandle.WaitOne(180); token.ThrowIfCancellationRequested();
            if (Near(Native.VisibleBounds(library[0]), bounds.Library) && Near(Native.VisibleBounds(meeting[0]), bounds.Zoom)) break;
            if (attempt == 3) throw new InvalidOperationException(L.T("Nie udało się ustawić okien na głównym ekranie."));
            timing?.Invoke("Windows off target; placing again");
        }
        foreach (nint home in Native.ZoomHomeWindows()) Native.ShowWindowAsync(home, 0);
        timing?.Invoke("Primary windows placed");
        progress?.Invoke(L.T("Otwieram panele uczestników i prowadzącego…"));
        // Open the host pane after the last resize. Resizing with both panes
        // open can make Zoom discard the participants pane and require reopening.
        if (!panels.EnsureHostToolsOpen()) { timing?.Invoke("Host tools panel off or missing; skipped"); return; }
        timing?.Invoke("Host tools open");
        panels.VerifyDockedPanels(reuseSnapshot: true);
        timing?.Invoke("Docked panel order verified");
        // A floating panel or an obscured divider must not block startup.
        panels.FitHostTools();
        timing?.Invoke("Panel divider checked");
    }
}

// A small gap between the windows and above the taskbar keeps Zoom from shifting when sharing starts.
internal sealed class WindowLayout
{
    public int JwPercent { get; set; } = 33;
    public int Gap { get; set; } = 16;
    public int Bottom { get; set; } = 16;
    public int? Left { get; set; }
    public int? Top { get; set; }
    public int Right { get; set; }
}
