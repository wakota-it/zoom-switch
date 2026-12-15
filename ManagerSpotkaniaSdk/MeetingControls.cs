using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using UiaType = System.Windows.Automation.ControlType;

namespace Ekran;

internal sealed partial class MeetingControls
{
    readonly nint main;
    readonly uint pid;
    readonly CancellationToken token;
    // Off in settings, or this Zoom account has no Host tools button: only Participants is kept docked.
    bool hostTools = Settings.Load().HostToolsPanel;
    string stage = "";
    readonly Action<string>? progress;
    bool diagnostic;
    readonly Dictionary<(nint Root, string Types), List<AutomationElement>> snapshots = new();
    readonly record struct Found(AutomationElement Element, nint Root);
    static readonly string[] Participants = { "Uczestnicy", "Participants", "Участники", "Dalyviai" };
    static readonly string[] ShareScreen = { "Udostępnij", "Udostępnij ekran", "Udostępnianie ekranu", "Share", "Share Screen", "Поделиться", "Демонстрация экрана", "Поделиться экраном", "Bendrinti", "Bendrinti ekraną" };
    static readonly string[] CloseParticipants = { "Zamknij Uczestnicy", "Zamknij panel uczestników", "Close Participants", "Close participants panel", "Закрыть Участники", "Закрыть панель участников", "Uždaryti dalyvius" };
    static readonly string[] MoreParticipants = { "Więcej opcji dla uczestników", "Więcej opcji do zarządzania wszystkimi uczestnikami", "More options for managing all participants", "More options for all participants", "Дополнительные параметры управления всеми участниками", "Дополнительные параметры для управления всеми участниками", "Daugiau dalyvių parinkčių" };
    static readonly string[] ParticipantTools = { "Narzędzia prowadzącego dla uczestników", "Host tools for participants", "Participant host tools", "Инструменты организатора для участников" };
    static readonly string[] MoreMeeting = { "Więcej", "Więcej opcji spotkania", "More", "More meeting controls", "Дополнительно", "Дополнительные элементы управления конференциями", "Daugiau" };
    internal static readonly string[] Polls = { "Ankiety/quizy", "Ankiety", "Polls/Quizzes", "Polls", "Опросы/тесты", "Опросы", "Apklausos/viktorinos", "Apklausos" };
    static readonly string[] HostTools = { "Narzędzia prowadzącego", "Host tools", "Инструменты организатора", "Rengėjo įrankiai" };
    static readonly string[] CloseHostTools = { "Zamknij Narzędzia prowadzącego", "Close Host tools", "Close host tools panel", "Закрыть Инструменты организатора", "Закрыть панель инструментов организатора", "Uždaryti rengėjo įrankius" };
    static readonly string[] MuteAll = { "Wycisz wszystkich", "Mute All", "Выключить звук для всех", "Выключить звук у всех", "Выключить звук всем", "Отключить звук у всех", "Отключить звук всем", "Nutildyti visus" };
    static readonly string[] VideoOn = { "Rozpocznij moje wideo", "Uruchom wideo", "Rozpocznij wideo", "Start Video", "Start My Video", "Включить видео", "Включить мое видео", "Включить моё видео", "Начать видео", "Pradėti vaizdą", "Įjungti vaizdą" };
    static readonly string[] VideoOff = { "Zatrzymaj moje wideo", "Zatrzymaj wideo", "Stop Video", "Stop My Video", "Остановить видео", "Выключить видео", "Остановить мое видео", "Остановить моё видео", "Выключить мое видео", "Выключить моё видео", "Stabdyti vaizdą", "Išjungti vaizdą" };
    static readonly string[] Mute = { "Wycisz", "Mute", "Mute My Audio", "Выключить звук", "Отключить звук", "Выключить мой звук", "Выключить свой звук", "Nutildyti" };
    static readonly string[] Unmute = { "Wyłącz wyciszenie", "Włącz dźwięk", "Unmute", "Unmute My Audio", "Включить звук", "Включить мой звук", "Включить свой звук", "Įjungti garsą", "Atšaukti nutildymą" };
    static readonly string[] JoinAudio = { "Dołącz do poł. głos.", "Dołącz do audio", "Dołącz do dźwięku", "Dołącz do systemu audio", "Join Audio", "Подключить звук", "Войти в аудиоконференцию", "Присоединиться по аудио", "Подключиться по аудио", "Подключиться к аудиоконференции", "Prisijungti prie garso" };
    static readonly string[] ComputerAudio = { "Dołącz z dźwiękiem z komputera", "Dołącz za pomocą audio z komputera", "Dołącz za pomocą dźwięku komputera", "Dołącz do dźwięku z komputera", "Join with Computer Audio", "Join Audio by Computer", "Войти с использованием звука компьютера", "Присоединиться с использованием звука компьютера", "Присоединиться с помощью звука компьютера", "Подключить звук компьютера", "Подключиться с использованием звука компьютера", "Подключиться с помощью звука компьютера", "Prisijungti naudojant kompiuterio garsą", "Prisijungti su kompiuterio garsu" };
    static readonly string[] AudioMenu = { "Ustawienia dźwięku", "Audio Settings", "Audio Options", "Настройки звука", "Параметры звука", "Настройки аудио", "Параметры аудио", "Garso nustatymai" };
    static readonly string[] LeaveAudio = { "Rozłącz dźwięk z komputera", "Odłącz dźwięk komputera", "Opuść audio komputera", "Leave Computer Audio", "Disconnect Computer Audio", "Выключить звук компьютера", "Отключить звук компьютера", "Отключиться от звука компьютера", "Отключиться от аудиоконференции", "Выйти из аудиоконференции", "Atjungti kompiuterio garsą", "Atsijungti nuo kompiuterio garso" };
    internal static bool ComputerAudioCommand(string name) => CommandName(name, ComputerAudio);
    internal static bool JoinAudioCommand(string name) => CommandName(name, JoinAudio);
    internal static bool CameraCommand(string name, bool on) => CommandName(name, on ? VideoOn : VideoOff);
    internal static bool LeaveAudioCommand(string name) => CommandName(name, LeaveAudio);

