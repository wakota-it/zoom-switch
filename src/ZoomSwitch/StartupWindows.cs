namespace Ekran;

internal static class StartupWindows
{
    internal static (Rectangle Library, Rectangle Zoom) PrimaryBounds(Rectangle area, Size iconSpacing)
    {
        int margin = Math.Clamp(iconSpacing.Width, 0, area.Width / 4);
        int top = area.Top + Math.Clamp(iconSpacing.Height, 0, area.Height / 4);
        var library = new Rectangle(area.Left + margin, top, area.Width / 3, area.Bottom - top);
        var zoom = Rectangle.FromLTRB(library.Right, top, area.Right, area.Bottom);
        return (library, zoom);
    }
    internal static Point PanelLocation(Rectangle library, Size panel, Rectangle work) => new(
        Math.Clamp(library.Right - panel.Width, work.Left, Math.Max(work.Left, work.Right - panel.Width)),
        Math.Clamp(library.Bottom - panel.Height, work.Top, Math.Max(work.Top, work.Bottom - panel.Height)));

    internal static void PositionPanel(Form panel, bool planned, bool beforeShow = false)
    {
        var screen = Screen.PrimaryScreen;
        if (screen == null) return;
        var anchor = PrimaryBounds(screen.WorkingArea, Native.DesktopIconSpacing(panel.Handle)).Library;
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
        if (secondary == 0) throw new InvalidOperationException(L.T("Nie znaleziono dodatkowego okna Zoom. Włącz Podwójne okno i umieść je na tym monitorze."));
        Native.GetWindowThreadProcessId(secondary, out uint pid);
        var target = new Target(secondary, pid, Native.Class(secondary), Source.Zoom);
        if (!Native.OnMonitor(secondary, screen) || (Native.GetStyle(secondary, -16) & 0x01000000) == 0)
        {
            Native.ShowWindowAsync(secondary, 9); token.WaitHandle.WaitOne(150); token.ThrowIfCancellationRequested();
            if (!target.Alive || Native.HasChild(secondary, "ZPControlPanelClass") || !Native.PlacePresentation(secondary, screen)) throw new InvalidOperationException(L.T("Nie udało się ustawić drugiego okna Zoom."));
            token.WaitHandle.WaitOne(150); token.ThrowIfCancellationRequested();
            if (!target.Safe(screen, false)) throw new InvalidOperationException(L.T("Nie udało się ustawić drugiego okna Zoom."));
            Native.ShowWindowAsync(secondary, 3);
        }
        for (int i = 0; i < 16; i++)
        {
            token.ThrowIfCancellationRequested();
            if (target.Safe(screen, false) && !Native.IsIconic(secondary) && (Native.GetStyle(secondary, -16) & 0x01000000) != 0) return;
            token.WaitHandle.WaitOne(60);
        }
        throw new InvalidOperationException(L.T("Nie udało się ustawić drugiego okna Zoom."));
    }
    internal static void ArrangePrimary(CancellationToken token, Action<string>? progress = null)
    {
        var screen = Screen.PrimaryScreen ?? throw new InvalidOperationException(L.T("Nie udało się ustawić okien na głównym ekranie."));
        var library = Native.Windows().Where(h => Native.Class(h) == "ApplicationFrameWindow" && Native.Title(h).Contains("JW Library", StringComparison.OrdinalIgnoreCase) && Native.OnMonitor(h, screen) && Native.IsWindowVisible(h) && !Native.Cloaked(h)).ToArray();
        var meeting = Meetings().Where(h => Native.HasChild(h, "ZPControlPanelClass")).ToArray();
        if (library.Length != 1 || meeting.Length != 1) throw new InvalidOperationException(L.T("Nie udało się ustawić okien na głównym ekranie."));
        progress?.Invoke(L.T("Otwieram panele uczestników i prowadzącego…"));
        var panels = new MeetingControls(token);
        panels.PrepareStartupPanels();
        progress?.Invoke(L.T("Ustawiam okna na monitorach…"));
        var bounds = PrimaryBounds(screen.WorkingArea, Native.DesktopIconSpacing(library[0]));
        Native.ShowWindowAsync(library[0], 9); Native.ShowWindowAsync(meeting[0], 9);
        token.WaitHandle.WaitOne(180); token.ThrowIfCancellationRequested();
        if (!Native.PlaceVisibleWindow(library[0], bounds.Library) || !Native.PlaceVisibleWindow(meeting[0], bounds.Zoom)) throw new InvalidOperationException(L.T("Nie udało się ustawić okien na głównym ekranie."));
        token.WaitHandle.WaitOne(180); token.ThrowIfCancellationRequested();
        bool Near(Rectangle actual, Rectangle desired) => Math.Abs(actual.Left - desired.Left) <= 3 && Math.Abs(actual.Top - desired.Top) <= 3 && Math.Abs(actual.Width - desired.Width) <= 3 && Math.Abs(actual.Height - desired.Height) <= 3;
        if (!Near(Native.VisibleBounds(library[0]), bounds.Library) || !Near(Native.VisibleBounds(meeting[0]), bounds.Zoom))
            throw new InvalidOperationException(L.T("Nie udało się ustawić okien na głównym ekranie."));
        foreach (nint home in Native.ZoomHomeWindows()) Native.ShowWindowAsync(home, 0);
        panels.VerifyDockedPanels();
        // A floating panel or an obscured divider must not block startup.
        panels.FitHostTools();
    }
    internal static void ShowHome()
    {
        foreach (nint home in Native.ZoomHomeWindows()) if (!Native.IsWindowVisible(home) || Native.IsIconic(home)) Native.ShowWindowAsync(home, Native.IsIconic(home) ? 9 : 5);
    }
}
