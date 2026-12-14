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
    internal static bool MeetingIdValueMatches(string actual, string expected)
    {
        // Zoom 7 appends a localized "required" annotation to ValuePattern.Value.
        var match = Regex.Match(actual, @"^\s*([0-9][0-9\s-]*)(?:[^0-9]*)$");
        return match.Success && NormalizeId(match.Groups[1].Value) == NormalizeId(expected);
    }
    internal static string Protect(string text) => text.Length == 0 ? "" : Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser));
    internal static string Unprotect(string text) => text.Length == 0 ? "" : Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(text), null, DataProtectionScope.CurrentUser));
    internal static bool AudioOffName(string name)
    {
        string n = name.ToLowerInvariant();
        return new[] { "audio", "dźwię", "звук", "аудио", "garso" }.Any(n.Contains) && new[] { "don't", "do not", "nie ", "не ", "nejung" }.Any(n.Contains);
    }
    internal static bool VideoOffName(string name)
    {
        string n = name.ToLowerInvariant();
        return new[] { "video", "wideo", "видео", "vaizd" }.Any(n.Contains) && new[] { "off", "wyłącz", "wyłacz", "выключ", "отключ", "išjung" }.Any(n.Contains);
    }
    internal static bool PasscodeContext(string text)
    {
        string n = text.ToLowerInvariant();
        return new[] { "meeting", "spotkani", "konferenc", "конференц", "susitik" }.Any(n.Contains) &&
            new[] { "passcode", "meeting password", "kod dostępu", "парол", "код доступа", "prieigos kod" }.Any(n.Contains);
    }
    static readonly string[] JoinNames = { "Join", "Join Meeting", "Dołącz", "Dołącz do spotkania", "Войти", "Войти в конференцию", "Подключиться", "Подключиться к конференции", "Присоединиться к конференции", "Присоединиться", "Prisijungti" };
    internal static bool JoinName(string name) => JoinNames.Contains(name.Trim(), StringComparer.OrdinalIgnoreCase);
    internal static bool MeetingIdName(string name)
    {
        string n = name.ToLowerInvariant();
        return new[] { "meeting id", "ident. spotkania", "identyfikator spotkania", "идентификатор конференции", "идентификатор собрания", "susitikimo id" }.Any(n.Contains);
    }
    static bool IsMeetingOpen() => Native.Windows().Any(h => Native.IsWindowVisible(h) && Native.Class(h) == "ConfMultiTabContentWndClass" && Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase));
    static IEnumerable<nint> ZoomDialogs()
    {
        var ids = new HashSet<uint>();
        foreach (var process in Process.GetProcessesByName("Zoom"))
            using (process) ids.Add((uint)process.Id);
        foreach (nint h in Native.Windows())
        {
            Native.GetWindowThreadProcessId(h, out uint pid);
            if (ids.Contains(pid) && Native.IsWindowVisible(h) && Native.Class(h) != "ConfMultiTabContentWndClass") yield return h;
        }
    }
    static List<AutomationElement> Controls(AutomationElement root, System.Windows.Automation.ControlType type)
    {
        var cache = new CacheRequest { TreeScope = TreeScope.Element, AutomationElementMode = AutomationElementMode.Full };
        cache.Add(AutomationElement.NameProperty); cache.Add(AutomationElement.IsEnabledProperty); cache.Add(AutomationElement.IsOffscreenProperty);
        if (type == System.Windows.Automation.ControlType.Edit)
        { cache.Add(AutomationElement.IsPasswordProperty); cache.Add(AutomationElement.NativeWindowHandleProperty); cache.Add(AutomationElement.BoundingRectangleProperty); }
        using var scope = cache.Activate();
        return root.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, type)).Cast<AutomationElement>().ToList();
    }
    static string Name(AutomationElement e) => e.Cached.Name;
    static bool Available(AutomationElement e) => e.Cached.IsEnabled && !e.Cached.IsOffscreen;
    internal static void ProbeJoin(Action<string> output)
    {
        foreach (nint h in ZoomDialogs().Where(h => Native.Title(h).Length > 0))
        {
            var root = AutomationElement.FromHandle(h);
            var checks = Controls(root, System.Windows.Automation.ControlType.CheckBox);
            if (!checks.Any(e => AudioOffName(e.Current.Name))) continue;
            output("ROOT " + Native.Class(h));
            foreach (var e in checks.Concat(Controls(root, System.Windows.Automation.ControlType.Edit)))
                output($"CONTROL {e.Current.ControlType.ProgrammaticName} {e.Current.Name} visible={!e.Current.IsOffscreen} hwnd={e.Current.NativeWindowHandle} value={e.TryGetCurrentPattern(ValuePattern.Pattern, out _)} toggle={e.TryGetCurrentPattern(TogglePattern.Pattern, out _)} invoke={e.TryGetCurrentPattern(InvokePattern.Pattern, out _)}");
            return;
        }
        output("JOIN_DIALOG_MISSING");
    }
    internal static void TestJoinInput(Action<string> output)
    {
        foreach (nint h in ZoomDialogs().Where(h => Native.Class(h) == "zWaitingMeetingIDWndClass"))
        {
            var root = AutomationElement.FromHandle(h);
            var field = Controls(root, System.Windows.Automation.ControlType.Edit).First(e => MeetingIdName(Name(e)) && e.Current.NativeWindowHandle == 0);
            var value = (ValuePattern)field.GetCurrentPattern(ValuePattern.Pattern);
            string original = Regex.Match(value.Current.Value, @"^\s*([0-9][0-9\s-]*)").Groups[1].Value.Trim();
            bool changed = false;
            try
            {
                output("SET_ID"); SetText(field, "123456789", h); changed = true;
                Thread.Sleep(150);
                foreach (var fresh in Controls(root, System.Windows.Automation.ControlType.Edit).Where(e => MeetingIdName(Name(e))))
                {
                    string read = ((ValuePattern)fresh.GetCurrentPattern(ValuePattern.Pattern)).Current.Value;
                    output($"VALUE_CONFIRMED {MeetingIdValueMatches(read, "123456789")} length={read.Length} hwnd={fresh.Current.NativeWindowHandle}");
                }
            }
            catch { output(Native.FocusDescription(h)); throw; }
            finally { if (changed) SetText(field, original, h); }
            return;
        }
        throw new InvalidOperationException("JOIN_DIALOG_MISSING");
    }
    internal static void TestJoinOptions(Action<string> output)
    {
        foreach (nint h in ZoomDialogs().Where(h => Native.Class(h) == "zWaitingMeetingIDWndClass"))
        {
            var root = AutomationElement.FromHandle(h);
            var checks = Controls(root, System.Windows.Automation.ControlType.CheckBox).Where(e => AudioOffName(Name(e)) || VideoOffName(Name(e))).ToArray();
            var before = checks.Select(e => ((TogglePattern)e.GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState).ToArray();
            try
            {
                foreach (var check in checks) CheckOff(check);
                output("OPTIONS_CONFIRMED " + (checks.Length == 2 && checks.All(e => ((TogglePattern)e.GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState == ToggleState.On)));
            }
            finally
            {
                for (int i = 0; i < checks.Length; i++)
                {
                    var toggle = (TogglePattern)checks[i].GetCurrentPattern(TogglePattern.Pattern);
                    if (toggle.Current.ToggleState != before[i]) toggle.Toggle();
                }
            }
            return;
        }
        throw new InvalidOperationException("JOIN_DIALOG_MISSING");
    }
    static AutomationElement? JoinButton(AutomationElement root)
    {
        var filter = new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Button),
            new PropertyCondition(AutomationElement.IsEnabledProperty, true),
            new PropertyCondition(AutomationElement.IsOffscreenProperty, false),
            new OrCondition(JoinNames.Select(name => (Condition)new PropertyCondition(AutomationElement.NameProperty, name, PropertyConditionFlags.IgnoreCase)).ToArray()));
        return root.FindFirst(TreeScope.Descendants, filter);
    }
    internal static void ProbeHomeLookup(Action<string> output)
    {
        foreach (nint h in ZoomDialogs().Where(h => Native.Title(h) == "Zoom Workplace" && Native.Class(h) != "zWaitingMeetingIDWndClass"))
        {
            output("HOME_CLASS " + Native.Class(h));
            var root = AutomationElement.FromHandle(h);
            var watch = Stopwatch.StartNew();
            _ = Controls(root, System.Windows.Automation.ControlType.Button).FirstOrDefault(e => Available(e) && JoinName(Name(e)));
            output("ALL_BUTTONS_MS " + watch.ElapsedMilliseconds);
            watch.Restart(); _ = JoinButton(root);
            output("TARGET_BUTTON_MS " + watch.ElapsedMilliseconds);
        }
    }
    internal static bool OpenJoinFromHome()
    {
        foreach (nint h in ZoomDialogs().Where(h => Native.Title(h) == "Zoom Workplace" && Native.Class(h) != "zWaitingMeetingIDWndClass"))
        {
            try
            {
                var root = AutomationElement.FromHandle(h);
                var join = JoinButton(root);
                if (join == null)
                {
                    var home = Controls(root, System.Windows.Automation.ControlType.TabItem).FirstOrDefault(e => Available(e) && Regex.IsMatch(Name(e), @"^(Start|Home|Главная|Pradžia)(\s|$)", RegexOptions.IgnoreCase));
                    if (home != null && home.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var selection))
                    { ((SelectionItemPattern)selection).Select(); join = JoinButton(root); }
                }
                if (join == null) continue;
                Native.SetForegroundWindow(h);
                Invoke(join); return true;
            }
            catch (ElementNotAvailableException) { }
            catch (COMException) { }
        }
        return false;
    }
    static void CheckOff(AutomationElement element)
    {
        if (!element.TryGetCurrentPattern(TogglePattern.Pattern, out var pattern)) throw new InvalidOperationException(L.T("Nie można potwierdzić wyłączenia audio i kamery w Zoom."));
        var toggle = (TogglePattern)pattern;
        if (toggle.Current.ToggleState != ToggleState.On) toggle.Toggle();
        if (toggle.Current.ToggleState != ToggleState.On) throw new InvalidOperationException(L.T("Nie można potwierdzić wyłączenia audio i kamery w Zoom."));
    }
    static void SetText(AutomationElement element, string value, nint root = 0)
    {
        // This Zoom field advertises ValuePattern.SetValue but rejects it.
        // Use the verified native editor directly rather than waiting for that failure.
        if (root != 0 && Native.Class(root) == "zWaitingMeetingIDWndClass" && MeetingIdName(Name(element)))
        {
            var bounds = element.Cached.BoundingRectangle;
            if (Native.SetDialogEdit(root, new((int)bounds.X, (int)bounds.Y, (int)bounds.Width, (int)bounds.Height), value)) return;
        }
        if (!element.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern) || ((ValuePattern)pattern).Current.IsReadOnly) throw new InvalidOperationException(L.T("Zoom nie udostępnia pola do wpisania danych spotkania."));
        try { ((ValuePattern)pattern).SetValue(value); }
        catch (Exception e) when (root != 0 && e is InvalidOperationException or COMException)
        {
            var r = element.Current.BoundingRectangle;
            if (!Native.SetDialogEdit(root, new((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height), value)) throw;
        }
    }
    static void Invoke(AutomationElement element) => ((InvokePattern)element.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
    static string ZoomPath()
    {
        var paths = new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Zoom", "bin", "Zoom.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Zoom", "bin", "Zoom.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Zoom", "bin", "Zoom.exe") };
        return paths.FirstOrDefault(File.Exists) ?? throw new InvalidOperationException(L.T("Nie znaleziono zainstalowanej aplikacji Zoom."));
    }

    internal static void Launch(Settings settings, Action<string> progress, CancellationToken token)
    {
        var elapsed = Stopwatch.StartNew();
        void Timing(string phase) { Console.WriteLine($"@timing {elapsed.ElapsedMilliseconds} ms: {phase}"); Console.Out.Flush(); }
        if (!settings.QuickStartEnabled || !ValidId(settings.MeetingId)) throw new InvalidOperationException(L.T("Włącz Szybki start i wpisz poprawne ID spotkania w ustawieniach."));
        string passcode;
        try { passcode = Unprotect(settings.ProtectedMeetingPasscode); }
        catch { throw new InvalidOperationException(L.T("Wpisz ponownie kod dostępu na tym komputerze.")); }
        progress(L.T("Uruchamiam JW Library…"));
        token.ThrowIfCancellationRequested();
        LibraryLauncher.LaunchReady(token);
        progress(L.T("Przygotowuję drugi ekran JW Library…"));
        LibraryPresentation.Prepare(settings, token);
        Timing("JW window ready");
        token.ThrowIfCancellationRequested();
        if (IsMeetingOpen())
        {
            LibraryLauncher.EnsureOpen(token);
            throw new InvalidOperationException(L.T("Zoom jest już w spotkaniu. Nie uruchomiono drugiej konferencji."));
        }
        progress(L.T("Otwieram okno dołączania Zoom…"));
        var zoom = new ProcessStartInfo(ZoomPath()) { UseShellExecute = false, WindowStyle = ProcessWindowStyle.Normal };
        using (Process.Start(zoom)) { }
        StartupWindows.ShowHome();
        Timing("Zoom launch requested");
        var timeout = Stopwatch.StartNew();
        bool submitted = false, passcodeSubmitted = false, joinRequested = false;
        var homeWindows = new HashSet<nint>();
        while (timeout.Elapsed < TimeSpan.FromSeconds(60))
        {
            token.ThrowIfCancellationRequested();
            if (IsMeetingOpen())
            {
                if (!submitted) throw new InvalidOperationException(L.T("Zoom jest już w spotkaniu. Nie uruchomiono drugiej konferencji."));
                Timing("Meeting window detected");
                LibraryLauncher.EnsureOpen(token);
                Timing("JW window verified");
                progress(L.T("Ustawiam okna na monitorach…"));
                StartupWindows.PrepareSecondaryZoom(settings, token);
                StartupWindows.ArrangePrimary(token, progress);
                Timing("Both displays arranged");
                // Joining is independent of the ZEBRANIE host-control sequence.
                // The two per-meeting choices were verified before submission.
                progress(L.T("Spotkanie otwarte. Audio i kamera pozostają wyłączone."));
                return;
            }
            bool joinDialogSeen = false;
            foreach (nint h in ZoomDialogs().Where(h => Native.Title(h).Length > 0 && !homeWindows.Contains(h) && (submitted || Native.Class(h) == "zWaitingMeetingIDWndClass" || Regex.IsMatch(Native.Title(h), @"join|dołącz|конференц|prisijung", RegexOptions.IgnoreCase))))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    var root = AutomationElement.FromHandle(h);
                    if (!submitted)
                    {
                        var checks = Controls(root, System.Windows.Automation.ControlType.CheckBox);
                        var audio = checks.SingleOrDefault(e => Available(e) && AudioOffName(Name(e)));
                        var video = checks.SingleOrDefault(e => Available(e) && VideoOffName(Name(e)));
                        if (audio == null || video == null) continue;
                        joinDialogSeen = true;
                        var edits = Controls(root, System.Windows.Automation.ControlType.Edit).Where(e => Available(e) && !e.Cached.IsPassword).OrderBy(e => e.Cached.BoundingRectangle.Top).ToList();
                        var idFields = edits.Where(e => MeetingIdName(Name(e)) && e.Cached.NativeWindowHandle == 0).ToList();
                        var id = idFields.Count == 1 ? idFields[0] : idFields.Count == 0 && edits.Count is 1 or 2 ? edits[0] : null;
                        if (id == null) throw new InvalidOperationException(L.T("Zoom nie udostępnia pola do wpisania danych spotkania."));
                        progress(L.T("Ustawiam brak audio i wyłączoną kamerę…"));
                        SetText(id, NormalizeId(settings.MeetingId), h);
                        Timing("Meeting ID entered");
                        if (!id.TryGetCurrentPattern(ValuePattern.Pattern, out var value) || !MeetingIdValueMatches(((ValuePattern)value).Current.Value, settings.MeetingId))
                            throw new InvalidOperationException(L.T("Zoom nie udostępnia pola do wpisania danych spotkania."));
                        CheckOff(audio); CheckOff(video);
                        Timing("Audio and video options verified");
                        var join = JoinButton(root);
                        if (join == null) continue;
                        if (IsMeetingOpen()) throw new InvalidOperationException(L.T("Zoom jest już w spotkaniu. Nie uruchomiono drugiej konferencji."));
                        token.ThrowIfCancellationRequested();
                        // Never submit until both per-meeting privacy choices have been verified.
                        CheckOff(audio); CheckOff(video);
                        Invoke(join); submitted = true;
                        Timing("Join submitted");
                        progress(L.T("Otwieram wskazane spotkanie…"));
                    }
                    else
                    {
                        var noVideo = Controls(root, System.Windows.Automation.ControlType.Button).FirstOrDefault(e => new[] { "Join without Video", "Dołącz bez wideo", "Войти без видео", "Подключиться без видео", "Присоединиться без видео", "Prisijungti be vaizdo" }.Contains(e.Current.Name, StringComparer.OrdinalIgnoreCase));
                        if (noVideo != null) { Invoke(noVideo); continue; }
                        if (passcodeSubmitted) continue;
                        string context = root.Current.Name + " " + string.Join(" ", Controls(root, System.Windows.Automation.ControlType.Text).Where(e => !e.Current.IsOffscreen).Select(e => e.Current.Name));
                        if (!PasscodeContext(context)) continue;
                        var secret = Controls(root, System.Windows.Automation.ControlType.Edit).Where(e => e.Current.IsPassword && e.Current.IsEnabled).ToList();
                        if (secret.Count != 1 || !Controls(root, System.Windows.Automation.ControlType.Button).Any(e => JoinName(e.Current.Name))) continue;
                        if (passcode.Length == 0) throw new InvalidOperationException(L.T("Zoom wymaga kodu dostępu. Uzupełnij go w zakładce Start."));
                        SetText(secret[0], passcode, h);
                        var join = JoinButton(root); if (join == null) continue;
                        token.ThrowIfCancellationRequested(); Invoke(join); passcodeSubmitted = true;
                    }
                }
                catch (ElementNotAvailableException) { }
                catch (COMException) { }
            }
            if (!submitted && !joinDialogSeen && !joinRequested)
            {
                foreach (nint h in ZoomDialogs().Where(h => Native.Title(h) == "Zoom Workplace" && Native.Class(h) != "zWaitingMeetingIDWndClass")) homeWindows.Add(h);
                joinRequested = OpenJoinFromHome();
                if (joinRequested) Timing("Join dialog requested");
            }
            token.WaitHandle.WaitOne(100);
        }
        throw new InvalidOperationException(L.T("Zoom nie potwierdził uruchomienia. Sprawdź logowanie gospodarza i ewentualny komunikat Zoom."));
    }
}