    internal static bool CommandName(string actual, params string[] expected)
    {
        string value = actual.Split(',')[0].Replace('\u00a0', ' ').Replace('\u202f', ' ').Trim().TrimEnd('…');
        if (value.EndsWith("...", StringComparison.Ordinal)) value = value[..^3].TrimEnd();
        return expected.Any(x => value.Equals(x, StringComparison.OrdinalIgnoreCase) || value.StartsWith(x + " (", StringComparison.OrdinalIgnoreCase) || value.Equals(x + "…", StringComparison.OrdinalIgnoreCase));
    }
    // Tiles in the toolbar's More grid read "<command> row 2, column 1 4 of 9 not pinned".
    internal static bool GridName(string actual, params string[] expected) =>
        expected.Any(x => actual.StartsWith(x + " ", StringComparison.OrdinalIgnoreCase));
    Found? GridItem(string[] names) => Find(e => Visible(e) && GridName(Name(e), names), false, System.Windows.Automation.ControlType.TabItem);
    internal static bool UnmutePermissionName(string name)
    {
        string n = name.Split(',')[0].Trim().ToLowerInvariant();
        if (n.StartsWith("ask") || n.StartsWith("poproś") || n.StartsWith("попрос") || n.StartsWith("prašyti")) return false;
        return n is "unmute themselves" or "wyłącz własne wyciszenie" or "wyłączanie wyciszenia" or "wyłączenie wyciszenia" or "включать свой звук" or "включить свой звук" ||
            ((n.Contains("allow") || n.Contains("pozwól") || n.Contains("zezwól") || n.Contains("zezwalaj") || n.Contains("разреш")) &&
             (n.Contains("unmute") || n.Contains("wycisze") || n.Contains("mikrofon") || (n.Contains("включ") && n.Contains("звук")))) ||
            ((n.Contains("leisti") || n.Contains("leiskite")) && (n.Contains("įjungti") || n.Contains("įsijungti")) && (n.Contains("gars") || n.Contains("mikrofon")));
    }
    internal static bool MeetingOpen() => Native.Windows().Any(h => Native.IsWindowVisible(h) && Native.Class(h) == "ConfMultiTabContentWndClass" && Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase));
    internal MeetingControls(CancellationToken token, Action<string>? progress = null)
    {
        this.token = token;
        this.progress = progress;
        List<nint> candidates = new();
        for (int i = 0; i < 12; i++)
        {
            token.ThrowIfCancellationRequested();
            candidates = Native.Windows().Where(h => Native.Class(h) == "ConfMultiTabContentWndClass" && Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase) && Native.HasChild(h, "ZPControlPanelClass")).ToList();
            if (candidates.Count != 0) break;
            token.WaitHandle.WaitOne(150);
        }
        if (candidates.Count != 1 || !MeetingOpen()) throw new InvalidOperationException(L.T("Otwórz jedno spotkanie Zoom jako gospodarz."));
        main = candidates[0]; Native.GetWindowThreadProcessId(main, out pid);
    }
    void CheckSession()
    {
        token.ThrowIfCancellationRequested();
        Native.GetWindowThreadProcessId(main, out uint current);
        if (!Native.IsWindow(main) || current != pid || !MeetingOpen()) throw new InvalidOperationException(L.T("Spotkanie Zoom zostało zamknięte lub zmienione."));
    }
    void EnsureMainVisible()
    {
        CheckSession();
        if (Native.IsIconic(main) || !Native.IsWindowVisible(main))
        {
            Native.ShowWindowAsync(main, Native.IsIconic(main) ? 9 : 5);
            for (int i = 0; i < 10 && (Native.IsIconic(main) || !Native.IsWindowVisible(main)); i++)
            { CheckSession(); token.WaitHandle.WaitOne(100); }
        }
        Native.SetForegroundWindow(main);
    }
    IEnumerable<nint> Roots(bool audioVideo = false)
    {
        CheckSession();
        if (audioVideo)
        {
            nint panel = Native.FindChild(main, "ZPControlPanelClass");
            if (panel != 0) yield return panel;
        }
        foreach (nint h in Native.Windows())
        {
            Native.GetWindowThreadProcessId(h, out uint process);
            if (process != pid || !Native.IsWindowVisible(h)) continue;
            string cls = Native.Class(h);
            if (audioVideo && cls != "ZPFloatToolbarClass") continue;
            if (!audioVideo && h != main && cls != "ZPFloatToolbarClass" && cls != "ZPMenuClass" && !Native.OwnedBy(h, main)) continue;
            if (cls == "tooltips_class32" || Native.Bounds(h).Width < 30 || Native.Bounds(h).Height < 20) continue;
            yield return h;
        }
    }
    static List<AutomationElement> Items(AutomationElement root, params System.Windows.Automation.ControlType[] types)
    {
        var conditions = types.Select(t => (Condition)new PropertyCondition(AutomationElement.ControlTypeProperty, t)).ToArray();
        Condition filter = conditions.Length == 0 ? Condition.TrueCondition : conditions.Length == 1 ? conditions[0] : new OrCondition(conditions);
        var cache = new CacheRequest { TreeScope = TreeScope.Element, AutomationElementMode = AutomationElementMode.Full };
        cache.Add(AutomationElement.NameProperty); cache.Add(AutomationElement.IsEnabledProperty);
        cache.Add(AutomationElement.ControlTypeProperty);
        cache.Add(AutomationElement.BoundingRectangleProperty);
        cache.Add(AutomationElement.IsOffscreenProperty);
        using var scope = cache.Activate();
        return root.FindAll(TreeScope.Descendants, filter).Cast<AutomationElement>().ToList();
    }
    static string Name(AutomationElement e) { try { return e.Cached.Name; } catch (InvalidOperationException) { return e.Current.Name; } }
    static bool Enabled(AutomationElement e) { try { return e.Cached.IsEnabled; } catch (InvalidOperationException) { return e.Current.IsEnabled; } }
    static bool Visible(AutomationElement e) { try { return !e.Cached.IsOffscreen; } catch (InvalidOperationException) { return !e.Current.IsOffscreen; } }
    Found? Find(Func<AutomationElement, bool> predicate, bool av = false, params System.Windows.Automation.ControlType[] types)
    {
        foreach (nint h in Roots(av).Distinct())
        {
            try
            {
                if (diagnostic) progress?.Invoke("ROOT " + Native.Class(h));
                var key = (h, string.Join(",", types.Select(t => t.Id)));
                if (!snapshots.TryGetValue(key, out var elements))
                    snapshots[key] = elements = Items(AutomationElement.FromHandle(h), types);
                var match = elements.FirstOrDefault(predicate);
                if (match != null) return new(match, h);
            }
            catch (ElementNotAvailableException) { }
            catch (COMException) { }
        }
        return null;
    }
    void Stage(string text) { snapshots.Clear(); stage = L.T(text); progress?.Invoke(stage); }
    static LegacyAccessibility.Item? Accessible(Found item)
    {
        try
        {
            var r = item.Element.Cached.BoundingRectangle;
            return LegacyAccessibility.At(item.Root, Name(item.Element), new Rectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height));
        }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
        catch (COMException) { return null; }
    }
    internal void Probe()
    {
        diagnostic = true;
        Stage("Blokada mikrofonów uczestników");
        var permission = Permission();
        progress?.Invoke("PERMISSION " + (permission != null));
        if (permission is Found p)
        {
            progress?.Invoke("PERMISSION_DIRECT_ACCESSIBLE " + (Accessible(p) != null));
            try { progress?.Invoke("PERMISSION_PATTERNS " + string.Join(",", p.Element.GetSupportedPatterns().Select(pattern => pattern.ProgrammaticName))); }
            catch (Exception e) { progress?.Invoke("PERMISSION_PATTERN_ERROR " + e.GetType().Name); }
            try { progress?.Invoke("PERMISSION_ALLOWED " + Checked(p)); }
            catch (Exception e) { progress?.Invoke("PERMISSION_READ_ERROR " + e.GetType().Name); }
        }
        progress?.Invoke("MORE " + (Button(MoreParticipants) != null));
        Stage("Odczyt stanu audio i kamery");
        foreach (nint h in Roots(true))
            foreach (var e in Items(AutomationElement.FromHandle(h), System.Windows.Automation.ControlType.Button, System.Windows.Automation.ControlType.MenuItem, System.Windows.Automation.ControlType.SplitButton))
                progress?.Invoke("AV_COMMAND " + Name(e));
        progress?.Invoke("CAMERA_ON " + (Button(VideoOff, true) != null));
        progress?.Invoke("CAMERA_OFF " + (Button(VideoOn, true) != null));
        progress?.Invoke("AUDIO_CONNECTED " + (Button(Mute, true) != null || Button(Unmute, true) != null));
        progress?.Invoke("AUDIO_DISCONNECTED " + (Button(JoinAudio, true) != null));
        var participants = Button(Participants, true, enabled: false) ?? Button(Participants, enabled: false);
        progress?.Invoke("PARTICIPANT_COUNT " + (participants is Found found ? ParticipantCount(Name(found.Element))?.ToString() ?? "unknown" : "missing"));
    }
    Found? Button(string[] names, bool av = false, bool enabled = true) => Find(e => Visible(e) && (!enabled || Enabled(e)) && CommandName(Name(e), names), av, System.Windows.Automation.ControlType.Button, System.Windows.Automation.ControlType.SplitButton, System.Windows.Automation.ControlType.MenuItem);
    internal void OpenSharePicker()
    {
        bool PickerOpen() => Native.Windows().Any(h => Native.IsWindowVisible(h) &&
            Native.Class(h) == "ZPShareEntranceClass" && Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase));
        if (PickerOpen()) return;
        if (Native.Windows().Any(h => Native.IsWindowVisible(h) && SharingGuard.IsToolbar(Native.ProcessName(h), Native.Class(h))))
            throw new InvalidOperationException(L.T("Zoom już udostępnia ekran lub otworzył okno wyboru."));
        EnsureMainVisible();
        if (!PickerOpen()) Invoke(Wait(() => Button(ShareScreen, true)));
        for (int i = 0; i < 30; i++)
        {
            CheckSession();
            if (PickerOpen()) return;
            token.WaitHandle.WaitOne(100);
        }
        throw new InvalidOperationException(L.T("Zoom nie otworzył okna wyboru ekranu."));
    }
    Found? ParticipantsPanelMarker() => Button(MuteAll, enabled: false) ?? Button(CloseParticipants, enabled: false);
    // Zoom has no poll command in the SDK or REST API, and its Polls window is a web view that
    // exposes nothing to UI Automation: only the window is opened; the host launches the poll.
    internal void OpenPolls()
    {
        static bool Open() => Native.Windows().Any(h => Native.IsWindowVisible(h) && Native.Class(h) == "PollWndClass" && Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase));
        if (Open()) return;
        EnsureMainVisible();
        // A narrow meeting window moves Polls from the toolbar into its More menu.
        if (Button(Polls, true) is Found direct) Invoke(direct);
        else { Invoke(Wait(() => Button(MoreMeeting, true))); Invoke(Wait(() => GridItem(Polls) ?? Button(Polls))); }
        for (int i = 0; i < 50 && !Open(); i++) token.WaitHandle.WaitOne(100);
        if (!Open()) throw new InvalidOperationException(L.T("Zoom nie otworzył ankiet."));
    }
    internal void EnsureParticipantsOpen()
    {
        EnsureMainVisible();
        if (ParticipantsPanelMarker() != null) return;
        Invoke(Wait(() => Button(Participants, true)));
        Wait(ParticipantsPanelMarker);
    }
    Found? HostToolsPanelMarker() => Button(CloseHostTools, enabled: false) ?? Permission();
    internal static bool ToolbarOffersToOpenPanel(string label) =>
        new[] { "otwórz panel", "open panel", "открыть панель", "открой панель", "atidaryti skydelį" }
            .Any(phrase => label.Split(',').Skip(1).Any(part =>
                part.Trim().Equals(phrase, StringComparison.OrdinalIgnoreCase)));

    // Returns false when Host tools is neither on the toolbar nor in its More grid.
    internal bool EnsureHostToolsOpen()
    {
        if (!hostTools) return false;
        EnsureMainVisible();
        var toolbar = Button(HostTools, true);
        if (toolbar is not Found item || !ToolbarOffersToOpenPanel(Name(item.Element)))
        {
            if (HostToolsPanelMarker() != null) return true;
        }
        try
        {
            // Unpinned from the toolbar, Host tools is a tile in the toolbar's More grid.
            if (toolbar is Found button) Invoke(button);
            else { Invoke(Wait(() => Button(MoreMeeting, true))); Invoke(Wait(() => GridItem(HostTools))); }
            Wait(HostToolsPanelMarker);
        }
        catch (InvalidOperationException) { return hostTools = false; }
        return true;
    }
    internal void PrepareStartupPanels()
    {
        EnsureParticipantsOpen(); EnsureHostToolsOpen();
    }

    internal static bool ReopenHost(double? participantsTop, double? hostTop)
        => hostTop.HasValue && (!participantsTop.HasValue || hostTop.Value < participantsTop.Value);

    internal void VerifyDockedPanels(bool reuseSnapshot = false)
    {
        // Zoom can discard the upper pane while resizing, even though its toolbar
        // still announces "Участники, закрыть панель". Inspect the live content.
        for (int attempt = 0; attempt < 2; attempt++)
        {
            if (!reuseSnapshot || attempt != 0) snapshots.Clear();
            var participants = ParticipantsPanelMarker();
            var host = Button(CloseHostTools);
            bool reorder = ReopenHost(participants?.Element.Cached.BoundingRectangle.Top,
                host?.Element.Cached.BoundingRectangle.Top);
            if (!reorder && participants != null && (!hostTools || host != null || Permission() != null)) return;
            if (attempt != 0) break;
            if (reorder && host is Found close)
            {
                Invoke(close);
                token.WaitHandle.WaitOne(350);
                snapshots.Clear();
            }
            EnsureParticipantsOpen();
            EnsureHostToolsOpen();
            token.WaitHandle.WaitOne(350);
        }
        throw new InvalidOperationException(L.T("Zoom nie wyświetlił jednocześnie obu paneli. Otwórz Uczestników i Narzędzia prowadzącego."));
    }
    // Both panels are virtual controls. Locate the gap between their outer
    // bounds after the main window has reached its final size.
    internal bool FitHostTools()
    {
        CheckSession();
        var area = Native.VisibleBounds(main);
        var panes = new HashSet<Rectangle>();
        Rectangle host = default, mute = default, ai = default;
        var named = new List<Rectangle>();
        try
        {
            foreach (var e in Items(AutomationElement.FromHandle(main)))
            {
                var r = e.Cached.BoundingRectangle;
                if (r.IsEmpty || r.Left <= area.Left + area.Width / 2 || r.Right > area.Right + 5 || r.Height <= 0) continue;
                var box = new Rectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);
                if (box.Width > 150 && box.Height > 100) panes.Add(box);
                string name = Name(e).Trim();
                // Rows only: the named scroll pane always reaches the bottom of the host pane.
                if (name.Length > 0 && e.Cached.ControlType is var t && (t == System.Windows.Automation.ControlType.Text || t == System.Windows.Automation.ControlType.Button || t == System.Windows.Automation.ControlType.CheckBox)) named.Add(box);
                if (CommandName(name, CloseHostTools)) host = box;
                else if (CommandName(name, MuteAll)) mute = box;
                else if (name.Equals("Zoom AI", StringComparison.OrdinalIgnoreCase)) ai = box;
            }
        }
        catch (ElementNotAvailableException) { return false; }
        catch (COMException) { return false; }
        if (PanelDivider(panes, mute, host, ai, named) is not { } drag) return false;
        CheckSession();
        bool moved = area == Native.VisibleBounds(main) && Native.DragPanelDivider(main, drag.From, drag.To);
        if (moved)
        {
            token.WaitHandle.WaitOne(400);
            VerifyDockedPanels();
        }
        return moved;
    }

    // named: bounds of named rows (text, buttons, switches); used when there is no Zoom AI row to cut at.
    internal static (Point From, Point To)? PanelDivider(HashSet<Rectangle> panes, Rectangle mute, Rectangle host, Rectangle ai, IReadOnlyList<Rectangle>? named = null)
    {
        if (host.IsEmpty || mute.IsEmpty || host.Top <= mute.Bottom) return null;
        if (ai.IsEmpty ? named is null : ai.Top - host.Bottom < 4 * host.Height) return null;
        var pair = (from upper in panes where upper.Contains(mute)
                    from lower in panes where lower.Contains(host) && Math.Abs(lower.Left - upper.Left) < 5
                    let gap = lower.Top - upper.Bottom
                    where gap > 0 && gap <= 16
                    orderby gap
                    select (upper, lower)).FirstOrDefault();
        if (pair.lower.IsEmpty) return null;
        var from = new Point(pair.lower.Left + pair.lower.Width / 2, (pair.upper.Bottom + pair.lower.Top) / 2);
        if (ai.IsEmpty)
        {
            var lower = pair.lower;
            var rows = named!.Where(r => r.Top > host.Bottom && r.Left >= lower.Left && r.Right <= lower.Right + 5).ToList();
            int shrink = rows.Count == 0 ? 0 : lower.Bottom - rows.Max(r => r.Bottom) - 12;
            return shrink > 8 ? (from, new Point(from.X, from.Y + shrink)) : null;
        }
        if (!pair.lower.Contains(ai)) return null;
        // Aim just above the first extra row. Zoom clamps this to its own
        // minimum height. Never enlarge an already compact host panel.
        int delta = pair.lower.Bottom - ai.Top + ai.Height / 3;
        return (from, new Point(from.X, from.Y + delta));
    }
    IEnumerable<nint> AuxiliaryRoots()
    {
        CheckSession();
        foreach (nint h in Native.Windows())
        {
            Native.GetWindowThreadProcessId(h, out uint process);
            var bounds = Native.Bounds(h);
            if (process == pid && Native.IsWindowVisible(h) && bounds.Width >= 100 && bounds.Height >= 40 && Native.Class(h) is not ("ConfMultiTabContentWndClass" or "ZPPTMainFrmWndClassEx" or "tooltips_class32")) yield return h;
        }
    }
    Found? DisconnectAudioCommand()
    {
        foreach (nint h in AuxiliaryRoots().OrderByDescending(h => Native.Class(h).Contains("Menu", StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                var match = Items(AutomationElement.FromHandle(h))
                    .FirstOrDefault(e => Visible(e) && Enabled(e) && LeaveAudioCommand(Name(e)));
                if (match != null) return new(match, h);
            }
            catch (ElementNotAvailableException) { }
            catch (COMException) { }
        }
        // Recent Zoom versions also render this menu inside the meeting's
        // own accessibility tree, with no separate popup HWND.
        return Find(e => Visible(e) && Enabled(e) && LeaveAudioCommand(Name(e)));
    }
    Task? audioMenuOpening;
    bool InvokeAudioDisconnect(Found command)
    {
        CheckSession();
        var r = command.Element.Current.BoundingRectangle;
        var rectangle = new Rectangle((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);
        var center = new Point(rectangle.Left + rectangle.Width / 2, rectangle.Top + rectangle.Height / 2);
        nint popup = Native.GetAncestor(Native.WindowFromPoint(center), 2);
        Native.GetWindowThreadProcessId(popup, out uint process);
        if (process != pid || !Native.IsWindowVisible(popup) || !Native.Bounds(popup).Contains(center)) return false;
        // The menu can initially appear under the meeting's UIA tree before
        // its native popup is ready. Resolve MSAA against the actual popup,
        // rather than the meeting root which does not own this menu item.
        if (LegacyAccessibility.Find(popup, Name(command.Element)) is not { } item) return false;
        item.Invoke();
        snapshots.Clear();
        return true;
    }
    void OpenAudioMenu()
    {
        // Zoom nests the arrow below the audio button. A type-filtered UIA
        // query can omit it, so locate it in the complete toolbar subtree.
        var arrow = Wait(() => Find(e => Visible(e) && Enabled(e) && CommandName(Name(e), AudioMenu), true));
        snapshots.Clear();
        // Some providers keep Invoke pending until their popup closes. Let
        // command discovery continue while that call is pending.
        audioMenuOpening = Task.Run(() => InvokeAction(arrow));
        if (audioMenuOpening.Wait(200)) audioMenuOpening.GetAwaiter().GetResult();
    }
    internal void ProbePanes()
    {
        var area = Native.VisibleBounds(main);
        progress?.Invoke("MAIN " + area);
        foreach (var e in Items(AutomationElement.FromHandle(main)))
        {
            var r = e.Cached.BoundingRectangle;
            if (r.IsEmpty || r.Left <= area.Left + area.Width / 2) continue;
            progress?.Invoke("PANE [" + e.Cached.ControlType.ProgrammaticName.Replace("ControlType.", "") + "] '" + Name(e) + "' " + (int)r.X + "," + (int)r.Y + " " + (int)r.Width + "x" + (int)r.Height);
        }
    }
    internal void ProbeMoreMenu()
    {
        EnsureMainVisible();
        var more = Wait(() => Button(MoreMeeting, true));
        progress?.Invoke("MORE_BUTTON " + Name(more.Element));
        Invoke(more);
        token.WaitHandle.WaitOne(900); snapshots.Clear();
        foreach (nint h in Roots())
            foreach (var e in Items(AutomationElement.FromHandle(h)))
                if (Name(e).Length > 0) progress?.Invoke("MENU " + Native.Class(h) + " [" + e.Cached.ControlType.ProgrammaticName + "] " + Name(e) + " {" + string.Join(",", e.GetSupportedPatterns().Select(p => p.ProgrammaticName.Replace("PatternIdentifiers.Pattern", ""))) + "} " + e.Current.BoundingRectangle);
    }
    internal void ProbeAudioMenu()
    {
        progress?.Invoke("AUDIO_PROBE_START");
        EnsureMainVisible();
        progress?.Invoke("AUDIO_MAIN_READY");
        var command = DisconnectAudioCommand();
        progress?.Invoke("AUDIO_EXISTING_MENU " + (command != null));
        if (command == null) OpenAudioMenu();
        progress?.Invoke("AUDIO_MENU_REQUESTED");
        var found = command ?? Wait(DisconnectAudioCommand);
        progress?.Invoke("DISCONNECT_MENU_COMMAND_FOUND " + Native.Class(found.Root));
        progress?.Invoke("DISCONNECT_PATTERNS " + string.Join(",", found.Element.GetSupportedPatterns().Select(p => p.ProgrammaticName)));
        progress?.Invoke("DISCONNECT_BOUNDS " + found.Element.Current.BoundingRectangle);
        progress?.Invoke("DISCONNECT_NATIVE " + found.Element.Current.NativeWindowHandle);
        progress?.Invoke("DISCONNECT_MSAA_DIRECT " + (Accessible(found) != null));
        progress?.Invoke("DISCONNECT_MSAA_TREE " + (LegacyAccessibility.Find(found.Root, Name(found.Element)) != null));
        CloseAudioMenu();
    }
    void CloseAudioMenu()
    {
        // Dismiss only an observed audio popup, never another window.
        if (DisconnectAudioCommand() is Found command)
        {
            Native.PostMessage(command.Root, 0x0100, 27, 0);
            Native.PostMessage(command.Root, 0x0101, 27, 0);
        }
        snapshots.Clear();
    }
    Found? ComputerAudioButton()
    {
        CheckSession();
        var candidates = Native.Windows().Where(h =>
        {
            Native.GetWindowThreadProcessId(h, out uint process);
            var bounds = Native.Bounds(h);
            return process == pid && Native.IsWindowVisible(h) && bounds.Width >= 200 && bounds.Height >= 150 && Native.Class(h) is not ("ConfMultiTabContentWndClass" or "ZPPTMainFrmWndClassEx" or "tooltips_class32");
        }).OrderByDescending(h => Regex.IsMatch(Native.Title(h), @"audio|dźwię|głos|звук|аудио|gars", RegexOptions.IgnoreCase));
        foreach (nint h in candidates)
        {
            try
            {
                var button = Items(AutomationElement.FromHandle(h), System.Windows.Automation.ControlType.Button)
                    .FirstOrDefault(e => Visible(e) && Enabled(e) && ComputerAudioCommand(Name(e)));
                if (button != null) return new(button, h);
            }
            catch (ElementNotAvailableException) { }
            catch (COMException) { }
        }
        return null;
    }
    Found Wait(Func<Found?> probe)
    {
        var elapsed = Stopwatch.StartNew(); bool activated = false;
        for (int i = 0; i < 16 && elapsed.Elapsed < TimeSpan.FromSeconds(4); i++)
        {
            CheckSession();
            if (i > 0) snapshots.Clear();
            if (probe() is Found found) return found;
            if (!activated && elapsed.ElapsedMilliseconds >= 600 && Native.IsWindowVisible(main)) { Native.SetForegroundWindow(main); activated = true; }
            token.WaitHandle.WaitOne(100);
        }
        throw new InvalidOperationException(L.T("Nie znaleziono wymaganego polecenia Zoom. Sprawdź uprawnienia gospodarza."));
    }
    void Invoke(Found item)
    {
        CheckSession();
        snapshots.Clear();
        InvokeAction(item);
    }
    void InvokeAction(Found item)
    {
        CheckSession();
        try
        {
            if (item.Element.TryGetCurrentPattern(InvokePattern.Pattern, out var invoke)) { ((InvokePattern)invoke).Invoke(); return; }
            if (item.Element.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out var expand)) { ((ExpandCollapsePattern)expand).Expand(); return; }
            if (item.Element.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var select)) { ((SelectionItemPattern)select).Select(); return; }
        }
        catch (InvalidOperationException) { }
        catch (COMException) { }
        if ((Accessible(item) ?? LegacyAccessibility.Find(item.Root, item.Element.Current.Name)) is { } legacy) { legacy.Invoke(); return; }
        throw new InvalidOperationException(L.T("Zoom nie pozwolił wykonać wybranego polecenia."));
    }
    static bool Checked(Found item)
    {
        if (Accessible(item) is { } direct) return direct.Checked;
        try
        {
            if (item.Element.TryGetCurrentPattern(TogglePattern.Pattern, out var toggle))
            {
                var state = ((TogglePattern)toggle).Current.ToggleState;
                if (state == ToggleState.Indeterminate) throw new NotSupportedException(L.T("Nie można potwierdzić ustawienia mikrofonów uczestników."));
                return state == ToggleState.On;
            }
        }
        catch (InvalidOperationException) { }
        catch (COMException) { }
        if (LegacyAccessibility.Find(item.Root, item.Element.Current.Name) is { } legacy) return legacy.Checked;
        throw new InvalidOperationException(L.T("Nie można potwierdzić ustawienia mikrofonów uczestników."));
    }
    void SetCheck(Found item, bool value)
    {
        if (Checked(item) == value) return;
        if (Accessible(item) is { } direct) direct.Invoke();
        else if (item.Element.TryGetCurrentPattern(TogglePattern.Pattern, out var toggle)) ((TogglePattern)toggle).Toggle();
        else Invoke(item);
        snapshots.Clear();
        token.WaitHandle.WaitOne(150);
    }
    void CloseMenus()
    {
        snapshots.Clear();
        foreach (nint h in Roots().Where(h => Native.Class(h) == "ZPMenuClass"))
        { Native.PostMessage(h, 0x0100, 27, 0); Native.PostMessage(h, 0x0101, 27, 0); }
        token.WaitHandle.WaitOne(150);
    }
    Found? Permission() => Find(e => Visible(e) && Enabled(e) && UnmutePermissionName(Name(e)), false, System.Windows.Automation.ControlType.MenuItem, System.Windows.Automation.ControlType.CheckBox);
    Found OpenPermission()
    {
        if (Permission() is Found existing) return existing;
        // Current Zoom exposes the permissions directly from the meeting toolbar.
        if (Button(HostTools, true) is Found hostTools)
        { Invoke(hostTools); return Wait(Permission); }
        if (Button(MoreParticipants) == null) Invoke(Wait(() => Button(Participants)));
        Invoke(Wait(() => Button(MoreParticipants)));
        // Zoom 7 moves this permission from the menu into a separate host-tools pane.
        var next = Wait(() => Permission() ?? Button(ParticipantTools));
        if (CommandName(next.Element.Current.Name, ParticipantTools)) Invoke(next);
        return Wait(Permission);
    }
    internal void AllowUnmute(bool allow)
    {
        var item = OpenPermission(); SetCheck(item, allow);
        // The docked host tools remain open. Avoid traversing the entire meeting
        // twice when we can verify the same live control directly.
        if (Native.Class(item.Root) != "ZPMenuClass")
        {
            try { if (item.Element.Current.IsEnabled && Checked(item) == allow) return; }
            catch (ElementNotAvailableException) { }
            catch (COMException) { }
        }
        CloseMenus();
        item = OpenPermission();
        bool confirmed = Checked(item) == allow;
        CloseMenus();
        if (!confirmed) throw new InvalidOperationException(L.T("Nie można potwierdzić ustawienia mikrofonów uczestników."));
    }
    internal static int? ParticipantCount(string name)
    {
        var russian = Regex.Match(name, @"(?:^|,)\s*(\d+)\s+участник(?:ов|а)?(?:\s*,|$)", RegexOptions.IgnoreCase);
        if (russian.Success && int.TryParse(russian.Groups[1].Value, out var attendees)) return attendees;
        var match = Regex.Match(name, @"(?:uczestników|uczestnicy|participants|участников|участники|dalyviai|dalyvių(?:\s+skaičius)?)\s*[:(]\s*(\d+)", RegexOptions.IgnoreCase);
        return match.Success && int.TryParse(match.Groups[1].Value, out int count) ? count : null;
    }
    static readonly string[] MuteTitles = [
        "Wycisz wszystkich bieżących i nowych uczestników", "Wycisz wszystkich obecnych i nowych uczestników",
        "Mute all current and new participants", "Mute all current and new attendees",
        "Отключить звук у всех текущих и новых участников", "Выключить звук для всех текущих и новых участников",
        "Выключить звук у всех текущих и новых участников", "Отключить звук для всех текущих и новых участников",
        "Выключить звук всем текущим и новым участникам", "Отключить звук всем текущим и новым участникам",
        "Выключить звук у всех присутствующих и новых участников", "Выключить звук для всех присутствующих и новых участников",
        "Nutildyti visus esamus ir naujus dalyvius", "Nutildyti visus dabartinius ir naujus dalyvius"
    ];
    internal static bool MuteTitle(string title)
    {
        string value = Regex.Replace(title, @"\s+", " ").Trim().TrimEnd('?', '.', '!');
        return MuteTitles.Any(t => value.Equals(t, StringComparison.OrdinalIgnoreCase) ||
            value.EndsWith("," + t, StringComparison.OrdinalIgnoreCase) || value.EndsWith(", " + t, StringComparison.OrdinalIgnoreCase));
    }
    internal static bool MuteAccept(bool titled, string permission, string button)
    {
        // A generic Yes is meaningful only inside this specific confirmation window.
        return UnmutePermissionName(permission) && !CommandName(permission, "Wyłącz własne wyciszenie", "Unmute themselves", "Включать свой звук", "Включить свой звук") &&
            (CommandName(button, MuteAll) ||
            titled && CommandName(button, "Tak", "Yes", "Да", "Taip", "Kontynuuj", "Continue", "Продолжить", "Tęsti"));
    }
    readonly record struct MuteDialog(Found Permission, Found Accept);
    static MuteDialog? ReadDialog(AutomationElement dialog, nint owner)
    {
        var fields = Items(dialog, UiaType.CheckBox, UiaType.Button, UiaType.Text);
        var checks = fields.Where(e => Visible(e) && Enabled(e) && UnmutePermissionName(Name(e)) && e.Current.ControlType == UiaType.CheckBox).ToArray();
        if (checks.Length != 1) return null;
        bool titled = MuteTitle(dialog.Current.Name) || fields.Any(e => Visible(e) && MuteTitle(Name(e)));
        var buttons = fields.Where(e => Visible(e) && Enabled(e) && MuteAccept(titled, Name(checks[0]), Name(e)) && e.Current.ControlType == UiaType.Button).ToArray();
        if (buttons.Length != 1) return null;
        nint handle = dialog.Current.NativeWindowHandle;
        if (handle == 0) handle = owner;
        return new(new(checks[0], handle), new(buttons[0], handle));
    }
    MuteDialog? PendingMute()
    {
        // Zoom 7 embeds the dialog directly under the main meeting in the UIA tree.
        // Older versions expose an owned top-level window instead.
        foreach (var h in Roots().Where(h => h == main || Native.OwnedBy(h, main)))
        {
            try
            {
                var root = AutomationElement.FromHandle(h);
                if (h != main && ReadDialog(root, h) is { } owned) return owned;
                var windows = root.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, UiaType.Window));
                foreach (AutomationElement child in windows)
                    if (child.Current.ProcessId == pid && !child.Current.IsOffscreen && child.Current.Name != "ContentLeftPanel" &&
                        ReadDialog(child, h) is { } nested) return nested;
            }
            catch (ElementNotAvailableException) { }
            catch (COMException) { }
        }
        return null;
    }
    static InvalidOperationException MuteError() => new(L.T("Nie można potwierdzić wyciszenia uczestników."));
    internal static void RequireMuteLock(Func<bool> allowed, Action disable)
    {
        if (allowed()) disable();
        if (allowed()) throw new InvalidOperationException(L.T("Nie można potwierdzić ustawienia mikrofonów uczestników."));
    }
    void ConfirmMute(MuteDialog dialog)
    {
        var current = dialog;
        RequireMuteLock(() => Checked(current.Permission), () =>
        {
            SetCheck(current.Permission, false);
            current = PendingMute() ?? throw MuteError();
        });
        Invoke(current.Accept);
        for (int i = 0; i < 20; i++)
        {
            token.WaitHandle.WaitOne(100);
            if (PendingMute() == null) { AllowUnmute(false); return; }
        }
        throw MuteError();
    }
    void MuteParticipants()
    {
        // Zoom has no mute-all confirmation when the host is the only participant.
        var participants = Button(Participants, true, enabled: false) ?? Button(Participants, enabled: false);
        if (participants is Found found && ParticipantCount(Name(found.Element)) == 1) return;
        if (Button(MuteAll) == null && Button(MuteAll, enabled: false) == null) Invoke(Wait(() => Button(Participants)));
        var mute = Wait(() => Button(MuteAll, enabled: false));
        if (!mute.Element.Current.IsEnabled)
        {
            throw new InvalidOperationException(L.T("Nie można potwierdzić wyciszenia uczestników."));
        }
        // Some MSAA providers do not return from Invoke until the modal closes.
        snapshots.Clear();
        var opened = Task.Run(() => InvokeAction(mute), token);
        var elapsed = Stopwatch.StartNew();
        while (elapsed.Elapsed < TimeSpan.FromSeconds(7))
        {
            if (PendingMute() is { } dialog) { ConfirmMute(dialog); return; }
            if (opened.IsFaulted) opened.GetAwaiter().GetResult();
            token.WaitHandle.WaitOne(120);
        }
        throw MuteError();
    }
    internal void Camera(bool enabled)
    {
        var expected = enabled ? VideoOff : VideoOn;
        if (Button(expected, true) != null) return;
        Invoke(Wait(() => Button(enabled ? VideoOn : VideoOff, true)));
        Wait(() => Button(expected, true));
    }
    internal void Audio(bool connect)
    {
        if (connect)
        {
            if (Button(Mute, true) != null || Button(Unmute, true) != null) return;
            var computer = ComputerAudioButton();
            if (computer == null) Invoke(Wait(() => Button(JoinAudio, true)));
            // Zoom can connect immediately, without showing the computer-audio dialog.
            var next = computer ?? Wait(() => ComputerAudioButton() ?? Button(Mute.Concat(Unmute).ToArray(), true));
            if (CommandName(Name(next.Element), ComputerAudio)) Invoke(next);
            Wait(() => Button(Mute, true) ?? Button(Unmute, true));
        }
        else
        {
            if (Button(JoinAudio, true, enabled: false) != null) return;
            var command = DisconnectAudioCommand();
            if (command == null) OpenAudioMenu();
            try
            {
                bool invoked = false;
                for (int i = 0; i < 12 && !invoked; i++)
                {
                    CheckSession(); snapshots.Clear();
                    if (Button(JoinAudio, true, enabled: false) != null) return;
                    if (DisconnectAudioCommand() is Found ready) invoked = InvokeAudioDisconnect(ready);
                    if (!invoked) token.WaitHandle.WaitOne(150);
                }
                if (!invoked) throw new InvalidOperationException(L.T("Zoom nie pozwolił wykonać wybranego polecenia."));
                Wait(() => Button(JoinAudio, true, enabled: false));
            }
            catch { CloseAudioMenu(); throw; }
        }
    }
    internal void UnmuteSelf()
    {
        if (Button(Mute, true) != null) return;
        Invoke(Wait(() => Button(Unmute, true))); Wait(() => Button(Mute, true));
    }
    bool CameraEnabled() => CommandName(Name(Wait(() => Button(VideoOff.Concat(VideoOn).ToArray(), true)).Element), VideoOff);
    (bool Connected, bool Microphone) AudioState()
    {
        var state = Wait(() => Button(Mute.Concat(Unmute).Concat(JoinAudio).ToArray(), true));
        return CommandName(Name(state.Element), Mute) ? (true, true) : CommandName(Name(state.Element), Unmute) ? (true, false) : (false, false);
    }
    void RestoreMicrophone(bool on)
    {
        if (on) { UnmuteSelf(); return; }
        if (Button(Unmute, true) != null) return;
        Invoke(Wait(() => Button(Mute, true))); Wait(() => Button(Unmute, true));
    }
    // The checklist and the worker share the same ordered steps. The next
    // stage is announced only after the previous action returned successfully.
    internal static readonly string[] StartSteps = [
        "Blokada mikrofonów uczestników", "Wyciszenie uczestników", "Odczyt stanu audio i kamery",
        "Połączenie audio komputera", "Włączenie kamery", "Włączenie własnego mikrofonu",
        "Wyróżnienie mojego wideo", "Potwierdzenie blokady mikrofonów uczestników"
    ];
    internal static readonly string[] StopSteps = [
        "Wyłączenie kamery", "Rozłączenie audio komputera", "Zgoda uczestników na włączanie mikrofonów",
        "Zdjęcie wyróżnienia"
    ];
    internal void SetMode(bool active)
    {
        EnsureMainVisible();
        if (!active)
        {
            try
            {
                Stage(StopSteps[0]); Camera(false);
                Stage(StopSteps[1]); Audio(false);
                Stage(StopSteps[2]); AllowUnmute(true);
            }
            catch (Exception e) { throw new InvalidOperationException(stage + ": " + e.Message, e); }
            return;
        }
        bool avStarted = false, originalCamera = false;
        (bool Connected, bool Microphone) originalAudio = default;
        try
        {
            Stage(StartSteps[0]);
            if (PendingMute() is { } pending)
            {
                // Retry with a modal left open. The underlying toolbar is disabled.
                SetCheck(pending.Permission, false);
                if (Checked(pending.Permission)) throw MuteError();
                Stage(StartSteps[1]); ConfirmMute(pending);
            }
            else
            {
                AllowUnmute(false);
                Stage(StartSteps[1]); MuteParticipants();
            }
            Stage(StartSteps[2]); originalCamera = CameraEnabled(); originalAudio = AudioState();
            avStarted = true;
            Stage(StartSteps[3]); Audio(true);
            Stage(StartSteps[4]); Camera(true);
            Stage(StartSteps[5]); UnmuteSelf();
        }
        catch (Exception e)
        {
            // A lookup failure before AV changes must not turn off existing camera/audio.
            if (avStarted)
            {
                try { Camera(originalCamera); } catch { }
                try { Audio(originalAudio.Connected); if (originalAudio.Connected) RestoreMicrophone(originalAudio.Microphone); } catch { }
            }
            // A failed start must never grant permission to unmute. Only the
            // confirmed stop operation restores that permission.
            throw new InvalidOperationException(stage + ": " + e.Message, e);
        }
    }
}
