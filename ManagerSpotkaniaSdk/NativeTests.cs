namespace Ekran;

internal static class NativeTests
{
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(nint hwnd, out uint key, out byte alpha, out uint flags);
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
            using (var mirrorSource = new Form { StartPosition = FormStartPosition.Manual, Bounds = new(100, 100, 800, 500), Text = "Mirror source" })
            {
                mirrorSource.Show(); Application.DoEvents();
                var before = Native.Bounds(mirrorSource.Handle); var placement = WindowPicker.Save(mirrorSource.Handle);
                WindowPicker.Resize(mirrorSource.Handle); Application.DoEvents();
                var fitted = MirrorWindow.ClientBounds(mirrorSource.Handle);
                Check(Math.Abs(fitted.Width * 9 - fitted.Height * 16) <= 16 && fitted.Width >= 1000, $"a shown window gets a 16:9 client area ({fitted.Size})");
                WindowPicker.Restore(mirrorSource.Handle, placement); Application.DoEvents();
                Check(Native.Bounds(mirrorSource.Handle) == before, "ending the show puts the window back where it was");
                using var mirror = new MirrorWindow(mirrorSource.Handle, new Rectangle(-30000, -30000, 1280, 720), showCursor: true);
                bool closed = false; mirror.SourceClosed += () => closed = true;
                mirror.Show(); Application.DoEvents();
                Check(mirror.Registered && mirror.Destination == MirrorRules.Letterbox(MirrorWindow.ClientBounds(mirrorSource.Handle).Size, new(0, 0, 1280, 720)) && mirror.TopMost, "the mirror shows the window live, letterboxed on the presentation screen");
                using (var curtain = new FadeWindow(new Rectangle(-30000, -30000, 1280, 720)))
                using (var later = new MirrorWindow(mirrorSource.Handle, new Rectangle(-30000, -30000, 1280, 720), showCursor: false))
                {
                    curtain.Show(); later.Show(); Native.Layer(curtain.Handle, true);
                    for (int i = 0; i < 5; i++) { Application.DoEvents(); Thread.Sleep(20); }
                    var order = Native.Windows();
                    Check(order.IndexOf(curtain.Handle) < order.IndexOf(later.Handle), "a mirror shown during a fade stays under the black curtain");
                }
                using (var hoverTarget = new Form { StartPosition = FormStartPosition.Manual, Bounds = new(-30000, -30000, 400, 300), TopMost = true, Text = "Hover target" })
                using (var frame = new HighlightFrame())
                {
                    hoverTarget.Show(); Application.DoEvents();
                    var visible = Native.VisibleBounds(hoverTarget.Handle);
                    Check(WindowPicker.Hovered(new(visible.Left + 50, visible.Top + 50), []) == hoverTarget.Handle && WindowPicker.Hovered(new(visible.Left + 50, visible.Top + 50), [hoverTarget.Handle]) != hoverTarget.Handle, "the picker finds the window under the cursor, skipping its own overlays");
                    frame.Place(visible); frame.Show(); Application.DoEvents();
                    Check(Native.Bounds(frame.Handle).Contains(visible) && (Native.GetStyle(frame.Handle, -20) & 0x20) != 0 && frame.TopMost && GetLayeredWindowAttributes(frame.Handle, out _, out byte alpha, out _) && alpha > 200, "the highlight frame rings the window without catching the click");
                }
                using (var browser = new Form { StartPosition = FormStartPosition.Manual, Bounds = new(120, 120, 900, 600), Text = "Browser" })
                {
                    var page = new RichTextBox { Dock = DockStyle.Fill, Text = "Strona" };
                    browser.Controls.Add(page); browser.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 90, BackColor = Color.Gray });
                    browser.Show(); Application.DoEvents();
                    var pageBounds = page.RectangleToScreen(page.ClientRectangle);
                    var found = WindowPicker.PageArea(browser.Handle);
                    Check(found is Rectangle area && area.Contains(pageBounds.Left + 5, pageBounds.Top + 5) && area.Top >= pageBounds.Top - 4 && area.Height <= pageBounds.Height + 8, $"the page area is found without the toolbar ({found} vs {pageBounds})");
                    WindowPicker.Resize(browser.Handle, pageOnly: true); Application.DoEvents();
                    var fittedPage = WindowPicker.PageArea(browser.Handle) ?? Rectangle.Empty;
                    Check(Math.Abs(fittedPage.Width * 9 - fittedPage.Height * 16) <= 48 && fittedPage.Width >= 1000, $"page-only makes the page itself 16:9 ({fittedPage.Size})");
                    using var pageMirror = new MirrorWindow(browser.Handle, new Rectangle(-30000, -30000, 1280, 720), showCursor: false, pageOnly: true);
                    pageMirror.Show();
                    for (int i = 0; i < 60 && pageMirror.Destination != MirrorRules.Letterbox(fittedPage.Size, new(0, 0, 1280, 720)); i++) { Application.DoEvents(); Thread.Sleep(30); }
                    Check(pageMirror.Destination == MirrorRules.Letterbox(fittedPage.Size, new(0, 0, 1280, 720)), "the mirror shows only the page");
                }
                var slowWatch = System.Diagnostics.Stopwatch.StartNew();
                Check(WindowPicker.Within(() => { Thread.Sleep(5000); return new Rectangle(1, 1, 100, 100); }, 300) == null && slowWatch.ElapsedMilliseconds < 1500 && WindowPicker.Within(() => new Rectangle(1, 1, 100, 100), 300) == new Rectangle(1, 1, 100, 100), "a program that does not answer where its page is cannot hang Manager");
                using (var slowSource = new Form { StartPosition = FormStartPosition.Manual, Bounds = new(140, 140, 800, 450), Text = "Slow document" })
                {
                    slowSource.Show(); Application.DoEvents();
                    using var slowMirror = new MirrorWindow(slowSource.Handle, new Rectangle(-30000, -30000, 1280, 720), showCursor: false, pageOnly: true, pageArea: _ => { Thread.Sleep(10000); return null; });
                    slowMirror.Show();
                    long longest = 0; var loop = System.Diagnostics.Stopwatch.StartNew();
                    while (loop.ElapsedMilliseconds < 2600) { var step = System.Diagnostics.Stopwatch.StartNew(); Application.DoEvents(); Thread.Sleep(10); longest = Math.Max(longest, step.ElapsedMilliseconds); }
                    Check(longest < 400 && slowMirror.Destination == MirrorRules.Letterbox(MirrorWindow.ClientBounds(slowSource.Handle).Size, new(0, 0, 1280, 720)), $"a slow page lookup keeps the mirror live and shows the whole window (longest pause {longest} ms)");
                }
                using (var arrow = new CursorOverlay())
                {
                    arrow.StartPosition = FormStartPosition.Manual; arrow.Location = new(-30000, -30000); arrow.Show(); Application.DoEvents();
                    using var drawn = new Bitmap(arrow.Width, arrow.Height); arrow.DrawToBitmap(drawn, new(0, 0, arrow.Width, arrow.Height));
                    var colors = new HashSet<int>(); for (int x = 0; x < drawn.Width; x++) for (int y = 0; y < drawn.Height; y++) colors.Add(drawn.GetPixel(x, y).ToArgb() & 0xFFFFFF);
                    Check(colors.SetEquals([0xFF00FF, 0xFFFFFF, 0x000000]) && arrow.Height >= 30, "the drawn cursor is a solid white arrow with a black outline (" + string.Join(",", colors.Select(c => c.ToString("X6"))) + ")");
                }
                var escTimer = new System.Windows.Forms.Timer { Interval = 300 };
                escTimer.Tick += (_, _) => { escTimer.Stop(); var picker = Application.OpenForms.Cast<Form>().LastOrDefault(f => f.Cursor == Cursors.Cross); if (picker != null) Native.PostMessage(picker.Handle, 0x0100, 0x1B, 0); };
                using (var owner = new Form { StartPosition = FormStartPosition.Manual, Bounds = new(200, 200, 300, 200) })
                {
                    owner.Show(); escTimer.Start();
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    Check(WindowPicker.Pick(owner, null) == 0 && watch.ElapsedMilliseconds < 3000, "Esc ends choosing a window");
                }
                escTimer.Dispose();
                using (var ask = new MirrorConfirm(mirrorSource.Handle, "Mirror source"))
                {
                    ask.StartPosition = FormStartPosition.Manual; ask.Location = new(-30000, -30000); ask.Show(); Application.DoEvents();
                    var preview = ask.Controls.OfType<Panel>().Single();
                    Check(ask.Registered && ask.Controls.OfType<Label>().All(l => l.Top >= preview.Bottom) && ask.Controls.OfType<Button>().All(b => ask.ClientRectangle.Contains(b.Bounds) && b.Top > preview.Bottom),
                        "the show question has a live thumbnail of the clicked window above it");
                }
                mirrorSource.Close();
                for (int i = 0; i < 25 && !closed; i++) { Thread.Sleep(40); Application.DoEvents(); }
                Check(closed, "closing the shown window ends the mirror");
            }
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
                    var headerIcons = panel.Controls.OfType<HeaderButton>().ToArray();
                    var mirrorTile = panel.Controls.OfType<MirrorTile>().Single();
                    Check(headerIcons.Length == 5 && headerIcons.Any(b => b.AccessibleName == L.T("Pokaż okno")) && headerIcons.All(b => panel.ClientRectangle.Contains(b.Bounds) && headerIcons.All(o => o == b || !o.Bounds.IntersectsWith(b.Bounds)))
                        && !mirrorTile.Visible && mirrorTile.Bounds == Rectangle.Union(panel.Controls.OfType<SourceButton>().First().Bounds, panel.Controls.OfType<SourceButton>().Last().Bounds), "the show-window icon sits in the header and its tile waits hidden in " + language);
                    var spotlightIcon = headerIcons.Single(b => b.AccessibleName == L.T("Wyróżnienie mojego wideo"));
                    Check(!spotlightIcon.Visible && panel.Controls.Cast<Control>().All(c => c == spotlightIcon || !c.Bounds.IntersectsWith(spotlightIcon.Bounds)),
                        "the spotlight icon waits hidden beside the state line without covering anything in " + language);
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
                    Check(editor.DisplayRectangle.Contains(board.Bounds) && editor.DisplayRectangle.Contains(boardText.Bounds) &&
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
                    var onceDate = editor.Controls.OfType<DateTimePicker>().Single();
                    var onceTime = editor.Controls.OfType<MaskedTextBox>().Single(f => f.AccessibleName == L.T("Jednorazowe spotkania") + " HH:mm");
                    var onceList = editor.Controls.OfType<ListBox>().Single();
                    Button OnceButton(string key) => editor.Controls.OfType<Button>().Single(b => b.Text == L.T(key));
                    onceDate.Value = DateTime.Today.AddDays(30); onceTime.Text = "10:00"; OnceButton("Dodaj").PerformClick();
                    onceDate.Value = DateTime.Today.AddDays(20); onceTime.Text = "09:30"; OnceButton("Dodaj").PerformClick();
                    Check(editor.Value.OneTime.SequenceEqual([DateTime.Today.AddDays(20).AddMinutes(570), DateTime.Today.AddDays(30).AddHours(10)]) && onceList.Items.Count == 2, "one-time meetings are added in date order");
                    onceList.SelectedIndex = 1;
                    Check(onceDate.Value.Date == DateTime.Today.AddDays(30) && onceTime.Text == "10:00", "choosing a one-time meeting fills the fields for editing");
                    onceTime.Text = "11:15"; OnceButton("Zapisz zmianę").PerformClick();
                    Check(editor.Value.OneTime[1] == DateTime.Today.AddDays(30).AddMinutes(675) && onceList.Items.Count == 2, "editing changes the chosen one-time meeting");
                    onceList.SelectedIndex = 0; OnceButton("Usuń").PerformClick();
                    Check(editor.Value.OneTime.SequenceEqual([DateTime.Today.AddDays(30).AddMinutes(675)]), "removing deletes the chosen one-time meeting");
                    var onceControls = new Control[] { onceDate, onceTime, onceList, OnceButton("Dodaj"), OnceButton("Zapisz zmianę"), OnceButton("Usuń") };
                    Check(onceControls.All(c => editor.Controls.Cast<Control>().All(o => o == c || !o.Bounds.IntersectsWith(c.Bounds))) && onceList.Top > editor.Controls.OfType<ComboBox>().Max(c => c.Bottom)
                        && onceControls.OfType<Button>().All(b => TextRenderer.MeasureText(b.Text, b.Font).Width + 8 <= b.Width), "one-time meeting controls sit under the weekend day without overlapping");
                    using (var past = new MeetingScheduleEditor(new() { OneTime = [DateTime.Now.AddDays(-1), DateTime.Now.AddDays(1)] }))
                        Check(past.Value.OneTime.Count == 1, "past one-time meetings disappear");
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
                    var mirrorCursor = windowsTab.Controls.OfType<CheckBox>().Single(b => b.Text == L.T("Pokazuj kursor na drugim ekranie"));
                    Check(!mirrorCursor.Checked && TextRenderer.MeasureText(mirrorCursor.Text, mirrorCursor.Font).Width + 24 <= mirrorCursor.Width, "the mirror cursor option is off by default and fits");
                    var pageOnlyBox = windowsTab.Controls.OfType<CheckBox>().Single(b => b.Text == L.T("Ukrywaj panel sterowania udostępnianego okna"));
                    var pageHint = windowsTab.Controls.OfType<Label>().Single(l => l.Text == L.T("W przeglądarce: tylko strona, bez kart i paska adresu."));
                    Check(!pageOnlyBox.Checked && TextRenderer.MeasureText(pageOnlyBox.Text, pageOnlyBox.Font).Width + 24 <= pageOnlyBox.Width && TextRenderer.MeasureText(pageHint.Text, pageHint.Font, new Size(pageHint.Width, 0), TextFormatFlags.WordBreak).Height <= pageHint.Height, "the hide-controls option is off by default and its texts fit in " + L.Language);
                    Check(windowsTab.Controls.Cast<Control>().All(c => windowsTab.ClientRectangle.Contains(c.Bounds)), $"window layout fields fit in their tab (bottom {windowsTab.Controls.Cast<Control>().Max(c => c.Bottom)} of {windowsTab.ClientSize})");
                    var generalTab = tabs.TabPages[0]; tabs.SelectedTab = generalTab; Application.DoEvents();
                    var autoSpotlightBox = generalTab.Controls.OfType<CheckBox>().Single(b => b.Text == L.T("Automatyczne wyróżnienie przy zmianie ekranu"));
                    Check(autoSpotlightBox.Checked && TextRenderer.MeasureText(autoSpotlightBox.Text, autoSpotlightBox.Font).Width + 24 <= autoSpotlightBox.Width, $"the automatic spotlight option is on by default and fits in {L.Language} (checked {autoSpotlightBox.Checked}, {TextRenderer.MeasureText(autoSpotlightBox.Text, autoSpotlightBox.Font).Width} + 24 of {autoSpotlightBox.Width})");
                    Check(generalTab.Controls.Cast<Control>().All(c => generalTab.ClientRectangle.Contains(c.Bounds)), $"both shortcut fields fit the general tab (bottom {generalTab.Controls.Cast<Control>().Max(c => c.Bottom)} of {generalTab.ClientSize})");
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
