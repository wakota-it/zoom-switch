using System.Drawing.Drawing2D;

namespace Ekran;

internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(17, 21, 30), Surface = Color.FromArgb(27, 33, 45), Text = Color.FromArgb(242, 244, 250), Muted = Color.FromArgb(158, 169, 188), Purple = Color.FromArgb(185, 164, 255), Cyan = Color.FromArgb(108, 217, 224);
    public static readonly Color ZoomBlue = Color.FromArgb(11, 92, 255), ZoomText = Color.FromArgb(98, 156, 255);
    public static Font Font(float size, FontStyle style = FontStyle.Regular) => new("Segoe UI", size, style);
    public static Label Label(string text, int x, int y, int w, int h, float size = 10, Color? color = null, FontStyle style = FontStyle.Regular) => new() { Text = text, Location = new(x, y), Size = new(w, h), Font = Font(size, style), ForeColor = color ?? Text, BackColor = Color.Transparent };
    public static Button Button(string text, int x, int y, int w, int h)
    {
        var b = new Button { Text = text, Location = new(x, y), Size = new(w, h), FlatStyle = FlatStyle.Flat, BackColor = Surface, ForeColor = Text, Font = Font(10), Cursor = Cursors.Hand };
        b.FlatAppearance.BorderColor = Color.FromArgb(57, 68, 87); return b;
    }
    public static Icon Icon()
    {
        using var bitmap = new Bitmap(64, 64);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Color.Transparent);
            using var bg = new SolidBrush(Bg); g.FillEllipse(bg, 0, 0, 63, 63);
            using var p = new Pen(Purple, 4); using var c = new Pen(Cyan, 4);
            g.DrawRectangle(p, 12, 16, 29, 22); g.DrawRectangle(c, 24, 27, 28, 22);
        }
        nint handle = bitmap.GetHicon();
        using var borrowed = System.Drawing.Icon.FromHandle(handle);
        var icon = (Icon)borrowed.Clone(); Native.DestroyIcon(handle); return icon;
    }
    public static string Hotkey(uint mod, uint key)
    {
        if (key == 0) return L.T("Nie ustawiono");
        var parts = new List<string>();
        if ((mod & 2) != 0) parts.Add("Ctrl"); if ((mod & 1) != 0) parts.Add("Alt"); if ((mod & 4) != 0) parts.Add("Shift");
        parts.Add(key == 32 ? L.T("Spacja") : ((Keys)key).ToString()); return string.Join(" + ", parts);
    }
}

internal sealed class SourceButton : Button
{
    protected override void WndProc(ref Message m)
    {
        // A presentation UWP view can be hidden by the shell when another app
        // takes focus. A mouse click may choose a source without taking focus.
        if (m.Msg == 0x0021) { m.Result = 3; return; }
        base.WndProc(ref m);
    }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool Chosen { get; set; }
    public Color Accent { get; }
    public string Caption { get; }
    public string Detail { get; }
    readonly Bitmap appImage;
    readonly Rectangle imageCrop;
    bool hover;
    readonly Font captionFont = Theme.Font(13, FontStyle.Bold), detailFont = Theme.Font(9);
    public SourceButton(string caption, string detail, Color accent, Rectangle bounds)
    {
        Caption = caption; Detail = detail; Accent = accent; Bounds = bounds;
        string asset = caption == "JW Library" ? "JwLibrary.png" : "Zoom.png";
        using (var stream = typeof(SourceButton).Assembly.GetManifestResourceStream("Ekran.Assets." + asset)!)
        using (var original = Image.FromStream(stream)) appImage = new Bitmap(original);
        imageCrop = caption == "JW Library" ? new(18, 13, 80, 80) : new(21, 11, 80, 80);
        Text = caption; AccessibleName = L.T("Pokaż ") + caption; TabStop = true; Cursor = Cursors.Hand;
        FlatStyle = FlatStyle.Flat; Font = Theme.Font(13, FontStyle.Bold);
        MouseEnter += (_, _) => { hover = true; Invalidate(); }; MouseLeave += (_, _) => { hover = false; Invalidate(); };
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Theme.Bg);
        using var path = new GraphicsPath();
        int r = 18, w = Width - 2, h = Height - 2;
        path.AddRoundedRectangle(new RectangleF(1, 1, w, h), new SizeF(r, r));
        using var fill = new SolidBrush(!Enabled ? Theme.Bg : Chosen ? (Caption == "Zoom" ? Color.FromArgb(22, 39, 70) : Color.FromArgb(45, 43, 66)) : hover ? Color.FromArgb(37, 45, 61) : Theme.Surface);
        using var border = new Pen(Chosen ? Accent : Color.FromArgb(52, 62, 80), Chosen ? 2 : 1);
        g.FillPath(fill, path); g.DrawPath(border, path);
        using var accent = new SolidBrush(Accent);
        var imageState = g.Save();
        var imageBounds = new Rectangle(22, 20, 32, 32);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        if (Caption == "Zoom")
        {
            using var circle = new GraphicsPath(); circle.AddEllipse(imageBounds); g.SetClip(circle);
        }
        g.DrawImage(appImage, imageBounds, imageCrop, GraphicsUnit.Pixel);
        g.Restore(imageState);
        if (Chosen) { g.FillEllipse(accent, Width - 32, 24, 9, 9); }
        TextRenderer.DrawText(g, Caption, captionFont, new Rectangle(19, 62, Width - 34, 30), Enabled ? Theme.Text : Theme.Muted, TextFormatFlags.Left);
        TextRenderer.DrawText(g, L.T(Detail), detailFont, new Rectangle(20, 96, Width - 30, 25), Theme.Muted, TextFormatFlags.Left);
        if (Focused) { using var focus = new Pen(Accent) { DashStyle = DashStyle.Dot }; g.DrawRectangle(focus, 8, 8, Width - 17, Height - 17); }
    }
    protected override void Dispose(bool disposing) { if (disposing) { captionFont.Dispose(); detailFont.Dispose(); appImage.Dispose(); } base.Dispose(disposing); }
}

