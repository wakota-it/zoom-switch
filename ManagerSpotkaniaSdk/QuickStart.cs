using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Automation;

namespace Ekran;

internal static class QuickStart
{
    internal static string NormalizeId(string text) => Regex.Replace(text.Trim(), @"[\s\-]", "");
    internal static bool ValidId(string text) => Regex.IsMatch(NormalizeId(text), @"^[0-9]{9,11}$");
    internal static string Protect(string text) => text.Length == 0 ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser));
    internal static string Unprotect(string text) => text.Length == 0 ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(text), null, DataProtectionScope.CurrentUser));
    static bool IsMeetingOpen() => Native.Windows().Any(h => Native.IsWindowVisible(h) && Native.Class(h) == "ConfMultiTabContentWndClass" && Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase));
    static string ZoomPath()
    {
        var paths = new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zoom", "bin", "Zoom.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Zoom", "bin", "Zoom.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Zoom", "bin", "Zoom.exe") };
        return paths.FirstOrDefault(File.Exists) ?? throw new InvalidOperationException(L.T("Nie znaleziono zainstalowanej aplikacji Zoom."));
    }

    // JW on the presentation monitor, full screen and pinned above other windows.
    static void PlaceLibrary(Settings settings, Action<string> progress, CancellationToken token, Action<string> Timing)
    {
        progress(L.T("Uruchamiam JW Library…"));
        LibraryLauncher.LaunchReady(token);
        progress(L.T("Przygotowuję drugi ekran JW Library…"));
        LibraryPresentation.Prepare(settings, token);
        Timing("JW presentation ready");
        if (LibraryPresentation.Display(settings) is Screen presentation)
        {
            var library = Finder.Find(presentation, false).Library;
            if (library == null || !Native.PinStartupLibrary(library.Handle))
                throw new InvalidOperationException(L.T("Nie udało się ustawić okna prezentacji JW Library na wierzchu."));
            var pin = Stopwatch.StartNew();
            while (library.Alive && !Native.Topmost(library.Handle) && pin.ElapsedMilliseconds < 1200)
            {
                token.ThrowIfCancellationRequested();
                token.WaitHandle.WaitOne(50);
            }
            if (!library.Safe(presentation, false) || !Native.Topmost(library.Handle))
                throw new InvalidOperationException(L.T("Nie udało się ustawić okna prezentacji JW Library na wierzchu."));
            Timing("JW presentation is topmost");
        }
    }

    // "Ustaw okna": puts JW and the second Zoom window right on the presentation monitor; media is untouched.
    internal static void ArrangeWindows(Settings settings, Action<string> progress, CancellationToken token, bool zoomOnly = false)
    {
        if (zoomOnly) { if (IsMeetingOpen()) StartupWindows.PrepareSecondaryZoom(settings, token); return; }
        // The panel re-applies the chosen tile afterwards, so JW is not pinned here.
        progress(L.T("Przygotowuję drugi ekran JW Library…"));
        LibraryLauncher.LaunchReady(token);
        LibraryPresentation.Prepare(settings, token);
        if (!IsMeetingOpen()) { progress(L.T("Okna ustawione.")); return; }
        progress(L.T("Ustawiam okna na monitorach…"));
        StartupWindows.PrepareSecondaryZoom(settings, token);
        // Same primary layout as the desktop shortcut: JW and Zoom side by side with the docked panels.
        StartupWindows.ArrangePrimary(token, progress);
        progress(L.T("Okna ustawione."));
    }

    internal static void Launch(Settings settings, Action<string> progress, CancellationToken token)
    {
        var clock = Stopwatch.StartNew();
        void Timing(string phase) => Console.WriteLine($"@timing {clock.ElapsedMilliseconds} ms: {phase}");
        if (!settings.QuickStartEnabled || !ValidId(settings.MeetingId))
            throw new InvalidOperationException(L.T("Włącz Szybki start i wpisz poprawne ID spotkania w ustawieniach."));
        if (!ZoomOAuth.HasSavedSession) throw new InvalidOperationException(L.T("Połącz konto Zoom w Ustawieniach → Start."));
        // A meeting already open is not started again; only the windows are put right and media is left alone.
        bool already = IsMeetingOpen();

        PlaceLibrary(settings, progress, token, Timing);
        string meetingId = NormalizeId(settings.MeetingId);
        bool participantsOpened = false;
        if (!already)
        {
            if (IsMeetingOpen()) throw new InvalidOperationException(L.T("Zoom jest już w spotkaniu. Nie uruchomiono drugiej konferencji."));

            progress(L.T("Uruchamiam spotkanie przez Zoom SDK…"));
            var zoom = new ProcessStartInfo(ZoomPath()) { UseShellExecute = true, WindowStyle = ProcessWindowStyle.Normal }; // Shell launch: Zoom must not inherit our redirected stdout pipe.
            using (Process.Start(zoom)) { }
            var ready = Stopwatch.StartNew();
            while (!Native.ZoomHomeWindows().Any() && ready.Elapsed < TimeSpan.FromSeconds(15))
            {
                token.ThrowIfCancellationRequested();
                token.WaitHandle.WaitOne(120);
            }
            if (IsMeetingOpen()) throw new InvalidOperationException(L.T("Zoom jest już w spotkaniu. Nie uruchomiono drugiej konferencji."));
            ZoomSdk.Run("launch", meetingId, line =>
            {
                if (line == "@participants-open") participantsOpened = true;
                else progress(line);
            }, token, Timing).GetAwaiter().GetResult();

            var timeout = Stopwatch.StartNew();
            while (!IsMeetingOpen() && timeout.Elapsed < TimeSpan.FromSeconds(30))
            {
                token.ThrowIfCancellationRequested();
                token.WaitHandle.WaitOne(120);
            }
            if (!IsMeetingOpen()) throw new TimeoutException("Zoom SDK zaakceptował polecenie, ale konferencja się nie otworzyła.");
        }
        LibraryLauncher.EnsureOpen(token);
        Timing("Main meeting window ready");
        progress(L.T("Ustawiam okna na monitorach…"));
        StartupWindows.PrepareSecondaryZoom(settings, token);
        Timing("Second Zoom window ready");
        StartupWindows.ArrangePrimary(token, progress, participantsOpened, Timing);
        if (already) { progress(L.T("Zoom był już w spotkaniu. Ustawiono okna na monitorach.")); return; }
        ZoomSdk.Run("standby", meetingId, progress: progress, cancellation: token, timing: Timing).GetAwaiter().GetResult();
        Timing("Final startup media verified");
        progress(L.T("Spotkanie otwarte. Audio i kamera pozostają wyłączone."));
    }
}

