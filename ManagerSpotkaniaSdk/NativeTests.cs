namespace Ekran;

internal static class NativeTests
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ShowWindow(nint hwnd, int command);
    sealed class TestWindow : Form
    {
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000; return p; } }
        public TestWindow()
        {
            Text = "MANAGER SPOTKANIA native test";
            ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.FixedToolWindow;
            StartPosition = FormStartPosition.Manual;
            Bounds = new(-30000, -30000, 320, 240);
        }
    }

    internal static int Run()
    {
        int checks = 0;
        void Check(bool success, string name) { if (!success) throw new Exception("FAIL: " + name); checks++; }
        using var target = new TestWindow();
        using var otherApp = new TestWindow();
        try
        {
            // Both fixtures stay off-screen and never activate. No user windows are modified.
            target.Show(); otherApp.Show();
            ShowWindow(target.Handle, 4); ShowWindow(otherApp.Handle, 4);
            Check(Native.IsWindowVisible(target.Handle) && Native.IsWindowVisible(otherApp.Handle), "fixtures have visible native windows without activating");
            using var check = new CheckBox { Text = "Native checked state fixture", AutoSize = true };
            target.Controls.Add(check); check.CreateControl();
            var accessible = LegacyAccessibility.Find(target.Handle, check.Text);
            Check(accessible != null && !accessible.Checked, "read unchecked MSAA state");
            accessible!.Invoke();
            Application.DoEvents();
            Check(accessible.Checked && check.Checked, "invoke MSAA checkbox without screen input");
            accessible.Invoke();
            Application.DoEvents();
            Check(!accessible.Checked && !check.Checked, "restore MSAA checkbox state");
            check.ThreeState = true; check.CheckState = CheckState.Indeterminate;
            bool mixedRejected = false;
            try { _ = accessible.Checked; } catch (NotSupportedException) { mixedRejected = true; }
            Check(mixedRejected, "never treat an indeterminate permission as confirmed disabled");
            check.CheckState = CheckState.Unchecked;
            Control parent = target;
            for (int i = 0; i < 20; i++)
            {
                var pane = new Panel { Size = new Size(200, 150) };
                parent.Controls.Add(pane); pane.CreateControl(); parent = pane;
            }
            var deepCheck = new CheckBox { Text = "Deep host-tools permission fixture", AutoSize = true };
            parent.Controls.Add(deepCheck); deepCheck.CreateControl();
            var deepAccessible = LegacyAccessibility.Find(target.Handle, deepCheck.Text);
            Check(deepAccessible != null && !deepAccessible.Checked, "find host-tools-style checkbox nested beyond fourteen accessibility levels");
            deepAccessible!.Invoke(); Application.DoEvents();
            Check(deepAccessible.Checked && deepCheck.Checked, "operate the deeply nested checkbox without searching another window");
            var display = Native.Bounds(target.Handle);
            List<nint> Order() => Native.Windows().Where(h => h == target.Handle || h == otherApp.Handle).ToList();
            bool Covered() => Rules.IsCovered(target.Handle, display, Native.Layers(Order(), display));
            Check(Native.Raise(target.Handle), "first raise accepted");
            Check(Native.Raise(otherApp.Handle), "foreign topmost fixture raised");
            Check(Covered(), "detect real topmost window covering target");
            Check(Native.Raise(target.Handle), "raise an already-topmost target accepted");
            Check(!Covered() && Order()[0] == target.Handle, "target really above other topmost window after one raise");
            Check(Native.Topmost(otherApp.Handle), "third-party topmost property is preserved");
            Check(Native.Raise(otherApp.Handle) && Covered(), "detect a later occlusion");
            otherApp.Hide();
            Check(!Covered(), "hidden fixture does not cause repeated raising");
            otherApp.Show(); Native.Raise(otherApp.Handle);
            Check(Native.Raise(target.Handle) && !Covered(), "raise again after competing window reappears");
            var targetBounds = Native.Bounds(target.Handle); var otherBounds = Native.Bounds(otherApp.Handle);
            Check(Native.Raise(otherApp.Handle) && Covered(), "simulate a newly opened topmost Zoom join dialog");
            Check(StartupWindows.KeepProgressVisible(target.Handle) && !Covered(), "progress protection raises an already-topmost loader over a competing dialog");
            Check(Native.Bounds(target.Handle) == targetBounds && Native.Bounds(otherApp.Handle) == otherBounds && Native.Topmost(otherApp.Handle), "progress repair preserves both window positions and the other window's topmost flag");
            Check(StartupWindows.KeepProgressVisible(target.Handle) && !Covered(), "stable progress remains above the dialog");
            foreach (var language in new[] { "pl", "en", "ru", "lt" })
            {
                L.Set(language);
                using (var panel = new MainForm(demo: true))
                {
                    var share = panel.Controls.OfType<Button>().Single(button => button.Text == L.T("Udostępnij ekran"));
                    var meeting = panel.Controls.OfType<MeetingButton>().Single(button => button != share);
                    Check(!share.Visible && panel.ClientRectangle.Contains(share.Bounds) && share.Bottom < meeting.Top &&
                        panel.ClientRectangle.Contains(meeting.Bounds),
                        "share action sits above the meeting button inside the panel and is hidden in preview");
                    int content = 20 + 10 + TextRenderer.MeasureText(share.Text, share.Font).Width;
                    Check(meeting.Top - share.Bottom >= 8 && share.Width - content >= 40,
                        "share button keeps a gap above the meeting button and side margins around its label in " + language);
                    var brand = panel.Controls.OfType<Label>().Single(label => label.Text == ZoomSdk.Title);
                    L.Set(language); // the panel reloads the saved language; check the requested one
                    Check(ZoomSdk.Title == language switch { "en" => "MEETING MANAGER SDK", "ru" => "МЕНЕДЖЕР ВСТРЕЧИ SDK", "lt" => "SUSITIKIMO VALDYTOJAS SDK", _ => "MANAGER SPOTKANIA SDK" } &&
                        TextRenderer.MeasureText(ZoomSdk.Title, brand.Font).Width <= brand.Width, "program name is translated and fits the header in " + language);
                    var stop = TextRenderer.MeasureText(L.T("Zatrzymaj udostępnianie"), ((MeetingButton)share).LabelFont(L.T("Zatrzymaj udostępnianie"))); // shown without the share icon, up to two lines
                    Check(share.Width - stop.Width >= 24 && share.Height - stop.Height >= 12 && (language == "pl" || L.T("Zatrzymaj udostępnianie") != "Zatrzymaj udostępnianie") &&
                        (language != "ru" || L.T("Zatrzymaj udostępnianie") == "Остановить совместное\nиспользование"),
                        "stop-sharing label is translated and fits the share button in " + language + $" ({stop} in {share.Size})");
                }
                foreach (string question in new[] { "Zaczynamy spotkanie?", "Czy to koniec spotkania?", "Przerwać odliczanie?", "Ponownie ustawić okna JW Library\noraz Zoom?" })
                    using (var confirm = MainForm.ConfirmDialog("Test", L.T(question), false))
                    {
                        confirm.StartPosition = FormStartPosition.Manual; confirm.Location = Screen.PrimaryScreen!.WorkingArea.Location; confirm.Show(); // real monitor DPI Application.DoEvents();
                        var label = confirm.Controls.OfType<Label>().Single();
                        var yes = confirm.Controls.OfType<Button>().First();
                        int needed = TextRenderer.MeasureText(label.Text, label.Font, new Size(label.Width, int.MaxValue), TextFormatFlags.WordBreak).Height;
                        Check(needed <= label.Height && label.Bottom <= yes.Top, "confirm question fits in " + L.Language + ": " + question + " " + needed + "/" + label.Height);
                    }
                using (var placed = new CountdownBoard("Test", DateTime.Now.AddMinutes(3), new Rectangle(-1360, 0, 1360, 768)))
                    Check(placed.Bounds == new Rectangle(-1320, 24, 1280, 720), "board is centered on the presentation monitor");
                using (var board = new CountdownBoard("Test", DateTime.Now.AddMinutes(3), null))
                {
                    board.Location = new(-30000, -30000); board.Show(); Application.DoEvents();
                    var below = Native.GetWindow(board.Handle, 2); int visibleBelow = 0; // GW_HWNDNEXT
                    for (; below != 0; below = Native.GetWindow(below, 2)) if (Native.IsWindowVisible(below)) visibleBelow++;
                    Check(visibleBelow <= 1, "countdown board goes straight under other windows when shown");
                    Check(Form.ActiveForm != board, "countdown board never takes focus");
                    Native.ShowWindowAsync(board.Handle, 6);
                    var until = DateTime.Now.AddMilliseconds(600);
                    while (DateTime.Now < until) { Application.DoEvents(); Thread.Sleep(20); }
                    Check(!Native.IsIconic(board.Handle), "minimized countdown board restores itself");
                }
                using (var empty = new SettingsForm(new Settings { Language = language }, allowZoomSignIn: true))
                {
                    var page = empty.Controls.OfType<TabControl>().Single().TabPages.Cast<TabPage>().Single(tab => tab.Text == L.T("Start"));
                    Check(page.Controls.OfType<ComboBox>().Single().Items.Count == 0 && !page.Controls.OfType<Button>().Single(b => b.Text == L.T("Połącz z Zoom")).Enabled &&
                        !page.Controls.OfType<Button>().Single(b => b.Text == "✎").Enabled, "a copy without accounts asks to add one before signing in");
                }
                using (var settings = new SettingsForm(new Settings { Language = language, ZoomAccounts = [new("Sala A", "abcDEF123_-xyz"), new("Sala B", "QWErty456_-abc")] }, allowZoomSignIn: true))
                {
                    settings.StartPosition = FormStartPosition.Manual;
                    settings.Location = new(-30000, -30000);
                    var tabs = settings.Controls.OfType<TabControl>().Single();
                    var startup = tabs.TabPages.Cast<TabPage>().Single(tab => tab.Text == L.T("Start"));
                    tabs.SelectedTab = startup;
                    settings.Show();
                    var connection = startup.Controls.OfType<Button>().Single(button => button.Text == L.T("Połącz z Zoom"));
                    Check(connection.Enabled && connection.Bottom < startup.DisplayRectangle.Bottom,
                        "SDK sign-in is available inside the localized Start tab");
                    var accountList = startup.Controls.OfType<ComboBox>().Single();
                    var accountButtons = startup.Controls.OfType<Button>().Where(b => b.Text is "+" or "✎" or "−" or "ⓘ").ToArray();
                    Check(accountList.Items.Count == 2 && accountButtons.Length == 4 && accountButtons.All(b => startup.ClientRectangle.Contains(b.Bounds) && !b.Bounds.IntersectsWith(accountList.Bounds) && !b.Bounds.IntersectsWith(connection.Bounds)),
                        "account list has add, rename, remove and info buttons inside the Start tab");
                    var hostTools = startup.Controls.OfType<CheckBox>().Single(box => box.Text == L.T("Otwieraj panel Narzędzia prowadzącego"));
                    Check(hostTools.Checked && startup.Controls.Cast<Control>().All(c => c == hostTools || !c.Bounds.IntersectsWith(hostTools.Bounds)), "host tools step has its own switch in the Start tab");
                    var poll = startup.Controls.OfType<CheckBox>().Single(box => box.Text == L.T("Ankieta po"));
                    var pollMinutes = startup.Controls.OfType<NumericUpDown>().Single();
                    Check(!poll.Checked && pollMinutes.Value == 5 && new Control[] { poll, pollMinutes }.All(c => startup.DisplayRectangle.Contains(c.Bounds) && startup.Controls.Cast<Control>().All(o => o == c || !o.Bounds.IntersectsWith(c.Bounds))),
                        "poll switch and minutes sit inside the Start tab without overlapping");
                    using (var edit = new ZoomAccountDialog([new("Sala A", "abcDEF123_-xyz")], 0))
                        Check(edit.Controls.OfType<TextBox>().All(box => !box.ReadOnly) && edit.Text == L.T("Edytuj konto"), "editing an account allows changing its name and public client ID");
                    var meetings = tabs.TabPages.Cast<TabPage>().Single(tab => tab.Text == L.T("Spotkania"));
                    tabs.SelectedTab = meetings; Application.DoEvents();
                    var editor = meetings.Controls.OfType<MeetingScheduleEditor>().Single();
                    var board = editor.Controls.OfType<CheckBox>().Single(box => box.Text == L.T("Plansza z odliczaniem"));
                    var boardText = editor.Controls.OfType<Button>().Single(button => button.Text == L.T("Tekst planszy…"));
                    var leadBox = editor.Controls.OfType<NumericUpDown>().Single();
                    Check(editor.ClientRectangle.Contains(board.Bounds) && editor.ClientRectangle.Contains(boardText.Bounds) &&
                        board.Top > leadBox.Bottom && !board.Bounds.IntersectsWith(boardText.Bounds) && !board.Enabled,
                        "board option fits below the lead time and waits for the automatic start");
                    var manual = editor.Controls.OfType<CheckBox>().Single(box => box.Text == L.T("Manualne rozpoczęcie spotkania"));
                    var auto = editor.Controls.OfType<CheckBox>().Single(box => box.Text == L.T("Automatyczny start spotkania"));
                    auto.Checked = true; board.Checked = false;
                    Check(!manual.Enabled && manual.Left > board.Left && manual.Top >= board.Bottom && editor.AutoScroll, "manual start sits under the board and needs it");
                    board.Checked = true; manual.Checked = true;
                    var timer = editor.Controls.OfType<CheckBox>().Single(box => box.Text == L.T("Odliczanie czasu spotkania"));
                    timer.Checked = true;
                    Check(editor.Value.MeetingTimer && timer.Top > manual.Bottom, "meeting timer option is saved with the meetings settings");
                    var windowsTab = tabs.TabPages.Cast<TabPage>().Single(tab => tab.Text == L.T("Okna"));
                    tabs.SelectedTab = windowsTab; Application.DoEvents();
                    var fields = windowsTab.Controls.OfType<NumericUpDown>().ToDictionary(n => n.AccessibleName!);
                    fields[L.T("JW Library")].Value = 40;
                    Check(fields[L.T("Zoom")].Value == 60, "raising the JW share lowers the Zoom share");
                    fields[L.T("Zoom")].Value = 75;
                    Check(fields[L.T("JW Library")].Value == 25, "raising the Zoom share lowers the JW share");
                    fields[L.T("Między oknami")].Value = 24; fields[L.T("Od prawej")].Value = 8;
                    windowsTab.Controls.OfType<Button>().Single(b => b.Text == L.T("Przywróć domyślne")).PerformClick();
                    Check(fields[L.T("JW Library")].Value == 33 && fields[L.T("Między oknami")].Value == 16 && fields[L.T("Od prawej")].Value == 0, "defaults restore today's layout");
                    Check(windowsTab.Controls.Cast<Control>().All(c => windowsTab.ClientRectangle.Contains(c.Bounds)), "window layout fields fit in their tab");
                    Check(Enumerable.Range(0, tabs.TabCount).All(i => TextRenderer.MeasureText(tabs.TabPages[i].Text, tabs.Font).Width + 8 <= tabs.GetTabRect(i).Width) &&
                        fields.ContainsKey(L.T("Od góry")), "every tab caption fits its header without squeezing");
                    Check(timer.Top - manual.Bottom < 200, "meeting timer follows the schedule notes without an empty gap");
                    Check(tabs.GetTabRect(0).Left >= 0 && tabs.GetTabRect(tabs.TabCount - 1).Right <= tabs.ClientSize.Width && tabs.GetTabRect(0).Top == tabs.GetTabRect(tabs.TabCount - 1).Top, "all five tabs and their captions fit the tab strip");
                    var restore = windowsTab.Controls.OfType<Button>().Single(b => b.Text == L.T("Przywróć domyślne"));
                    Check(TextRenderer.MeasureText(restore.Text, restore.Font).Width + 16 <= restore.Width, "restore defaults caption fits");
                    Check(manual.Enabled && editor.Value.ManualStart && L.T("Czy rozpocząć spotkanie?") != "" , "manual start is saved with the schedule");
                }
                using (var stopped = new MeetingProgress(true, null, board: true))
                {
                    stopped.StartPosition = FormStartPosition.Manual; stopped.Location = new(-30000, -30000); stopped.Show();
                    stopped.Stopped();
                    var resume = stopped.Controls.OfType<Button>().Single(b => b.Text == L.T("Kontynuuj rozpoczynanie"));
                    Check(stopped.Controls.OfType<Label>().Any(l => l.Text == L.T("Zatrzymane przez użytkownika")) &&
                        TextRenderer.MeasureText(resume.Text, resume.Font).Width + 16 <= resume.Width && resume.Right < stopped.Controls.OfType<Button>().Single(b => b.Text == L.T("Zamknij")).Left, "a countdown stopped by the host offers to continue starting");
                }
                foreach (bool start in new[] { true, false })
                {
                    var steps = start ? MeetingControls.StartSteps : MeetingControls.StopSteps;
                    using var checklist = new MeetingProgress(start, null);
                    checklist.StartPosition = FormStartPosition.Manual;
                    checklist.Location = new(-30000, -30000);
                    checklist.Show();
                    var labels = steps.Select(step => checklist.Controls.OfType<Label>().First(l => l.Text == L.T(step))).ToArray();
                    for (int i = 0; i < steps.Length; i++)
                    {
                        checklist.Report(L.T(steps[i]));
                        Check(labels.Count(l => l.AccessibleName!.StartsWith("✓")) == i &&
                            labels[i].AccessibleName!.StartsWith("…"), "only earlier completed actions are checked");
                    }
                    if (start)
                    {
                        checklist.ShowCountdown("02:00");
                        Check(labels[0].AccessibleName!.StartsWith("…") && labels[0].AccessibleName!.EndsWith("02:00") &&
                            labels.Skip(1).Take(steps.Length - 1).All(l => l.AccessibleName!.StartsWith("✓")), "board countdown highlights the board row and ticks finished steps");
                        checklist.ShowCountdown(null);
                    }
                    checklist.Finish(start);
                    checklist.Report(L.T(steps[0]));
                    Check(start ? labels.All(l => l.AccessibleName!.StartsWith("✓")) : labels[^1].AccessibleName!.StartsWith("×"),
                        "late reports cannot replace confirmed success or mark a failed action as complete");
                    int attempts = 0;
                    checklist.RetryRequested += (_, _) => attempts++;
                    var retry = checklist.Controls.OfType<Button>().Single(b => b.Text == L.T("Spróbuj ponownie"));
                    var close = checklist.Controls.OfType<Button>().Single(b => b.Text == L.T("Zamknij"));
                    Check(retry.Visible == !start && close.Visible && retry.Right < close.Left && retry.Top >= labels[^1].Bottom,
                        "localized retry appears only on failure, without overlapping rows or close");
                    checklist.ToggleVisibility();
                    Check(!checklist.Visible && !checklist.IsDisposed, "hiding keeps the last checklist");
                    checklist.ToggleVisibility();
                    Check(checklist.Visible && attempts == 0 && retry.Visible == !start, "reopen without executing a meeting command");
                    checklist.EnableRetry(false); retry.PerformClick();
                    Check(attempts == 0, "busy or unavailable meetings block retry");
                    checklist.EnableRetry(true); retry.PerformClick();
                    Check(attempts == (start ? 0 : 1), "only a failed checklist can request one retry");
                    var chat = new MeetingMessages { AtStart = true, AtEnd = true };
                    using var announced = new MeetingProgress(start, null, messages: chat);
                    foreach (var step in chat.Steps(start))
                    {
                        announced.Report(L.T(step));
                        if (step == MeetingMessages.StartStep || step == MeetingMessages.StopStep) announced.MessageWarning();
                    }
                    announced.Finish(true);
                    var withChat = announced.Controls.OfType<Label>().Where(l => l.Text.Length > 0).Skip(2).ToArray();
                    Check(withChat.Length == steps.Length + 1 && withChat.Count(l => l.AccessibleName!.StartsWith("✓")) == steps.Length &&
                        withChat[start ? 0 : steps.Length].AccessibleName!.StartsWith("!") &&
                        announced.AccessibleName!.EndsWith($"{steps.Length} / {steps.Length + 1}"),
                        "missing chat is never reported as a successful send");
                }
            }
            Console.WriteLine($"PASS: {checks} native window checks. Only off-screen test windows were changed.");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
        finally { otherApp.Close(); target.Close(); }
    }
}