internal sealed class HeaderButton : Button
{
    readonly bool checklist;
    internal HeaderButton(bool checklist = false)
    {
        this.checklist = checklist;
        FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
        BackColor = Theme.Bg; ForeColor = Theme.Muted;
        FlatAppearance.MouseOverBackColor = Theme.Surface;
        FlatAppearance.MouseDownBackColor = Color.FromArgb(37, 45, 61);
        Cursor = Cursors.Hand; AccessibleName = L.T(checklist ? "Lista kroków spotkania" : "Ustawienia");
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = Width / 2f, cy = Height / 2f, radius = Math.Min(Width, Height) * 0.27f;
        if (checklist)
        {
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(radius / 11f, radius / 11f);
            using var pen = new Pen(ForeColor, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            foreach (float y in new float[] { -7, 0, 7 })
            {
                g.DrawLines(pen, new PointF[] { new(-10, y), new(-8, y+2), new(-5, y-2) });
                g.DrawLine(pen, -1, y, 10, y);
            }
            return;
        }
        var teeth = new PointF[32];
        for (int i = 0; i < teeth.Length; i++)
        {
            double angle = (i - 0.5) * Math.PI / 16;
            float r = radius * (i % 4 is 0 or 3 ? 0.76f : 1f);
            teeth[i] = new(cx + r * (float)Math.Cos(angle), cy + r * (float)Math.Sin(angle));
        }
        using var gear = new GraphicsPath(FillMode.Alternate);
        gear.AddPolygon(teeth);
        float hole = radius * 0.35f;
        gear.AddEllipse(cx - hole, cy - hole, hole * 2, hole * 2);
        using var fill = new SolidBrush(ForeColor); g.FillPath(fill, gear);
    }
}

internal sealed class MeetingButton : Button
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool Active { get; set; }
    public MeetingButton()
    {
        Text = L.T("ZACZNIJ SPOTKANIE"); FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
        Font = Theme.Font(10, FontStyle.Bold); BackColor = Theme.Bg; Cursor = Cursors.Hand;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Theme.Bg); g.SmoothingMode = SmoothingMode.AntiAlias;
        Color green = Color.FromArgb(97, 234, 162);
        if (Active)
            for (int i = 0; i < 3; i++)
            {
                using var glow = new Pen(Color.FromArgb(30 + i * 22, green), 2);
                using var outline = new GraphicsPath(); outline.AddRoundedRectangle(new RectangleF(i + 1, i + 1, Width - 2 * i - 3, Height - 2 * i - 3), new SizeF(13, 13)); g.DrawPath(glow, outline);
            }
        using var shape = new GraphicsPath(); shape.AddRoundedRectangle(new RectangleF(4, 4, Width - 9, Height - 9), new SizeF(10, 10));
        using var fill = new SolidBrush(Active ? Color.FromArgb(21, 61, 43) : Theme.Surface); g.FillPath(fill, shape);
        using var border = new Pen(Active ? green : Theme.Muted, Active ? 1.5f : 1); g.DrawPath(border, shape);
        TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? (Active ? green : Theme.Text) : Theme.Muted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}