internal static class QuickStartShortcut
{
    const string Marker = "ManagerSpotkaniaSdk.QuickStart.v1";
    internal const string IconName = "SzybkiStart.ico";
    internal static string ShortcutPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MANAGER SPOTKANIA SDK - Szybki start.lnk");
    internal static void Sync(bool enabled, string? path = null)
    {
        bool desktop = path == null;
        path ??= ShortcutPath;
        if (!desktop && !enabled && !File.Exists(path)) return;
        object? shell = null, shortcut = null;
        try
        {
            shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!);
            dynamic sh = shell!;
            if (!enabled && !File.Exists(path)) return;
            shortcut = sh.CreateShortcut(path);
            dynamic link = shortcut;
            if (File.Exists(path) && (string)link.Description != Marker) throw new IOException(L.T("Na pulpicie istnieje inny skrót o tej nazwie. Nie został zmieniony."));
            if (!enabled) { File.Delete(path); return; }
            link.TargetPath = Environment.ProcessPath!;
            link.Arguments = "--quick-start";
            link.WorkingDirectory = AppContext.BaseDirectory;
            string iconPath = Path.Combine(desktop ? AppContext.BaseDirectory : Path.GetDirectoryName(Path.GetFullPath(path))!, IconName);
            using (var resource = typeof(QuickStartShortcut).Assembly.GetManifestResourceStream("Ekran.Assets.QuickStart.ico")!)
            using (var data = new MemoryStream())
            {
                resource.CopyTo(data);
                byte[] bytes = data.ToArray();
                if (!File.Exists(iconPath) || !File.ReadAllBytes(iconPath).AsSpan().SequenceEqual(bytes)) File.WriteAllBytes(iconPath, bytes);
            }
            link.IconLocation = iconPath + ",0";
            link.Description = Marker;
            link.Save();
            if (desktop) Native.RefreshShortcutIcon(path);
        }
        finally
        {
            if (shortcut != null && Marshal.IsComObject(shortcut)) Marshal.FinalReleaseComObject(shortcut);
            if (shell != null && Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell);
        }
    }
}

