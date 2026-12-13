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

internal sealed class SettingsButton : Button
{
    public SettingsButton()
    {
        FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
        BackColor = Theme.Bg; ForeColor = Theme.Muted;
        FlatAppearance.MouseOverBackColor = Theme.Surface;
        FlatAppearance.MouseDownBackColor = Color.FromArgb(37, 45, 61);
        Cursor = Cursors.Hand; AccessibleName = L.T("Ustawienia");
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = Width / 2f, cy = Height / 2f, radius = Math.Min(Width, Height) * 0.27f;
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

internal sealed class MainForm : Form
{
    Settings settings = Settings.Load();
    readonly bool demo;
    readonly LayerController controller;
    readonly SelectionHints selectionHints = new();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 250 };
    readonly SourceButton library, zoom;
    readonly SettingsButton options;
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
        Text = demo ? L.T("Przełącznik Zoom — podgląd testowy") : L.T("Przełącznik Zoom");
        Icon = Theme.Icon(); BackColor = Theme.Bg; ForeColor = Theme.Text;
        Font = Theme.Font(10); AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new(488, 424); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.Manual;
        var work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1200, 800);
        Location = new(work.Left + Math.Max(0, (work.Width - Width) / 2), work.Top + Math.Max(0, (work.Height - Height) / 2));
        Controls.Add(Theme.Label(L.T("PRZEŁĄCZNIK ZOOM"), 26, 22, 390, 23, 9, Theme.Muted, FontStyle.Bold));
        options = new SettingsButton { Location = new(422, 13), Size = new(40, 40), TabIndex = 0 };
        Controls.Add(options); tooltips.SetToolTip(options, L.T("Ustawienia"));
        options.Click += (_, _) => OpenSettings();
        Controls.Add(Theme.Label(L.T("Co pokazać?"), 24, 52, 430, 47, 25, Theme.Text, FontStyle.Bold));
        monitorLabel = Theme.Label(L.T("Wyszukuję drugi monitor…"), 32, 104, 429, 24, 10, Theme.Muted); Controls.Add(monitorLabel);
        library = new("JW Library", L.T("Materiały i multimedia"), Theme.Purple, new(26, 144, 210, 135));
        zoom = new("Zoom", L.T("Obraz ze spotkania"), Theme.ZoomBlue, new(252, 144, 210, 135));
        Controls.Add(library); Controls.Add(zoom);
        library.Click += async (_, _) => await Choose(Source.Library);
        zoom.Click += async (_, _) => await Choose(Source.Zoom);
        state = Theme.Label(L.T("Wybierz okno, które ma być na wierzchu"), 26, 298, 436, 24, 10, Theme.Text, FontStyle.Bold); Controls.Add(state);
        hint = Theme.Label("", 26, 328, 436, 45, 9, Theme.Muted); Controls.Add(hint);
        shortcut = Theme.Label("", 26, 381, 436, 25, 9, Theme.Muted); Controls.Add(shortcut);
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
        };
        timer.Tick += (_, _) => { if (!switching) RefreshState(); };
        FormClosing += (_, e) =>
        {
            ending = true; timer.Stop(); foreach (nint h in hooks) Native.UnhookWinEvent(h); hooks.Clear();
            Native.UnregisterHotKey(Handle, 1); controller.Dispose(); selectionHints.Dispose(); tooltips.Dispose();
            foreach (var window in demoWindows) window.Close();
        };
    }

    void RefreshState()
    {
        if (refreshing || ending) return;
        refreshing = true;
        try
        {
            controller.Scan(settings); controller.Guard();
            if (!demo) selectionHints.Update(controller.Screen, settings.HideZoomSelectionHints);
            monitorLabel.Text = controller.Screen is Screen s ? $"{(demo ? L.T("TRYB TESTOWY  ·  ") : "")}{s.DeviceName.Replace("\\\\.\\", "")}  ·  {s.Bounds.Width} × {s.Bounds.Height}" : L.T("Drugi monitor nie jest dostępny");
            library.Chosen = controller.Selected == Source.Library; zoom.Chosen = controller.Selected == Source.Zoom;
            zoom.Enabled = !controller.ZoomLocked;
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
        }
        catch (Exception e) { notice = L.T("Nie udało się odczytać okien: ") + e.Message; hint.Text = notice; }
        finally { refreshing = false; }
    }

    async Task Choose(Source source)
    {
        if (controller.ZoomLocked && source == Source.Library) return;
        if (!switching && controller.Selected == source)
        {
            pending = null; controller.Release(); notice = null; RefreshState();
            return;
        }
        await Switch(source);
    }

    async Task Switch(Source source)
    {
        if (switching) { pending = source; return; }
        controller.Scan(settings);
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
        Native.UnregisterHotKey(Handle, 1); hotkeyRegistered = false;
        using var dialog = new SettingsForm(settings);
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            if (settings.Monitor != dialog.Result.Monitor) controller.Release();
            settings = dialog.Result;
            L.Set(settings.Language); L.Refresh(this);
            tooltips.SetToolTip(options, L.T("Ustawienia"));
            library.AccessibleName = L.T("Pokaż ") + library.Caption;
            zoom.AccessibleName = L.T("Pokaż ") + zoom.Caption;
            try { settings.Save(); notice = null; }
            catch (Exception e) { notice = L.T("Nie udało się zapisać ustawień obok EXE: ") + e.Message; }
        }
        RegisterShortcut(); RefreshState();
    }
    void RegisterShortcut()
    {
        Native.UnregisterHotKey(Handle, 1); hotkeyRegistered = false;
        if (settings.HotkeyKey == 0) return;
        hotkeyRegistered = Native.RegisterHotKey(Handle, 1, settings.HotkeyModifiers | 0x4000, settings.HotkeyKey);
        if (!hotkeyRegistered) notice = L.T("Wybrany skrót jest zajęty. W ustawieniach wybierz inną kombinację.");
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0x0312 && m.WParam == 1)
        { _ = Switch(Rules.DuringSharing(Rules.Toggle(pending ?? controller.Selected, controller.VisibleSource()), controller.ZoomLocked)); return; }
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
    public Settings Result { get; private set; }
    readonly ComboBox monitors;
    readonly ComboBox languages;
    readonly CheckBox fade, minimize, hideHints;
    readonly TrackBar duration;
    readonly TextBox keyBox;
    readonly Label validation;
    uint key, modifiers;
    public SettingsForm(Settings value)
    {
        Result = value; key = value.HotkeyKey; modifiers = value.HotkeyModifiers;
        Text = L.T("Ustawienia przełącznika"); Icon = Theme.Icon(); ClientSize = new(484, 566);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent; BackColor = Theme.Bg; ForeColor = Theme.Text; Font = Theme.Font(10); AutoScaleMode = AutoScaleMode.Dpi;
        Controls.Add(Theme.Label(L.T("Ekran prezentacji"), 24, 21, 420, 26, 15, Theme.Text, FontStyle.Bold));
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
            if (key != 0)
            {
                if (!Native.RegisterHotKey(Handle, 2, modifiers | 0x4000, key)) { validation.Text = L.T("Ten skrót jest już zajęty. Wybierz inną kombinację."); return; }
                Native.UnregisterHotKey(Handle, 2);
            }
            Result = new Settings { Language = ((LanguageOption)languages!.SelectedItem!).Id, Monitor = ((MonitorOption)monitors.SelectedItem!).Id, Fade = fade.Checked, Duration = duration.Value, HideZoomSelectionHints = hideHints.Checked, MinimizePanel = minimize.Checked, HotkeyKey = key, HotkeyModifiers = modifiers };
            DialogResult = DialogResult.OK; Close();
        };
        foreach (Control control in Controls) control.Top += 72;
        Controls.Add(Theme.Label(L.T("Język aplikacji"), 25, 25, 222, 29, 11, Theme.Text, FontStyle.Bold));
        languages = new ComboBox { Location = new(260, 22), Size = new(198, 29), DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Font(10), AccessibleName = "Language / Język / Язык / Kalba" };
        languages.Items.AddRange(new object[] { new LanguageOption("pl", "Polski"), new LanguageOption("en", "English"), new LanguageOption("ru", "Русский"), new LanguageOption("lt", "Lietuvių") });
        languages.SelectedIndex = value.Language == "en" ? 1 : value.Language == "ru" ? 2 : value.Language == "lt" ? 3 : 0;
        Controls.Add(languages);
    }
    CheckBox Check(string text, int y, bool value)
    {
        var check = new CheckBox { Text = text, Location = new(25, y), Size = new(435, 29), Checked = value, ForeColor = Theme.Text, Font = Theme.Font(10) }; Controls.Add(check); return check;
    }
    sealed record MonitorOption(string Id, string Name) { public override string ToString() => Name; }
    sealed record LanguageOption(string Id, string Name) { public override string ToString() => Name; }
}