internal sealed class MainForm : Form
{
    Settings settings = Settings.Load();
    readonly bool demo;
    readonly LayerController controller;
    readonly SelectionHints selectionHints = new();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 250 };
    readonly SourceButton library, zoom;
    readonly HeaderButton options, stepsButton;
    readonly MeetingButton meeting;
    MeetingProgress? checklist;
    readonly CancellationTokenSource meetingCancellation = new();
    bool meetingActive, meetingBusy, meetingConfirmOpen;
    bool openingAttempted, openingConfirmed;
    bool startupChoicePending = true;
    bool quickStarting;
    bool settingsOpen;
    MeetingScheduleLedger? scheduleLedger;
    readonly System.Windows.Forms.Timer scheduleTimer = new() { Interval = 10000 };
    readonly System.Windows.Forms.Timer countdownTimer = new() { Interval = 1000 };
    readonly Label countdown, countdownCaption;
    readonly ToolTip tooltips = new();
    readonly Label state, hint, shortcut, monitorLabel;
    readonly List<Form> demoWindows = new();
    bool switching, ending, refreshing, hotkeyRegistered, refreshQueued;
    Source? pending;
    readonly Native.EventProc winEvent;
    readonly List<nint> hooks = new();
    string? notice;

    public MainForm(bool demo)
    {
        this.demo = demo; controller = new(demo);
        L.Set(settings.Language);
        TopMost = settings.PanelTopmost;
        Text = demo ? L.T("MANAGER SPOTKANIA — podgląd testowy") : L.T("MANAGER SPOTKANIA");
        Icon = Theme.Icon(); BackColor = Theme.Bg; ForeColor = Theme.Text;
        Font = Theme.Font(10); AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new(488, 450); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.Manual;
        var work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1200, 800);
        Location = new(work.Left + Math.Max(0, (work.Width - Width) / 2), work.Top + Math.Max(0, (work.Height - Height) / 2));
        Controls.Add(Theme.Label(L.T("MANAGER SPOTKANIA"), 26, 22, 340, 23, 9, Theme.Muted, FontStyle.Bold));
        stepsButton = new HeaderButton(true) { Location = new(376, 13), Size = new(40, 40), TabIndex = 1 };
        Controls.Add(stepsButton); tooltips.SetToolTip(stepsButton, stepsButton.AccessibleName);
        stepsButton.Click += (_, _) =>
        {
            if (checklist == null || checklist.IsDisposed)
                checklist = new MeetingProgress(!meetingActive, this, preview: true, messages: settings.Messages);
            checklist.ToggleVisibility();
        };
        options = new HeaderButton { Location = new(422, 13), Size = new(40, 40), TabIndex = 0 };
        Controls.Add(options); tooltips.SetToolTip(options, L.T("Ustawienia"));
        options.Click += (_, _) => OpenSettings();
        Controls.Add(Theme.Label(L.T("Co pokazać?"), 24, 45, 430, 47, 25, Theme.Text, FontStyle.Bold));
        monitorLabel = Theme.Label(L.T("Wyszukuję drugi monitor…"), 32, 104, 429, 24, 10, Theme.Muted); Controls.Add(monitorLabel);
        library = new("JW Library", L.T("Materiały i multimedia"), Theme.Purple, new(26, 144, 210, 135));
        zoom = new("Zoom", L.T("Obraz ze spotkania"), Theme.ZoomBlue, new(252, 144, 210, 135));
        Controls.Add(library); Controls.Add(zoom);
        library.Click += async (_, _) => await Choose(Source.Library);
        zoom.Click += async (_, _) => await Choose(Source.Zoom);
        state = Theme.Label(L.T("Wybierz okno, które ma być na wierzchu"), 26, 298, 436, 24, 10, Theme.Text, FontStyle.Bold); Controls.Add(state);
        hint = Theme.Label("", 26, 328, 436, 45, 9, Theme.Muted); Controls.Add(hint);
        shortcut = Theme.Label("", 26, 376, 436, 20, 9, Theme.Muted); Controls.Add(shortcut);
        countdownCaption = Theme.Label(L.T("Do spotkania"), 26, 396, 210, 15, 8, Theme.Muted); Controls.Add(countdownCaption);
        countdown = Theme.Label("", 26, 410, 210, 28, 13, Theme.Text, FontStyle.Bold); Controls.Add(countdown);
        meeting = new MeetingButton { Location = new(250, 401), Size = new(216, 42), AccessibleName = L.T("ZACZNIJ SPOTKANIE") };
        Controls.Add(meeting); meeting.Click += async (_, _) => await ChangeMeetingMode();
        winEvent = (_, _, hwnd, obj, _, _, _) =>
        {
            if (obj != 0 || ending || !IsHandleCreated || refreshQueued) return;
            refreshQueued = true;
            try { BeginInvoke(() => { refreshQueued = false; if (!switching) RefreshState(); }); }
            catch { refreshQueued = false; }
        };
        Shown += (_, _) =>
        {
            if (demo) CreateDemoWindows();
            RegisterShortcut();
            foreach (var range in new[] { (3u, 3u), (0x8000u, 0x8004u), (0x800Bu, 0x800Bu), (0x16u, 0x17u) })
            { var h = Native.SetWinEventHook(range.Item1, range.Item2, 0, winEvent, 0, 0, 0); if (h != 0) hooks.Add(h); }
            RefreshState(); timer.Start();
            RefreshCountdown(); countdownTimer.Start();
            if (!demo) scheduleTimer.Start();
            if (!demo) StartupWindows.PositionPanel(this, planned: true);
            if (!demo && settings.QuickStartEnabled)
            {
                try { QuickStartShortcut.Sync(true); }
                catch (Exception e) { notice = L.T("Nie udało się zapisać ustawień obok EXE: ") + e.Message; }
            }
        };
        timer.Tick += (_, _) => { if (!switching) RefreshState(); };
        scheduleTimer.Tick += async (_, _) => await CheckMeetingSchedule();
        countdownTimer.Tick += (_, _) => RefreshCountdown();
        FormClosing += (_, e) =>
        {
            ending = true; meetingCancellation.Cancel(); checklist?.Dispose(); timer.Stop(); scheduleTimer.Stop(); countdownTimer.Stop(); foreach (nint h in hooks) Native.UnhookWinEvent(h); hooks.Clear();
            Native.UnregisterHotKey(Handle, 1); controller.Dispose(); selectionHints.Dispose(); tooltips.Dispose();
            foreach (var window in demoWindows) window.Close();
        };
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        // Establish the final corner before the panel's first visible frame,
        // even when JW has not been opened or arranged yet.
        if (!demo) StartupWindows.PositionPanel(this, planned: true, beforeShow: true);
    }

    void RefreshState()
    {
        if (refreshing || ending) return;
        refreshing = true;
        try
        {
            controller.Scan(settings);
            if (startupChoicePending && !switching && controller.Pair.Library != null && controller.Select(Source.Library)) startupChoicePending = false;
            controller.Guard();
            if (!demo) selectionHints.Update(controller.Screen, settings.HideZoomSelectionHints);
            monitorLabel.Text = controller.Screen is Screen s ? $"{(demo ? L.T("TRYB TESTOWY  ·  ") : "")}{s.DeviceName.Replace("\\\\.\\", "")}  ·  {s.Bounds.Width} × {s.Bounds.Height}" : L.T("Drugi monitor nie jest dostępny");
            library.Chosen = controller.Selected == Source.Library; zoom.Chosen = controller.Selected == Source.Zoom;
            library.Enabled = !quickStarting;
            zoom.Enabled = !quickStarting && !controller.ZoomLocked;
            tooltips.SetToolTip(zoom, controller.ZoomLocked ? L.T("Podczas udostępniania Zoom jest zablokowany. Na ekranie prezentacji pozostaje JW Library.") : null);
            library.Invalidate(); zoom.Invalidate();
            state.Text = controller.Selected != Source.None && !controller.Confirmed ? L.T("Wysuwam wybrane okno…") : controller.Selected switch { Source.Library => L.T("●  Na wierzchu: JW Library"), Source.Zoom => L.T("●  Na wierzchu: Zoom"), _ => L.T("Wybierz okno, które ma być na wierzchu") };
            state.ForeColor = controller.Selected == Source.Zoom ? Theme.ZoomText : controller.Selected == Source.Library ? Theme.Purple : Theme.Text;
            bool ready = controller.Selected != Source.None && controller.Pair.Library != null && controller.Pair.Zoom != null &&
                (controller.Message == controller.Pair.Message || controller.Message == L.T("Na wierzchu: JW Library") || controller.Message == L.T("Na wierzchu: Zoom"));
            hint.Text = notice ?? (ready ? "" : controller.Message);
            if (notice == null && controller.ZoomLocked && controller.Selected == Source.Library) hint.Text = L.T("Podczas udostępniania Zoom jest zablokowany. Na ekranie prezentacji pozostaje JW Library.");
            else if (notice == null && selectionHints.HiddenCount > 0) hint.Text = L.T("Ukryto oznaczenia monitora Zoom.");
            shortcut.Visible = settings.HotkeyKey != 0;
            shortcut.Text = shortcut.Visible ? L.T("Skrót: ") + Theme.Hotkey(settings.HotkeyModifiers, settings.HotkeyKey) : "";
            if (!hotkeyRegistered && settings.HotkeyKey != 0) shortcut.Text += L.T(" (zajęty)");
            bool conferenceOpen = MeetingControls.MeetingOpen();
            if (!conferenceOpen && !meetingBusy) meetingActive = openingAttempted = openingConfirmed = false;
            if (checklist is { IsDisposed: false })
                checklist.EnableRetry(conferenceOpen && !quickStarting && !meetingBusy && !meetingConfirmOpen &&
                    !settingsOpen && checklist.Starting != meetingActive);
            meeting.Visible = settings.MeetingControlEnabled;
            meeting.Active = meetingActive; meeting.Enabled = !quickStarting && !meetingBusy && conferenceOpen;
            meeting.Text = L.T(meetingBusy ? "Zmieniam ustawienia…" : meetingActive ? "TRWA SPOTKANIE" : "ZACZNIJ SPOTKANIE");
            meeting.AccessibleName = meeting.Text; meeting.Invalidate();
        }
        catch (Exception e) { notice = L.T("Nie udało się odczytać okien: ") + e.Message; hint.Text = notice; }
        finally { refreshing = false; }
    }

    async Task Choose(Source source)
    {
        startupChoicePending = false;
        if (controller.ZoomLocked && source == Source.Library) return;
        if (!switching && controller.Selected == source)
        {
            pending = null; controller.Release(); notice = null; RefreshState();
            return;
        }
        await Switch(source);
    }
    void RefreshCountdown()
    {
        if (ending) return;
        var now = DateTime.Now;
        var next = settings.Schedule.UpcomingToday(now);
        countdown.Visible = countdownCaption.Visible = next != null;
        countdownCaption.Text = L.T("Do spotkania");
        countdown.Text = next is DateTime time ? MeetingScheduleSettings.Countdown(now, time) : "";
        tooltips.SetToolTip(countdown, next?.ToString("dd.MM.yyyy HH:mm"));
    }

    async Task Switch(Source source)
    {
        if (switching) { pending = source; return; }
        controller.Scan(settings);
        if (source == Source.Library && controller.Pair.Library is Target target && controller.Screen is Screen screen &&
            target.Safe(screen, demo) && Native.Cloaked(target.Handle) && Native.OnCurrentDesktop(target.Handle) == true)
        {
            // Only an explicit user choice may reactivate a shell-hidden view.
            // The guard never activates applications or changes desktops.
            switching = true; controller.Paused = true;
            try
            {
                Native.SetForegroundWindow(target.Handle);
                for (int i = 0; i < 12 && target.Alive && Native.Cloaked(target.Handle); i++) await Task.Delay(60);
            }
            finally { controller.Paused = false; switching = false; controller.Scan(settings); }
        }
        if (!controller.CanSelect(source, out string error)) { notice = error; RefreshState(); return; }
        notice = null; switching = true;
        try
        {
            if (settings.Fade && controller.Screen != null && source != controller.Selected)
            {
                using var curtain = new FadeWindow(controller.Screen.Bounds);
                await curtain.Animate(Math.Clamp(settings.Duration, 180, 1000), () => { if (!controller.Select(source)) notice = controller.Message; });
            }
            else if (!controller.Select(source)) notice = controller.Message;
        }
        catch (Exception e) { notice = L.T("Przełączenie nie powiodło się: ") + e.Message; }
        finally { switching = false; RefreshState(); }
        if (ending) return;
        if (pending is Source next) { pending = null; await Switch(next); }
        else if (settings.MinimizePanel && notice == null) WindowState = FormWindowState.Minimized;
    }

    void OpenSettings()
    {
        settingsOpen = true;
        Native.UnregisterHotKey(Handle, 1); hotkeyRegistered = false;
        using var dialog = new SettingsForm(settings) { TopMost = this.TopMost };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            if (settings.Monitor != dialog.Result.Monitor) controller.Release();
            settings = dialog.Result;
            TopMost = settings.PanelTopmost;
            L.Set(settings.Language); L.Refresh(this);
            tooltips.SetToolTip(options, L.T("Ustawienia"));
            tooltips.SetToolTip(stepsButton, stepsButton.AccessibleName);
            checklist?.RefreshLanguage();
            if (checklist is { IsPreview: true }) { checklist.Dispose(); checklist = null; }
            library.AccessibleName = L.T("Pokaż ") + library.Caption;
            zoom.AccessibleName = L.T("Pokaż ") + zoom.Caption;
            try { settings.Save(); QuickStartShortcut.Sync(settings.QuickStartEnabled); notice = null; }
            catch (Exception e) { notice = L.T("Nie udało się zapisać ustawień obok EXE: ") + e.Message; }
        }
        settingsOpen = false; RegisterShortcut(); RefreshState(); RefreshCountdown();
    }

    async Task CheckMeetingSchedule()
    {
        if (demo || ending || quickStarting || settingsOpen || meetingBusy || meetingConfirmOpen || switching || !settings.Schedule.Enabled) return;
        try
        {
            scheduleLedger ??= new MeetingScheduleLedger();
            var due = settings.Schedule.Due(DateTime.Now).OrderBy(item => item.MeetingAt).FirstOrDefault(item => !scheduleLedger.Contains(item));
            if (due.Key == null) return;
            if (!MeetingControls.MeetingOpen())
            {
                notice = L.T("Automatyczny start oczekuje: otwórz konferencję Zoom jako gospodarz."); RefreshState(); return;
            }
            // Persist before any side effects. An error or restart must not
            // repeatedly switch the camera and microphone on for this occurrence.
            if (!scheduleLedger.Claim(due) || meetingActive) return;
            await ChangeMeetingMode(automatic: true);
        }
        catch (Exception e) { notice = L.T("Nie udało się obsłużyć harmonogramu: ") + e.Message; RefreshState(); }
    }

    async Task ChangeMeetingMode(bool automatic = false)
    {
        if (meetingBusy || meetingConfirmOpen || quickStarting || settingsOpen || ending) return;
        bool activate = automatic || !meetingActive;
        if (automatic && meetingActive) return;
        if (!automatic)
        {
        using var confirm = new Form { Text = L.T(activate ? "ZACZNIJ SPOTKANIE" : "TRWA SPOTKANIE"), Icon = Theme.Icon(), ClientSize = new(430, 180), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Theme.Bg, ForeColor = Theme.Text, TopMost = this.TopMost };
        confirm.Controls.Add(Theme.Label(L.T(activate ? "Zaczynamy spotkanie?" : "Czy to koniec spotkania?"), 24, 28, 382, 64, 15, Theme.Text, FontStyle.Bold));
        var yes = Theme.Button(L.T("Tak"), 211, 121, 90, 33); yes.DialogResult = DialogResult.Yes; confirm.Controls.Add(yes);
        var no = Theme.Button(L.T("Nie"), 314, 121, 90, 33); no.DialogResult = DialogResult.No; confirm.Controls.Add(no); confirm.AcceptButton = no; confirm.CancelButton = no;
        meetingConfirmOpen = true;
        try { if (confirm.ShowDialog(this) != DialogResult.Yes) return; }
        finally { meetingConfirmOpen = false; }
        }
        meetingBusy = true; options.Enabled = false;
        notice = L.T("Sprawdzanie połączenia z Zoom") + "…"; RefreshState();
        checklist?.Dispose();
        var window = checklist = new MeetingProgress(activate, this, messages: settings.Messages);
        window.RetryRequested += async (_, _) =>
        {
            if (window != checklist || activate == meetingActive || !MeetingControls.MeetingOpen()) return;
            // Repeat the same operation with the normal manual confirmation. Earlier
            // steps may have been rolled back, so re-check them against Zoom.
            await ChangeMeetingMode();
        };
        stepsButton.ForeColor = Theme.Purple;
        window.Show();
        var timings = new List<string>();
        string? chatWarning = null;
        async Task Announce()
        {
            if (!settings.Messages.Enabled(activate)) return;
            string stage = L.T(activate ? MeetingMessages.StartStep : MeetingMessages.StopStep);
            window.Report(stage); notice = stage + "…"; RefreshState();
            if (activate && openingAttempted)
            {
                if (openingConfirmed) return;
                chatWarning = L.T("Sprawdź wysyłkę w czacie Zoom.");
            }
            else
            {
                // The worker flushes the marker just before invoking Send. Never
                // submit another opening on retry if delivery was ambiguous.
                bool submitted = false, sent = false;
                try
                {
                    await MeetingWorker.Run(activate ? "chat-start" : "chat-end",
                        line =>
                        {
                            if (line == "@sending") submitted = true;
                            if (line == "@sent") sent = true;
                        }, meetingCancellation.Token, TimeSpan.FromSeconds(45), timing: line => timings.Add(line));
                    if (activate) openingConfirmed = true;
                    return;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception e)
                {
                    if (sent)
                    {
                        if (activate) openingConfirmed = true;
                        chatWarning = L.T("Zoom nie wyświetlił jednocześnie obu paneli. Otwórz Uczestników i Narzędzia prowadzącego.");
                        return;
                    }
                    chatWarning = submitted ? L.T("Sprawdź wysyłkę w czacie Zoom.") :
                        e.Message == L.T("W czacie jest już szkic. Nie zmieniono go.") ? e.Message :
                        L.T("Sprawdź czat Zoom i odbiorcę „Wszyscy”.");
                }
                finally { if (activate && (submitted || openingConfirmed)) openingAttempted = true; }
            }
            window.MessageWarning();
        }
        try
        {
            if (activate) await Announce();
            var progress = new Progress<string>(text =>
            {
                if (ending || !meetingBusy || window != checklist) return;
                window.Report(text);
                notice = text + "…"; RefreshState();
            });
            await MeetingWorker.Run(activate ? "start" : "stop", text => ((IProgress<string>)progress).Report(text), meetingCancellation.Token, timing: line => timings.Add(line));
            meetingActive = activate;
            if (!activate)
            {
                openingAttempted = openingConfirmed = false;
                await Announce();
            }
            window.Finish(true);
            stepsButton.ForeColor = chatWarning == null ? Theme.Muted : Color.FromArgb(255, 202, 112);
            notice = chatWarning ?? L.T(activate ? "Zebranie rozpoczęte." : "Tryb gotowości: kamera wyłączona, audio odłączone.");
        }
        catch (OperationCanceledException) { window.Dispose(); return; }
        catch (Exception e)
        {
            window.Finish(false);
            stepsButton.ForeColor = Color.FromArgb(255, 135, 140);
            notice = L.T("Nie udało się potwierdzić ustawień zebrania: ") + e.Message;
            return;
        }
        finally
        {
            try { if (timings.Count > 0) File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "czas-spotkania.txt"), timings); } catch { }
            meetingBusy = false; if (!ending) { options.Enabled = true; RefreshState(); }
        }
        await Task.Delay(1500);
        if (!window.IsDisposed) window.HideAfterSuccess();
    }
    void RegisterShortcut()
    {
        Native.UnregisterHotKey(Handle, 1); hotkeyRegistered = false;
        if (settings.HotkeyKey == 0) return;
        hotkeyRegistered = Native.RegisterHotKey(Handle, 1, settings.HotkeyModifiers | 0x4000, settings.HotkeyKey);
        if (!hotkeyRegistered) notice = L.T("Wybrany skrót jest zajęty. W ustawieniach wybierz inną kombinację.");
    }
    internal void BeginQuickStart()
    {
        quickStarting = true;
        options.Enabled = library.Enabled = zoom.Enabled = meeting.Enabled = false;
        StartupWindows.PlacePanel(this, planned: true);
    }
    internal void CompleteQuickStart(bool succeeded)
    {
        if (ending || IsDisposed) return;
        quickStarting = false;
        options.Enabled = library.Enabled = zoom.Enabled = true;
        if (succeeded) { startupChoicePending = true; notice = null; }
        RefreshState();
        // Run after the progress window has closed and its foreground handoff has settled.
        BeginInvoke(() => { if (!ending && !IsDisposed) StartupWindows.PlacePanel(this); });
    }
    protected override void WndProc(ref Message m)
    {
        if (Native.StartupStartedMessage != 0 && m.Msg == Native.StartupStartedMessage)
        { BeginQuickStart(); return; }
        if (Native.StartupReadyMessage != 0 && m.Msg == Native.StartupReadyMessage)
        { CompleteQuickStart(m.WParam != -1); return; }
        if (m.Msg == 0x0021)
        {
            var point = PointToClient(Cursor.Position);
            if (library != null && zoom != null && (library.Bounds.Contains(point) || zoom.Bounds.Contains(point)))
            { m.Result = 3; return; }
        }
        if (m.Msg == 0x0312 && m.WParam == 1)
        { if (quickStarting) return; startupChoicePending = false; _ = Switch(Rules.DuringSharing(Rules.Toggle(pending ?? controller.Selected, controller.VisibleSource()), controller.ZoomLocked)); return; }
        base.WndProc(ref m);
    }
    void CreateDemoWindows()
    {
        var screen = Screen.AllScreens.FirstOrDefault(s => !s.Primary);
        if (screen == null) return;
        foreach (Source source in new[] { Source.Library, Source.Zoom })
        {
            var f = new Form { Text = source == Source.Library ? "Demo · JW Library" : "Demo · Zoom", BackColor = source == Source.Library ? Color.FromArgb(25, 18, 46) : Color.FromArgb(13, 43, 51), FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Bounds = screen.Bounds };
            f.Controls.Add(new Label { Text = (source == Source.Library ? "JW Library" : "Zoom") + "\n" + L.T("Okno testowe"), Font = Theme.Font(52, FontStyle.Bold), ForeColor = Theme.Text, TextAlign = ContentAlignment.MiddleCenter, Dock = DockStyle.Fill });
            demoWindows.Add(f); f.Show();
        }
        Activate();
    }
}