internal static class QuickStartShortcut
{
    const string Marker = "ZoomSwitch.QuickStart.v1";
    internal const string IconName = "SzybkiStart.ico";
    internal static string ShortcutPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "MANAGER SPOTKANIA - Szybki start.lnk");
    internal static void MigrateShortcut(dynamic shell, string path)
    {
        if (File.Exists(path)) return;
        foreach (var oldName in new[] { "Przełącznik Zoom - Szybki start.lnk", "Przelacznik Zoom - Szybki start.lnk" })
        {
            string oldPath = Path.Combine(Path.GetDirectoryName(path)!, oldName);
            if (!File.Exists(oldPath)) continue;
            dynamic old = shell.CreateShortcut(oldPath);
            try
            {
                if ((string)old.Description != Marker || (string)old.Arguments != "--quick-start" ||
                    !string.Equals((string)old.TargetPath, Environment.ProcessPath, StringComparison.OrdinalIgnoreCase)) continue;
            }
            finally { Marshal.FinalReleaseComObject(old); }
            File.Move(oldPath, path);
            return;
        }
    }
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
            if (desktop) MigrateShortcut(sh, path);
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
                else await MeetingWorker.Run("quick-start", message => ((IProgress<string>)progress).Report(message), cancellation.Token, TimeSpan.FromSeconds(80), line => timings.Add(line));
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
