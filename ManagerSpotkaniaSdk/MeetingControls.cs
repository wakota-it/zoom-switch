using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows.Automation;

namespace Ekran;

internal sealed partial class MeetingControls
{
    readonly nint main;
    readonly uint pid;
    readonly CancellationToken token;
    // Off in settings, or this Zoom account has no Host tools button: only Participants is kept docked.
    bool hostTools = Settings.Load().HostToolsPanel;
    readonly Dictionary<(nint Root, string Types), List<AutomationElement>> snapshots = new();
    readonly record struct Found(AutomationElement Element, nint Root);
    static readonly string[] Participants = { "Uczestnicy", "Participants", "Участники", "Dalyviai" };
    static readonly string[] CloseParticipants = { "Zamknij Uczestnicy", "Zamknij panel uczestników", "Close Participants", "Close participants panel", "Закрыть Участники", "Закрыть панель участников", "Uždaryti dalyvius" };
    static readonly string[] MoreMeeting = { "Więcej", "Więcej opcji spotkania", "More", "More meeting controls", "Дополнительно", "Дополнительные элементы управления конференциями", "Daugiau" };
    internal static readonly string[] Polls = { "Ankiety/quizy", "Ankiety", "Polls/Quizzes", "Polls", "Опросы/тесты", "Опросы", "Apklausos/viktorinos", "Apklausos" };
    static readonly string[] HostTools = { "Narzędzia prowadzącego", "Host tools", "Инструменты организатора", "Rengėjo įrankiai" };
    static readonly string[] CloseHostTools = { "Zamknij Narzędzia prowadzącego", "Close Host tools", "Close host tools panel", "Закрыть Инструменты организатора", "Закрыть панель инструментов организатора", "Uždaryti rengėjo įrankius" };
    static readonly string[] MuteAll = { "Wycisz wszystkich", "Mute All", "Выключить звук для всех", "Выключить звук у всех", "Выключить звук всем", "Отключить звук у всех", "Отключить звук всем", "Nutildyti visus" };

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
    internal MeetingControls(CancellationToken token)
    {
        this.token = token;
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
    Found? Button(string[] names, bool av = false, bool enabled = true) => Find(e => Visible(e) && (!enabled || Enabled(e)) && CommandName(Name(e), names), av, System.Windows.Automation.ControlType.Button, System.Windows.Automation.ControlType.SplitButton, System.Windows.Automation.ControlType.MenuItem);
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
    Found? Permission() => Find(e => Visible(e) && Enabled(e) && UnmutePermissionName(Name(e)), false, System.Windows.Automation.ControlType.MenuItem, System.Windows.Automation.ControlType.CheckBox);
    // Checklist rows, in the order the SDK bridge reports its steps.
    internal static readonly string[] StartSteps = [
        "Blokada mikrofonów uczestników", "Wyciszenie uczestników", "Odczyt stanu audio i kamery",
        "Połączenie audio komputera", "Włączenie kamery", "Włączenie własnego mikrofonu",
        "Wyróżnienie mojego wideo", "Potwierdzenie blokady mikrofonów uczestników"
    ];
    internal static readonly string[] StopSteps = [
        "Wyłączenie kamery", "Rozłączenie audio komputera", "Zgoda uczestników na włączanie mikrofonów",
        "Zdjęcie wyróżnienia"
    ];
}