internal sealed class SettingsForm : Form
{
    static readonly Color Page = Color.White, WindowBackground = Color.FromArgb(242, 245, 249), Ink = Color.FromArgb(27, 38, 57), SecondaryInk = Color.FromArgb(75, 91, 112), Edge = Color.FromArgb(196, 207, 221), Blue = Color.FromArgb(36, 88, 207);
    public Settings Result { get; private set; }
    readonly ComboBox monitors;
    readonly ComboBox languages;
    readonly CheckBox fade, minimize, hideHints, panelTopmost;
    readonly CheckBox quickStart = null!;
    readonly CheckBox meetingControl = null!;
    readonly TextBox meetingId = null!, passcode = null!;
    readonly TabControl tabs = null!;
    readonly TabPage startTab = null!;
    readonly TabPage meetingsTab = null!;
    readonly MeetingScheduleEditor scheduleEditor = null!;
    readonly MeetingMessagesEditor messagesEditor = null!;
    readonly TabPage messagesTab = null!;
    readonly Label startValidation = null!;
    readonly TrackBar duration;
    readonly TextBox keyBox;
    readonly Label validation;
    uint key, modifiers;
    public SettingsForm(Settings value)
    {
        Result = value; key = value.HotkeyKey; modifiers = value.HotkeyModifiers;
        Text = L.T("Ustawienia programu"); Icon = Theme.Icon(); ClientSize = new(508, 670);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent; BackColor = Theme.Bg; ForeColor = Theme.Text; Font = Theme.Font(10); AutoScaleMode = AutoScaleMode.Dpi;
        var displayHeading = Theme.Label(L.T("Ekran prezentacji"), 24, 21, 420, 36, 15, Theme.Text, FontStyle.Bold);
        displayHeading.AutoSize = true; Controls.Add(displayHeading);
        monitors = new ComboBox { Location = new(25, 59), Size = new(433, 30), DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Font(10) };
        monitors.Items.Add(new MonitorOption("", L.T("Automatycznie — pierwszy dodatkowy monitor")));
        foreach (var screen in Screen.AllScreens.Where(s => !s.Primary)) monitors.Items.Add(new MonitorOption(screen.DeviceName, $"{screen.DeviceName.Replace("\\\\.\\", "")} · {screen.Bounds.Width} × {screen.Bounds.Height}"));
        monitors.SelectedIndex = 0;
        for (int i = 1; i < monitors.Items.Count; i++) if (monitors.Items[i] is MonitorOption option && option.Id == value.Monitor) monitors.SelectedIndex = i;
        Controls.Add(monitors);
        Controls.Add(Theme.Label(L.T("Oba dodatkowe okna umieść na tym samym monitorze."), 25, 98, 435, 33, 9, Theme.Muted));
        fade = Check(L.T("Płynne przejście przez czerń"), 143, value.Fade);
        duration = new TrackBar { Location = new(21, 178), Size = new(329, 45), Minimum = 180, Maximum = 1000, TickFrequency = 100, Value = Math.Clamp(value.Duration, 180, 1000), SmallChange = 20, LargeChange = 100 };
        var timeLabel = Theme.Label($"{duration.Value} ms", 365, 185, 95, 25, 10, Theme.Muted);
        duration.ValueChanged += (_, _) => timeLabel.Text = $"{duration.Value} ms";
        fade.CheckedChanged += (_, _) => duration.Enabled = fade.Checked; duration.Enabled = fade.Checked;
        Controls.Add(duration); Controls.Add(timeLabel);
        hideHints = Check(L.T("Ukryj oznaczenia monitora przy wyborze w Zoom"), 237, value.HideZoomSelectionHints);
        minimize = Check(L.T("Po wyborze minimalizuj panel na pasek zadań"), 273, value.MinimizePanel);
        panelTopmost = Check(L.T("Zawsze na wierzchu"), 309, value.PanelTopmost);
        Controls.Add(Theme.Label(L.T("Twój skrót do przełączania"), 25, 318, 420, 26, 11, Theme.Text, FontStyle.Bold));
        validation = Theme.Label(L.T("Kliknij pole i naciśnij kombinację z Ctrl, Alt lub Shift."), 25, 392, 435, 34, 9, Theme.Muted); Controls.Add(validation);
        keyBox = new TextBox { Location = new(25, 352), Size = new(327, 30), ReadOnly = true, BackColor = Theme.Surface, ForeColor = Theme.Text, Font = Theme.Font(11), Text = Theme.Hotkey(modifiers, key), AccessibleName = L.T("Naciśnij własny skrót klawiaturowy") };
        keyBox.KeyDown += (_, e) =>
        {
            e.SuppressKeyPress = true;
            if (e.KeyCode is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin) return;
            uint mod = (e.Control ? 2u : 0) | (e.Alt ? 1u : 0) | (e.Shift ? 4u : 0);
            if (!Rules.IsValidHotkey(mod, (uint)e.KeyCode)) { validation.Text = L.T("Dodaj Ctrl, Alt lub Shift do wybranego klawisza."); return; }
            key = (uint)e.KeyCode; modifiers = mod; keyBox.Text = Theme.Hotkey(modifiers, key); validation.Text = "";
        };
        Controls.Add(keyBox);
        var clear = Theme.Button(L.T("Wyczyść"), 365, 350, 93, 31); Controls.Add(clear);
        clear.Click += (_, _) => { key = modifiers = 0; keyBox.Text = Theme.Hotkey(0, 0); validation.Text = ""; };
        var cancel = Theme.Button(L.T("Anuluj"), 244, 444, 100, 32); cancel.DialogResult = DialogResult.Cancel; Controls.Add(cancel); CancelButton = cancel;
        var save = Theme.Button(L.T("Zapisz"), 357, 444, 101, 32); save.BackColor = Color.FromArgb(63, 52, 99); Controls.Add(save);
        save.Click += (_, _) =>
        {
            if (!scheduleEditor.ValidateSchedule()) { tabs.SelectedTab = meetingsTab; return; }
            if (!messagesEditor.ValidateMessages()) { tabs.SelectedTab = messagesTab; return; }
            if (quickStart.Checked && !QuickStart.ValidId(meetingId.Text))
            {
                tabs.SelectedTab = startTab; startValidation.Text = L.T("Wpisz poprawne ID spotkania: od 9 do 11 cyfr."); meetingId.Focus(); return;
            }
            if (key != 0)
            {
                if (!Native.RegisterHotKey(Handle, 2, modifiers | 0x4000, key)) { validation.Text = L.T("Ten skrót jest już zajęty. Wybierz inną kombinację."); return; }
                Native.UnregisterHotKey(Handle, 2);
            }
            string protectedCode;
            try { protectedCode = QuickStart.Protect(passcode.Text); }
            catch { tabs.SelectedTab = startTab; startValidation.Text = L.T("Nie udało się bezpiecznie zapisać kodu dostępu."); return; }
            Result = new Settings { Language = ((LanguageOption)languages!.SelectedItem!).Id, Monitor = ((MonitorOption)monitors.SelectedItem!).Id, Fade = fade.Checked, Duration = duration.Value, HideZoomSelectionHints = hideHints.Checked, MinimizePanel = minimize.Checked, PanelTopmost = panelTopmost.Checked, QuickStartEnabled = quickStart.Checked, MeetingControlEnabled = meetingControl.Checked, MeetingId = QuickStart.NormalizeId(meetingId.Text), ProtectedMeetingPasscode = protectedCode, HotkeyKey = key, HotkeyModifiers = modifiers, Schedule = scheduleEditor.Value };
            Result.Messages = messagesEditor.Value;
            DialogResult = DialogResult.OK; Close();
        };
        foreach (Control control in Controls) { if (control.Top >= 318) control.Top += 37; control.Top += 72; }
        Controls.Add(Theme.Label(L.T("Język aplikacji"), 25, 25, 222, 29, 11, Theme.Text, FontStyle.Bold));
        languages = new ComboBox { Location = new(260, 22), Size = new(198, 29), DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Font(10), AccessibleName = "Language / Język / Язык / Kalba" };
        languages.Items.AddRange(new object[] { new LanguageOption("pl", "Polski"), new LanguageOption("en", "English"), new LanguageOption("ru", "Русский"), new LanguageOption("lt", "Lietuvių") });
        languages.SelectedIndex = value.Language == "en" ? 1 : value.Language == "ru" ? 2 : value.Language == "lt" ? 3 : 0;
        Controls.Add(languages);

        tabs = new TabControl { Location = new(12, 12), Size = new(484, 599), ItemSize = new(118, 36), SizeMode = TabSizeMode.Fixed, DrawMode = TabDrawMode.OwnerDrawFixed };
        tabs.DrawItem += (_, e) =>
        {
            bool selected = e.Index == tabs.SelectedIndex;
            using var brush = new SolidBrush(selected ? Page : WindowBackground); e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, Font, e.Bounds, selected ? Blue : SecondaryInk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (selected) { using var accent = new SolidBrush(Blue); e.Graphics.FillRectangle(accent, e.Bounds.Left + 12, e.Bounds.Bottom - 3, e.Bounds.Width - 24, 3); }
        };
        var general = new TabPage(L.T("Ogólne")) { BackColor = Theme.Bg };
        startTab = new TabPage(L.T("Start")) { BackColor = Theme.Bg };
        meetingsTab = new TabPage(L.T("Spotkania")) { BackColor = Page };
        scheduleEditor = new MeetingScheduleEditor(value.Schedule) { Dock = DockStyle.Fill };
        meetingsTab.Controls.Add(scheduleEditor);
        messagesTab = new TabPage(L.T("Wiadomości")) { BackColor = Page };
        messagesEditor = new MeetingMessagesEditor(value, () => scheduleEditor.Value.LeadMinutes) { Dock = DockStyle.Fill };
        messagesTab.Controls.Add(messagesEditor);
        var existing = Controls.Cast<Control>().Where(c => c != save && c != cancel).ToArray();
        foreach (var control in existing) general.Controls.Add(control);
        tabs.TabPages.AddRange([general, startTab, meetingsTab, messagesTab]); Controls.Add(tabs);
        cancel.Location = new(280, 625); save.Location = new(393, 625);

        quickStart = new CheckBox { Text = L.T("Szybki start"), Location = new(24, 24), Size = new(420, 30), Font = Theme.Font(12, FontStyle.Bold), ForeColor = Theme.Text, Checked = value.QuickStartEnabled };
        startTab.Controls.Add(quickStart);
        startTab.Controls.Add(Theme.Label(L.T("Skrót na pulpicie uruchomi JW Library, Zoom i MANAGER SPOTKANIA."), 24, 69, 420, 55, 10, Theme.Muted));
        startTab.Controls.Add(Theme.Label(L.T("ID głównego spotkania Zoom"), 24, 139, 420, 30, 11, Theme.Text, FontStyle.Bold));
        meetingId = new TextBox { Location = new(24, 174), Size = new(420, 30), Font = Theme.Font(11), Text = value.MeetingId, MaxLength = 32, BackColor = Theme.Surface, ForeColor = Theme.Text, AccessibleName = L.T("ID głównego spotkania Zoom") }; startTab.Controls.Add(meetingId);
        startTab.Controls.Add(Theme.Label(L.T("Kod dostępu (opcjonalnie)"), 24, 222, 420, 29, 11, Theme.Text, FontStyle.Bold));
        string code = ""; bool codeUnavailable = false;
        try { code = QuickStart.Unprotect(value.ProtectedMeetingPasscode); } catch { codeUnavailable = true; }
        passcode = new TextBox { Location = new(24, 257), Size = new(420, 30), Font = Theme.Font(11), Text = code, MaxLength = 128, UseSystemPasswordChar = true, BackColor = Theme.Surface, ForeColor = Theme.Text, AccessibleName = L.T("Kod dostępu (opcjonalnie)") }; startTab.Controls.Add(passcode);
        startTab.Controls.Add(Theme.Label(L.T("Zoom musi być zalogowany na konto gospodarza tego spotkania."), 24, 308, 420, 54, 10, Theme.Muted));
        foreach (var row in new[] { ("Bez łączenia z audio", 379), ("Kamera wyłączona", 414) })
        {
            startTab.Controls.Add(Theme.Label("✓", 24, row.Item2, 24, 28, 12, Color.FromArgb(26, 126, 78), FontStyle.Bold));
            startTab.Controls.Add(Theme.Label(L.T(row.Item1), 53, row.Item2 + 1, 391, 28, 10, Theme.Text));
        }
        meetingControl = new CheckBox { Text = L.T("Sterowanie spotkaniem"), Location = new(24, 464), Size = new(420, 30), Checked = value.MeetingControlEnabled, Font = Theme.Font(10, FontStyle.Bold) };
        startTab.Controls.Add(meetingControl);
        startValidation = Theme.Label(codeUnavailable ? L.T("Wpisz ponownie kod dostępu na tym komputerze.") : L.T("Skrót zostanie utworzony po zapisaniu ustawień."), 24, 505, 420, 43, 9, Theme.Muted); startTab.Controls.Add(startValidation);
        void UpdateStartFields()
        {
            meetingId.Enabled = passcode.Enabled = quickStart.Checked;
            meetingId.BackColor = passcode.BackColor = quickStart.Checked ? Page : Color.FromArgb(237, 241, 246);
        }
        ApplyLightColors(this);
        save.BackColor = Blue; save.ForeColor = Color.White; save.FlatAppearance.BorderColor = Blue;
        save.FlatAppearance.MouseOverBackColor = Color.FromArgb(27, 70, 177);
        save.FlatAppearance.MouseDownBackColor = Color.FromArgb(22, 57, 147);
        quickStart.CheckedChanged += (_, _) => UpdateStartFields(); UpdateStartFields();
    }
    static void ApplyLightColors(Control control)
    {
        switch (control)
        {
            case Form:
            case TabControl:
                control.BackColor = WindowBackground; control.ForeColor = Ink; break;
            case TabPage:
                control.BackColor = Page; control.ForeColor = Ink; break;
            case TextBox text:
                text.BackColor = text.ReadOnly ? Color.FromArgb(247, 249, 252) : Page;
                text.ForeColor = Ink; text.BorderStyle = BorderStyle.FixedSingle; break;
            case ComboBox combo:
                combo.BackColor = Page; combo.ForeColor = Ink; break;
            case Button button:
                button.BackColor = Page; button.ForeColor = Ink;
                button.FlatAppearance.BorderColor = Edge;
                button.FlatAppearance.MouseOverBackColor = Color.FromArgb(234, 240, 249);
                button.FlatAppearance.MouseDownBackColor = Color.FromArgb(222, 231, 245); break;
            case Label label:
                if (label.ForeColor == Theme.Muted) label.ForeColor = SecondaryInk;
                else if (label.ForeColor == Theme.Text) label.ForeColor = Ink;
                label.BackColor = Color.Transparent; break;
            case CheckBox:
                control.BackColor = Page; control.ForeColor = Ink; break;
            case TrackBar:
                control.BackColor = Page; control.ForeColor = SecondaryInk; break;
        }
        foreach (Control child in control.Controls) ApplyLightColors(child);
    }
    internal void ShowMeetingsTab() => tabs.SelectedTab = meetingsTab;
    internal void ShowMessagesTab() => tabs.SelectedTab = messagesTab;
    CheckBox Check(string text, int y, bool value)
    {
        var check = new CheckBox { Text = text, Location = new(25, y), Size = new(435, 29), Checked = value, ForeColor = Theme.Text, Font = Theme.Font(10) }; Controls.Add(check); return check;
    }
    sealed record MonitorOption(string Id, string Name) { public override string ToString() => Name; }
    sealed record LanguageOption(string Id, string Name) { public override string ToString() => Name; }
}