internal sealed class LoadingSpinner : Control
{
    readonly Stopwatch animationClock = Stopwatch.StartNew();
    public LoadingSpinner()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        BackColor = Theme.Bg; Size = new(42, 42); TabStop = false;
    }
    internal void Stop() { Visible = false; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float inset = Math.Max(3, DeviceDpi / 96f * 3);
        var ring = new RectangleF(inset, inset, Width - 2 * inset - 1, Height - 2 * inset - 1);
        using var track = new Pen(Theme.Surface, inset); g.DrawEllipse(track, ring);
        using var arc = new Pen(Theme.Purple, inset) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
        g.DrawArc(arc, ring, (float)(animationClock.Elapsed.TotalMilliseconds * 8 / 30 % 360), 250);
    }
}

internal sealed class QuickStartForm : ProgressWindow
{
    internal bool Succeeded { get; private set; }
    readonly CancellationTokenSource cancellation;
    readonly Label status;
    public QuickStartForm(Settings settings, bool preview = false, CancellationToken externalCancellation = default)
    {
        cancellation = CancellationTokenSource.CreateLinkedTokenSource(externalCancellation);
        Text = L.T("Szybki start"); Icon = Theme.Icon(); ClientSize = new(480, 216);
        StartPosition = FormStartPosition.CenterScreen; ShowInTaskbar = preview;
        Controls.Add(Theme.Label(L.T("Uruchamianie aplikacji"), 24, 21, 432, 35, 16, Theme.Text, FontStyle.Bold));
        var spinner = new LoadingSpinner { Location = new(26, 82), AccessibleName = L.T("Uruchamianie aplikacji") }; Controls.Add(spinner);
        status = Theme.Label(L.T("Uruchamiam JW Library…"), 88, 76, 366, 80, 11, Theme.Text); Controls.Add(status);
        status.TextAlign = ContentAlignment.MiddleLeft;
        // The text box and spinner share one vertical center, including wrapped translations.
        spinner.Top = status.Top + (status.Height - spinner.Height) / 2;
        var close = Theme.Button(L.T("Zamknij"), 351, 166, 105, 32); Controls.Add(close);
        close.Click += (_, _) => Close();
        long lastFrame = 0; var frameGaps = new List<long>();
        glowTimer.Tick += (_, _) =>
        {
            long now = glowClock.ElapsedMilliseconds;
            if (preview && lastFrame != 0) frameGaps.Add(now - lastFrame);
            lastFrame = now; Invalidate(); spinner.Invalidate();
        };
        if (preview) FormClosed += (_, _) => Console.WriteLine($"PREVIEW_FRAMES={frameGaps.Count};MAX_GAP_MS={(frameGaps.Count > 0 ? frameGaps.Max() : 0)};GAPS_OVER_100_MS={frameGaps.Count(gap => gap > 100)}");
        FormClosing += (_, _) => { spinner.Stop(); cancellation.Cancel(); };
        Shown += async (_, _) =>
        {
            if (cancellation.IsCancellationRequested) { Close(); return; }
            var timings = new List<string>();
            try
            {
                var progress = new Progress<string>(message => { if (!IsDisposed) status.Text = message; });
                if (preview)
                {
                    foreach (string step in new[] { "Uruchamiam JW Library…", "Przygotowuję drugi ekran JW Library…", "Otwieram okno dołączania Zoom…", "Ustawiam okna na monitorach…" })
                    { status.Text = L.T(step); await Task.Delay(5000, cancellation.Token); }
                }
                else await MeetingWorker.Run("quick-start", message => ((IProgress<string>)progress).Report(message), cancellation.Token, TimeSpan.FromSeconds(115), line => timings.Add(line));
                if (!IsDisposed) { await Task.Delay(600); if (!IsDisposed) { Succeeded = true; Close(); } }
            }
            catch (OperationCanceledException) { }
            catch (Exception e) { if (!IsDisposed) { spinner.Stop(); StopGlow(); status.Text = e.Message; } }
            finally
            {
                // Durations and phase labels only: no IDs, codes, names or tokens.
                try { if (timings.Count > 0) File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "czas-startu.txt"), timings); } catch { }
            }
        };
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) cancellation.Dispose();
        base.Dispose(disposing);
    }
}
