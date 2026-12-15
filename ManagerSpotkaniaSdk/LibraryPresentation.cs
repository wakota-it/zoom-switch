using System.Diagnostics;

namespace Ekran;

// Fullscreen-to-maximized workflow informed by JWMediaFix (MIT), Unnamed250.
// Attribution and license are included in THIRD-PARTY-NOTICES.txt.
internal static class LibraryPresentation
{
    internal static void Probe(Action<string> output)
    {
        foreach (nint h in Native.Windows().Where(h => Native.Class(h) == "ApplicationFrameWindow" && Native.Title(h).Contains("JW Library", StringComparison.OrdinalIgnoreCase)))
        {
            output($"FRAME {h} monitor={Native.MonitorDevice(h)} style={Native.GetStyle(h, -16):X8}");
            Native.EnumChildWindows(h, (child, _) => { string text = Native.ControlText(child); output($"CHILD class={Native.Class(child)} visible={Native.IsWindowVisible(child)} jw={text == "JW Library"} coreInput={text == "CoreInput"}"); return true; }, 0);
        }
    }
    internal static Screen? Display(Settings settings) => Screen.AllScreens.FirstOrDefault(s => !s.Primary && s.DeviceName == settings.Monitor)
        ?? (settings.Monitor == "" ? Screen.AllScreens.FirstOrDefault(s => !s.Primary) : null);
    internal static bool Windowed(Target target) => (Native.GetStyle(target.Handle, -16) & 0x00C00000) != 0;
    internal static void Prepare(Settings settings, CancellationToken token)
    {
        var screen = Display(settings);
        if (screen == null) return;
        var existing = Finder.Find(screen, false).Library;
        if (existing != null && existing.Safe(screen, false) && Windowed(existing) && !Native.Cloaked(existing.Handle) && !Native.IsIconic(existing.Handle) && (Native.GetStyle(existing.Handle, -16) & 0x01000000) != 0) return;
        var initialMain = Native.Windows().FirstOrDefault(h => Native.Class(h) == "ApplicationFrameWindow" && Native.Title(h).Contains("JW Library", StringComparison.OrdinalIgnoreCase) && Native.MonitorDevice(h) != screen.DeviceName && Native.IsWindowVisible(h));
        if (initialMain != 0) Native.SetForegroundWindow(initialMain);
        var watch = Stopwatch.StartNew();
        Target? media = null;
        while (watch.ElapsedMilliseconds < 8000)
        {
            token.ThrowIfCancellationRequested();
            media = Finder.Find(screen, false).Library;
            if (media != null && media.Safe(screen, false) && Native.IsWindowVisible(media.Handle) && !Native.Cloaked(media.Handle)) break;
            // Hold main-view focus only during initialization, before the media view exists.
            var main = Native.Windows().FirstOrDefault(h => Native.Class(h) == "ApplicationFrameWindow" && Native.Title(h).Contains("JW Library", StringComparison.OrdinalIgnoreCase) && Native.MonitorDevice(h) != screen.DeviceName && Native.IsWindowVisible(h));
            if (main != 0) Native.SetForegroundWindow(main);
            token.WaitHandle.WaitOne(120);
        }
        if (media == null || !media.Safe(screen, false)) throw new InvalidOperationException(L.T("Nie znaleziono dodatkowego okna JW Library na wybranym monitorze."));
        if (!Windowed(media))
        {
            token.WaitHandle.WaitOne(300); token.ThrowIfCancellationRequested();
            if (!media.Safe(screen, false) || !Native.DoubleClickPresentation(media.Handle, screen.Bounds))
                throw new InvalidOperationException(L.T("Nie udało się przygotować drugiego okna JW Library."));
        }
        Align(media, screen, token);
    }
    internal static void TestCycle(Settings settings, CancellationToken token)
    {
        var screen = Display(settings) ?? throw new InvalidOperationException("Presentation display missing");
        var media = Finder.Find(screen, false).Library ?? throw new InvalidOperationException("JW presentation missing");
        var others = Native.Windows().Where(h => h != media.Handle && Native.Class(h) == "ApplicationFrameWindow" && Native.Title(h).Contains("JW Library", StringComparison.OrdinalIgnoreCase)).ToDictionary(h => h, Native.Bounds);
        if (Windowed(media))
        {
            if (!Native.DoubleClickPresentation(media.Handle, screen.Bounds)) throw new InvalidOperationException("JW fullscreen toggle failed");
            for (int i = 0; i < 16 && media.Alive && Windowed(media); i++) token.WaitHandle.WaitOne(60);
            if (!media.Alive || Windowed(media)) throw new InvalidOperationException("JW exclusive fullscreen was not entered");
        }
        Prepare(settings, token);
        foreach (var other in others) if (Native.IsWindow(other.Key) && Native.Bounds(other.Key) != other.Value) throw new InvalidOperationException("JW main window bounds changed");
    }
    internal static void Align(Target media, Screen screen, CancellationToken token)
    {
        if (!media.Alive || Native.Class(media.Handle) != "ApplicationFrameWindow" || !Native.Title(media.Handle).Contains("JW Library", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(L.T("Nie udało się przygotować drugiego okna JW Library."));
        if (!media.Alive) throw new InvalidOperationException(L.T("Nie udało się przygotować drugiego okna JW Library."));
        Native.ShowWindowAsync(media.Handle, 9);
        token.WaitHandle.WaitOne(200); token.ThrowIfCancellationRequested();
        if (!media.Alive || !Native.PlacePresentation(media.Handle, screen)) throw new InvalidOperationException(L.T("Nie udało się przygotować drugiego okna JW Library."));
        token.WaitHandle.WaitOne(200); token.ThrowIfCancellationRequested();
        if (!media.Alive || !Native.OnMonitor(media.Handle, screen)) throw new InvalidOperationException(L.T("Nie udało się przygotować drugiego okna JW Library."));
        Native.ShowWindowAsync(media.Handle, 3);
        for (int i = 0; i < 16; i++)
        {
            token.ThrowIfCancellationRequested();
            if (media.Safe(screen, false) && Windowed(media) && !Native.IsIconic(media.Handle) && (Native.GetStyle(media.Handle, -16) & 0x01000000) != 0) return;
            token.WaitHandle.WaitOne(60);
        }
        throw new InvalidOperationException(L.T("Nie udało się przygotować drugiego okna JW Library."));
    }
}
