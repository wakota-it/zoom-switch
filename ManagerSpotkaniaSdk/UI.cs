using System.Drawing.Drawing2D;

namespace Ekran;

internal static class Theme
{
    public static readonly Color Bg = Color.FromArgb(17, 21, 30), Surface = Color.FromArgb(27, 33, 45), Text = Color.FromArgb(242, 244, 250), Muted = Color.FromArgb(158, 169, 188), Purple = Color.FromArgb(185, 164, 255), Cyan = Color.FromArgb(108, 217, 224);
    public static readonly Color ZoomBlue = Color.FromArgb(11, 92, 255), ZoomText = Color.FromArgb(98, 156, 255), Spotlight = Color.FromArgb(86, 220, 158);
    public static Font Font(float size, FontStyle style = FontStyle.Regular) => new("Segoe UI", size, style);
    public static Label Label(string text, int x, int y, int w, int h, float size = 10, Color? color = null, FontStyle style = FontStyle.Regular) => new() { Text = text, Location = new(x, y), Size = new(w, h), Font = Font(size, style), ForeColor = color ?? Text, BackColor = Color.Transparent };
    public static Button Button(string text, int x, int y, int w, int h)
    {
        var b = new Button { Text = text, Location = new(x, y), Size = new(w, h), FlatStyle = FlatStyle.Flat, BackColor = Surface, ForeColor = Text, Font = Font(10), Cursor = Cursors.Hand };
        b.FlatAppearance.BorderColor = Color.FromArgb(57, 68, 87); return b;
    }
    // Zoom-style share icon: rounded screen outline with an upward arrow.
    public static Bitmap ShareIcon(int size, Color color)
    {
        var bitmap = new Bitmap(size, size);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = SmoothingMode.AntiAlias; g.ScaleTransform(size / 20f, size / 20f);
        using var pen = new Pen(color, 1.7f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        using var frame = new GraphicsPath();
        frame.AddArc(1.5f, 3, 5, 5, 180, 90); frame.AddArc(13.5f, 3, 5, 5, 270, 90);
        frame.AddArc(13.5f, 12, 5, 5, 0, 90); frame.AddArc(1.5f, 12, 5, 5, 90, 90); frame.CloseFigure();
        g.DrawPath(pen, frame);
        g.DrawLine(pen, 10, 14, 10, 6.5f);
        g.DrawLines(pen, new PointF[] { new(7, 9.5f), new(10, 6.5f), new(13, 9.5f) });
        return bitmap;
    }
    // The JW + Zoom icon of the quick-start shortcut, so the program, its window and the shortcut look alike.
    public static Icon Icon()
    {
        using var stream = typeof(Theme).Assembly.GetManifestResourceStream("Ekran.Assets.QuickStart.ico")!;
        return new Icon(stream);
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
    // A spinner while this tile is being brought to the presentation monitor.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool Loading { get; set { field = value; spinner.Enabled = value; Invalidate(); } }
    readonly System.Windows.Forms.Timer spinner = new() { Interval = 40 };
    int spin;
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
        spinner.Tick += (_, _) => { spin = (spin + 30) % 360; Invalidate(); };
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
        if (Loading) { using var arc = new Pen(Accent, 3f) { StartCap = LineCap.Round, EndCap = LineCap.Round }; g.DrawArc(arc, Width - 40, 18, 22, 22, spin, 270); }
        else if (Chosen) { g.FillEllipse(accent, Width - 32, 24, 9, 9); }
        TextRenderer.DrawText(g, Caption, captionFont, new Rectangle(19, 62, Width - 34, 30), Enabled ? Theme.Text : Theme.Muted, TextFormatFlags.Left);
        TextRenderer.DrawText(g, L.T(Detail), detailFont, new Rectangle(20, 96, Width - 30, 25), Theme.Muted, TextFormatFlags.Left);
        if (Focused) { using var focus = new Pen(Accent) { DashStyle = DashStyle.Dot }; g.DrawRectangle(focus, 8, 8, Width - 17, Height - 17); }
    }
    protected override void Dispose(bool disposing) { if (disposing) { spinner.Dispose(); captionFont.Dispose(); detailFont.Dispose(); appImage.Dispose(); } base.Dispose(disposing); }
}

internal sealed class HeaderButton : Button
{
    readonly bool checklist, windows, mirror, spotlight;
    // Spotlight button only: my video is spotlighted for everyone.
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool Lit { get; set { field = value; ForeColor = value ? Theme.Spotlight : Theme.Muted; Invalidate(); } }
    internal HeaderButton(bool checklist = false, bool windows = false, bool mirror = false, bool spotlight = false)
    {
        this.checklist = checklist; this.windows = windows; this.mirror = mirror; this.spotlight = spotlight;
        FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
        BackColor = Theme.Bg; ForeColor = Theme.Muted;
        FlatAppearance.MouseOverBackColor = Theme.Surface;
        FlatAppearance.MouseDownBackColor = Color.FromArgb(37, 45, 61);
        Cursor = Cursors.Hand; AccessibleName = L.T(mirror ? "Pokaż okno" : windows ? "Ustaw okna" : checklist ? "Lista kroków spotkania" : "Ustawienia");
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
        float cx = Width / 2f, cy = Height / 2f, radius = Math.Min(Width, Height) * 0.27f;
        if (spotlight)
        {
            // A person under a beam of light, green while the spotlight is on.
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(radius / 8f, radius / 8f);
            using var solid = new SolidBrush(ForeColor);
            using var beam = new SolidBrush(Color.FromArgb(Lit ? 80 : 35, ForeColor));
            g.FillPolygon(solid, new PointF[] { new(-5, -14), new(5, -14), new(3, -10), new(-3, -10) }); // lamp
            g.FillPolygon(beam, new PointF[] { new(-3, -10), new(3, -10), new(13, 14), new(-13, 14) });
            g.FillEllipse(solid, -3.5f, -1, 7, 7); // person
            g.FillPie(solid, -7, 7, 14, 14, 180, 180);
            return;
        }
        if (mirror)
        {
            // A window with an arrow pointing to the presentation screen.
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(radius / 11f, radius / 11f);
            using var pen = new Pen(ForeColor, 2f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawRectangle(pen, -12, -9, 18, 14); g.DrawLine(pen, -12, -5, 6, -5);
            g.DrawLine(pen, 2, 10, 12, 0); g.DrawLines(pen, new PointF[] { new(6, 0), new(12, 0), new(12, 6) });
            return;
        }
        if (windows)
        {
            // Two monitors: the presentation screen behind the main one.
            g.TranslateTransform(cx, cy);
            g.ScaleTransform(radius / 11f, radius / 11f);
            using var pen = new Pen(ForeColor, 2f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };
            g.DrawLines(pen, new PointF[] { new(-4, -6), new(-4, -11), new(12, -11), new(12, 1), new(7, 1) });
            g.DrawRectangle(pen, -12, -5, 17, 12);
            g.DrawLine(pen, -6, 11, -1, 11); g.DrawLine(pen, -3.5f, 7, -3.5f, 11);
            return;
        }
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

// Replaces the JW Library and Zoom tiles while a window is shown on the presentation monitor.
internal sealed class MirrorTile : Button
{
    readonly Font captionFont = Theme.Font(13, FontStyle.Bold), detailFont = Theme.Font(10);
    internal MirrorTile(Rectangle bounds) { Bounds = bounds; FlatStyle = FlatStyle.Flat; Cursor = Cursors.Hand; Visible = false; }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias; g.Clear(Theme.Bg);
        using var path = new GraphicsPath(); path.AddRoundedRectangle(new RectangleF(1, 1, Width - 2, Height - 2), new SizeF(18, 18));
        using var fill = new SolidBrush(Color.FromArgb(18, 48, 52)); using var border = new Pen(Theme.Cyan, 2);
        g.FillPath(fill, path); g.DrawPath(border, path);
        using var dot = new SolidBrush(Theme.Cyan); g.FillEllipse(dot, Width - 32, 24, 9, 9);
        TextRenderer.DrawText(g, Text, captionFont, new Rectangle(22, 24, Width - 64, 34), Theme.Text, TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
        TextRenderer.DrawText(g, L.T("Pokazuję to okno na monitorze prezentacji."), detailFont, new Rectangle(22, 60, Width - 40, 24), Theme.Muted, TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
        TextRenderer.DrawText(g, L.T("Zakończ udostępnianie"), captionFont, new Rectangle(22, 92, Width - 40, 30), Color.FromArgb(255, 107, 107), TextFormatFlags.Left);
    }
    protected override void Dispose(bool disposing) { if (disposing) { captionFont.Dispose(); detailFont.Dispose(); } base.Dispose(disposing); }
}

internal sealed class MeetingButton : Button
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool Active { get; set; }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool Danger { get; set; }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Image? Glyph { get; set; }
    public MeetingButton()
    {
        Text = L.T("ZACZNIJ SPOTKANIE"); FlatStyle = FlatStyle.Flat; FlatAppearance.BorderSize = 0;
        Font = Theme.Font(10, FontStyle.Bold); BackColor = Theme.Bg; Cursor = Cursors.Hand;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }
    Font? twoLines;
    // A two-line label uses a slightly smaller font so both lines fit inside the rounded border.
    protected override void OnFontChanged(EventArgs e) { twoLines?.Dispose(); twoLines = null; base.OnFontChanged(e); }
    internal Font LabelFont(string text) => text.Contains('\n') ? twoLines ??= new Font(Font.FontFamily, Font.Size - 1, Font.Style) : Font;
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics; g.Clear(Theme.Bg); g.SmoothingMode = SmoothingMode.AntiAlias;
        Color green = Danger ? Color.FromArgb(255, 107, 107) : Color.FromArgb(97, 234, 162);
        bool lit = Active || Danger;
        if (lit)
            for (int i = 0; i < 3; i++)
            {
                using var glow = new Pen(Color.FromArgb(30 + i * 22, green), 2);
                using var outline = new GraphicsPath(); outline.AddRoundedRectangle(new RectangleF(i + 1, i + 1, Width - 2 * i - 3, Height - 2 * i - 3), new SizeF(24 - 2 * i, 24 - 2 * i)); g.DrawPath(glow, outline);
            }
        using var shape = new GraphicsPath(); shape.AddRoundedRectangle(new RectangleF(4, 4, Width - 9, Height - 9), new SizeF(18, 18));
        using var fill = new SolidBrush(Danger ? Color.FromArgb(150, 28, 34) : Active ? Color.FromArgb(21, 61, 43) : Theme.Surface); g.FillPath(fill, shape);
        using var border = new Pen(lit ? green : Theme.Muted, lit ? 1.5f : 1); g.DrawPath(border, shape);
        Color color = !Enabled ? Theme.Muted : Danger ? Color.White : Active ? green : Theme.Text;
        if (Danger || Glyph is not Image glyph)
        {
            // GDI centers only single lines vertically; a two-line label is centered by its measured height.
            var font = LabelFont(Text);
            var size = TextRenderer.MeasureText(g, Text, font);
            TextRenderer.DrawText(g, Text, font, new Rectangle(0, (Height - size.Height) / 2, Width, size.Height), color, TextFormatFlags.HorizontalCenter);
            return;
        }
        // Icon and text are centered together, with a DPI-scaled gap between them.
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
        int gap = LogicalToDeviceUnits(10);
        var text = TextRenderer.MeasureText(g, Text, Font, Size.Empty, flags);
        int x = (Width - glyph.Width - gap - text.Width) / 2;
        g.DrawImage(glyph, x, (Height - glyph.Height) / 2);
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x + glyph.Width + gap, 0, text.Width + 1, Height), color, flags);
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
    readonly HeaderButton options, stepsButton, windowsButton, mirrorButton, spotlightButton;
    readonly MirrorTile mirrorTile;
    MirrorWindow? mirror;
    WindowPicker.Placement mirrorPlacement;
    readonly MeetingButton meeting;
    readonly MeetingButton sharePresentation;
    MeetingProgress? checklist;
    readonly CancellationTokenSource meetingCancellation = new();
    bool meetingActive, meetingBusy, meetingConfirmOpen;
    DateTime? meetingStartedAt;
    DateTime? boardUntil;
    CancellationTokenSource? boardCancellation;
    bool openingAttempted, openingConfirmed;
    bool startupChoicePending, wasZoomLocked, restoreZoom;
    bool quickStarting;
    bool settingsOpen;
    bool sharingBusy;
    // spotlightOn: Zoom spotlights my video now; spotlightWanted: JW brings it back after the Zoom tile took it down.
    bool spotlightOn, spotlightWanted;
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
        Text = demo ? L.T("MANAGER SPOTKANIA — podgląd testowy") + " SDK" : ZoomSdk.Title;
        Icon = Theme.Icon(); BackColor = Theme.Bg; ForeColor = Theme.Text;
        Font = Theme.Font(10); AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new(488, 491); FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        StartPosition = FormStartPosition.Manual;
        var work = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 1200, 800);
        Location = new(work.Left + Math.Max(0, (work.Width - Width) / 2), work.Top + Math.Max(0, (work.Height - Height) / 2));
        Controls.Add(Theme.Label(ZoomSdk.Title, 26, 22, 225, 23, 9, Theme.Muted, FontStyle.Bold));
        mirrorButton = new HeaderButton(mirror: true) { Location = new(284, 13), Size = new(40, 40), TabIndex = 3 };
        Controls.Add(mirrorButton); tooltips.SetToolTip(mirrorButton, mirrorButton.AccessibleName);
        mirrorButton.Click += async (_, _) => await ShowWindow();
        windowsButton = new HeaderButton(windows: true) { Location = new(330, 13), Size = new(40, 40), TabIndex = 2 };
        Controls.Add(windowsButton); tooltips.SetToolTip(windowsButton, windowsButton.AccessibleName);
        windowsButton.Click += async (_, _) => await ArrangeWindows();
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
        spotlightButton = new HeaderButton(spotlight: true) { Location = new(418, 298), Size = new(40, 40), TabIndex = 4, Visible = false, AccessibleName = L.T("Wyróżnienie mojego wideo") };
        Controls.Add(spotlightButton); tooltips.SetToolTip(spotlightButton, spotlightButton.AccessibleName);
        spotlightButton.Click += async (_, _) => await ToggleSpotlight();
        monitorLabel = Theme.Label(L.T("Wyszukuję drugi monitor…"), 32, 104, 429, 24, 10, Theme.Muted); Controls.Add(monitorLabel);
        library = new("JW Library", L.T("Materiały i multimedia"), Theme.Purple, new(26, 144, 210, 135));
        zoom = new("Zoom", L.T("Obraz ze spotkania"), Theme.ZoomBlue, new(252, 144, 210, 135));
        Controls.Add(library); Controls.Add(zoom);
        mirrorTile = new MirrorTile(new(26, 144, 436, 135)) { AccessibleName = L.T("Zakończ udostępnianie") }; Controls.Add(mirrorTile);
        mirrorTile.Click += async (_, _) => await EndMirror();
        library.Click += async (_, _) => await Choose(Source.Library);
        zoom.Click += async (_, _) => await Choose(Source.Zoom);
        state = Theme.Label(L.T("Wybierz okno, które ma być na wierzchu"), 26, 298, 384, 24, 10, Theme.Text, FontStyle.Bold); Controls.Add(state);
        hint = Theme.Label("", 26, 328, 384, 43, 9, Theme.Muted); Controls.Add(hint);
        shortcut = Theme.Label("", 26, 376, 210, 20, 9, Theme.Muted); Controls.Add(shortcut);
        countdownCaption = Theme.Label(L.T("Do spotkania"), 26, 396, 210, 15, 8, Theme.Muted); Controls.Add(countdownCaption);
        countdown = Theme.Label("", 26, 410, 210, 28, 13, Theme.Text, FontStyle.Bold); Controls.Add(countdown);
        meeting = new MeetingButton { Location = new(236, 436), Size = new(230, 42), AccessibleName = L.T("ZACZNIJ SPOTKANIE") };
        Controls.Add(meeting); meeting.Click += async (_, _) =>
        {
            if (boardUntil == null) await ChangeMeetingMode();
            else if (Ask(L.T("ODLICZANIE"), L.T("Przerwać odliczanie?")))
            {
                // The countdown keeps running behind the dialog; at 0:00 the start can no longer be aborted.
                if (boardUntil != null) boardCancellation?.Cancel();
                else { notice = L.T("Spotkanie już się rozpoczyna."); RefreshState(); }
            }
        };
        sharePresentation = new MeetingButton { Location = new(236, 372), Size = new(230, 53), Visible = false, Font = Theme.Font(10) };
        sharePresentation.Text = sharePresentation.AccessibleName = L.T("Udostępnij ekran");
        tooltips.SetToolTip(sharePresentation, L.T("Udostępnia w Zoom cały monitor prezentacji z dźwiękiem i optymalizacją wideo."));
        sharePresentation.HandleCreated += (_, _) => sharePresentation.Glyph = Theme.ShareIcon(sharePresentation.LogicalToDeviceUnits(20), Theme.Text);
        Controls.Add(sharePresentation);
        sharePresentation.Click += async (_, _) => await (sharePresentation.Danger ? StopSharing() : SharePresentation());
        winEvent = (_, _, hwnd, obj, _, _, _) =>
        {
            if (obj != 0 || ending || sharingBusy || !IsHandleCreated || refreshQueued) return;
            // Our own windows (e.g. a visible tooltip that moves on every SetToolTip) must not trigger a refresh loop.
            if (Native.GetWindowThreadProcessId(hwnd, out uint pid) != 0 && pid == Environment.ProcessId) return;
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
            // Runs after a quick start has had the chance to begin; that path checks when it completes.
            if (!demo) BeginInvoke(async () => { if (!quickStarting) await DetectMeetingState(); });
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
            Native.UnregisterHotKey(Handle, 1); Native.UnregisterHotKey(Handle, 3); controller.Dispose(); selectionHints.Dispose(); tooltips.Dispose();
            foreach (var window in demoWindows) window.Close();
            StopMirror();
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
        if (refreshing || ending || sharingBusy) return;
        refreshing = true;
        try
        {
            controller.Scan(settings);
            if (mirror != null) controller.Paused = true; // the shown window owns the presentation monitor
            if (!controller.ZoomLocked) controller.PreserveMonitorContents = false;
            // Zoom moves its second window off a shared monitor; put it back once the share ends.
            // When the share ends during a checklist the restore waits until the panel is idle.
            if (wasZoomLocked && !controller.ZoomLocked) restoreZoom = true;
            wasZoomLocked = controller.ZoomLocked;
            if (restoreZoom && !controller.ZoomLocked && !(demo || ending || quickStarting || settingsOpen || meetingBusy || meetingConfirmOpen || sharingBusy || switching))
            { restoreZoom = false; BeginInvoke(async () => await ArrangeWindows(ask: false)); }
            if (startupChoicePending && !switching && controller.Pair.Library != null && controller.Select(Source.Library)) startupChoicePending = false;
            controller.Guard();
            if (!demo) selectionHints.Update(controller.Screen, settings.HideZoomSelectionHints && !controller.PreserveMonitorContents);
            monitorLabel.Text = controller.Screen is Screen s ? $"{(demo ? L.T("TRYB TESTOWY  ·  ") : "")}{s.DeviceName.Replace("\\\\.\\", "")}  ·  {s.Bounds.Width} × {s.Bounds.Height}" : L.T("Drugi monitor nie jest dostępny");
            library.Chosen = controller.Selected == Source.Library; zoom.Chosen = controller.Selected == Source.Zoom;
            library.Visible = zoom.Visible = mirror == null; mirrorTile.Visible = mirror != null; mirrorButton.Enabled = windowsButton.Enabled = mirror == null;
            if (mirror != null && controller.Screen is Screen shown)
            {
                // Keep the mirror above other programs; Zoom's own share frame is left alone while it shares.
                bool locked = controller.ZoomLocked;
                var above = Native.Windows().Where(h => h == mirror.Handle || Native.GetWindowThreadProcessId(h, out uint owner) != 0 && owner != Environment.ProcessId && !(locked && Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase)));
                if (Rules.IsCovered(mirror.Handle, shown.Bounds, Native.Layers(above, shown.Bounds))) Native.Raise(mirror.Handle);
            }
            library.Enabled = !quickStarting;
            zoom.Enabled = !quickStarting && !controller.ZoomLocked;
            tooltips.SetToolTip(zoom, controller.ZoomLocked ? controller.ZoomLockMessage : null);
            library.Invalidate(); zoom.Invalidate();
            state.Text = mirror != null ? L.T("●  Na wierzchu: pokazywane okno") : controller.Selected != Source.None && !controller.Confirmed ? L.T("Wysuwam wybrane okno…") : controller.Selected switch { Source.Library => L.T("●  Na wierzchu: JW Library"), Source.Zoom => L.T("●  Na wierzchu: Zoom"), _ => L.T("Wybierz okno, które ma być na wierzchu") };
            state.ForeColor = mirror != null ? Theme.Cyan : controller.Selected == Source.Zoom ? Theme.ZoomText : controller.Selected == Source.Library ? Theme.Purple : Theme.Text;
            bool ready = controller.Selected != Source.None && controller.Pair.Library != null && controller.Pair.Zoom != null &&
                (controller.Message == controller.Pair.Message || controller.Message == L.T("Na wierzchu: JW Library") || controller.Message == L.T("Na wierzchu: Zoom"));
            hint.Text = notice ?? (ready ? "" : controller.Message);
            if (notice == null && controller.ZoomLocked && controller.PreserveMonitorContents)
                hint.Text = controller.SharePickerOpen ? L.T("Wybierz monitor prezentacji w oknie Zoom.") : L.T("Udostępniasz cały monitor prezentacji.");
            else if (notice == null && controller.ZoomLocked && controller.Selected == Source.Library) hint.Text = L.T("Podczas udostępniania Zoom jest zablokowany. Na ekranie prezentacji pozostaje JW Library.");
            else if (notice == null && selectionHints.HiddenCount > 0) hint.Text = L.T("Ukryto oznaczenia monitora Zoom.");
            shortcut.Visible = settings.HotkeyKey != 0;
            shortcut.Text = shortcut.Visible ? L.T("Skrót: ") + Theme.Hotkey(settings.HotkeyModifiers, settings.HotkeyKey) : "";
            if (!hotkeyRegistered && settings.HotkeyKey != 0) shortcut.Text += L.T(" (zajęty)");
            bool conferenceOpen = MeetingControls.MeetingOpen();
            if (!conferenceOpen && !meetingBusy) meetingActive = openingAttempted = openingConfirmed = spotlightOn = spotlightWanted = false;
            spotlightButton.Visible = meetingActive && !demo; spotlightButton.Enabled = !meetingBusy;
            if (spotlightButton.Lit != spotlightOn) spotlightButton.Lit = spotlightOn;
            if (checklist is { IsDisposed: false })
                checklist.EnableRetry(conferenceOpen && !quickStarting && !meetingBusy && !meetingConfirmOpen &&
                    !settingsOpen && checklist.Starting != meetingActive);
            meeting.Visible = settings.MeetingControlEnabled;
            meeting.Danger = meetingActive && !meetingBusy && boardUntil == null; meeting.Enabled = boardUntil != null && !meetingConfirmOpen || !quickStarting && !meetingBusy && conferenceOpen;
            // While Manager's own share runs, the same button turns red and stops it.
            bool ownShare = controller.ZoomLocked && controller.PreserveMonitorContents && !controller.SharePickerOpen;
            sharePresentation.Visible = !demo && !quickStarting && !meetingBusy && !switching &&
                !settingsOpen && (!controller.ZoomLocked || ownShare) && conferenceOpen && controller.Screen is { Primary: false };
            if (sharePresentation.Danger != ownShare)
            {
                sharePresentation.Danger = ownShare;
                sharePresentation.Text = sharePresentation.AccessibleName = L.T(ownShare ? "Zatrzymaj udostępnianie" : "Udostępnij ekran");
                sharePresentation.Invalidate();
                tooltips.SetToolTip(sharePresentation, ownShare ? null : L.T("Udostępnia w Zoom cały monitor prezentacji z dźwiękiem i optymalizacją wideo."));
            }
            meeting.Text = boardUntil is DateTime until ? L.T("ODLICZANIE") + " " + MeetingScheduleSettings.Countdown(DateTime.Now, until) : L.T(meetingBusy ? "Zmieniam ustawienia…" : meetingActive ? "ZAKOŃCZ SPOTKANIE" : "ZACZNIJ SPOTKANIE");
            meeting.AccessibleName = meeting.Text; meeting.Invalidate();
        }
        catch (Exception e) { notice = L.T("Nie udało się odczytać okien: ") + e.Message; hint.Text = notice; }
        finally { refreshing = false; }
    }

    async Task Choose(Source source)
    {
        if (sharingBusy || mirror != null || switching) return;
        startupChoicePending = false;
        if (controller.ZoomLocked && source == Source.Library) return;
        // An active JW tile stays selected; clicking the active Zoom tile brings JW back.
        if (!switching && controller.Selected == source)
        {
            if (source == Source.Library) return;
            source = Source.Library;
        }
        await Switch(source);
    }

    async Task SharePresentation()
    {
        if (demo || ending || quickStarting || settingsOpen || meetingBusy || meetingConfirmOpen || sharingBusy || switching) return;
        sharingBusy = true;
        options.Enabled = false;
        library.Enabled = zoom.Enabled = meeting.Enabled = sharePresentation.Visible = false;
        startupChoicePending = false;
        pending = null;
        string logPath = Path.Combine(AppContext.BaseDirectory, "czas-udostepniania.txt");
        var clock = System.Diagnostics.Stopwatch.StartNew();
        void WriteLog(string line, bool start = false)
        {
            try
            {
                var entry = $"{clock.ElapsedMilliseconds} ms: {line}{Environment.NewLine}";
                if (start) File.WriteAllText(logPath, entry);
                else File.AppendAllText(logPath, entry);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        try
        {
            WriteLog("Share requested", start: true);
            if (controller.ZoomLocked) throw new InvalidOperationException(L.T("Zoom już udostępnia ekran lub otworzył okno wyboru."));
            if (!MeetingControls.MeetingOpen() || LibraryPresentation.Display(settings) is not Screen screen)
                throw new InvalidOperationException(L.T("Otwórz spotkanie Zoom i wybierz dodatkowy monitor prezentacji."));
            controller.PreserveMonitorContents = true;
            hint.Text = notice = L.T("Udostępniam monitor prezentacji…");
            bool optionsUnconfirmed = false;
            await ZoomSdk.Run("share-presentation", screen.DeviceName, line => optionsUnconfirmed |= line == "@share-options-unconfirmed",
                meetingCancellation.Token, line => WriteLog(line));
            WriteLog("Share started");
            notice = optionsUnconfirmed ? L.T("Udostępniam monitor, ale Zoom nie potwierdził dźwięku lub optymalizacji wideo.") : null;
        }
        catch (OperationCanceledException) when (ending) { }
        catch (Exception e)
        {
            controller.PreserveMonitorContents = false;
            notice = e.Message;
            WriteLog("Share failed: " + e.GetType().Name + ": " + e.Message);
        }
        finally
        {
            sharingBusy = false;
            if (!ending) { options.Enabled = true; RefreshState(); }
        }
    }
    async Task StopSharing()
    {
        if (ending || sharingBusy) return;
        sharingBusy = true; sharePresentation.Enabled = false;
        try { await ZoomSdk.Run("stop-share", "", _ => { }, meetingCancellation.Token); }
        catch (OperationCanceledException) when (ending) { }
        catch (Exception e) { notice = e.Message; }
        finally { sharingBusy = false; sharePresentation.Enabled = true; if (!ending) RefreshState(); }
    }
    void RefreshCountdown()
    {
        if (ending) return;
        var now = DateTime.Now;
        if (settings.Schedule.MeetingTimer && meetingActive && meetingStartedAt is DateTime started)
        {
            countdown.Visible = countdownCaption.Visible = true;
            countdownCaption.Text = L.T("Spotkanie uruchomione");
            countdown.Text = MeetingScheduleSettings.Elapsed(now - started);
            tooltips.SetToolTip(countdown, started.ToString("HH:mm"));
            return;
        }
        var next = settings.Schedule.UpcomingToday(now);
        countdown.Visible = countdownCaption.Visible = next != null;
        countdownCaption.Text = L.T("Do spotkania");
        countdown.Text = next is DateTime time ? MeetingScheduleSettings.Countdown(now, time) : "";
        tooltips.SetToolTip(countdown, next?.ToString("dd.MM.yyyy HH:mm"));
    }

    // Until the switch ends the chosen tile spins and the other one is locked.
    async Task Switch(Source source)
    {
        if (switching) { pending = source; return; }
        var (tile, other) = source == Source.Zoom ? (zoom, library) : (library, zoom);
        tile.Loading = true; other.Enabled = false;
        try { await SwitchTo(source); }
        finally { tile.Loading = false; if (!ending) RefreshState(); }
    }
    async Task SwitchTo(Source source)
    {
        if (source == Source.Zoom && !demo && !controller.ZoomLocked && !StartupWindows.SecondaryZoomReady(settings))
        {
            // Zoom can move its second window (e.g. during a share): put it back full screen before raising it.
            switching = true; controller.Paused = true; notice = L.T("Ustawiam okna na monitorach…"); hint.Text = notice;
            try { await MeetingWorker.Run("arrange-zoom", _ => { }, meetingCancellation.Token, TimeSpan.FromSeconds(30)); notice = null; }
            catch (OperationCanceledException) { return; }
            catch (Exception e) { notice = e.Message; }
            finally { controller.Paused = false; switching = false; }
        }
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
        string? spotlightWarning = null;
        if (source == Source.Zoom && settings.AutoSpotlight && spotlightOn && meetingActive && !meetingBusy && !demo)
        {
            switching = true;
            try { spotlightWarning = await Spotlight(false); } finally { switching = false; }
            if (ending) return;
        }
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
        finally { switching = false; }
        if (source == Source.Library && settings.AutoSpotlight && spotlightWanted && !spotlightOn && meetingActive && !meetingBusy && controller.Selected == Source.Library)
        {
            switching = true;
            try { spotlightWarning = await Spotlight(true); } finally { switching = false; }
        }
        notice ??= spotlightWarning;
        if (ending) return;
        RefreshState();
        if (pending is Source next) { pending = null; await Switch(next); }
        else if (settings.MinimizePanel && notice == null) WindowState = FormWindowState.Minimized;
    }

    // The room sees my spotlighted camera on the Zoom tile, so that tile takes the spotlight down and JW puts it back.
    async Task<string?> Spotlight(bool on)
    {
        string? problem = null;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(meetingCancellation.Token);
        limit.CancelAfter(TimeSpan.FromSeconds(8));
        try { await ZoomSdk.Run("spotlight", on ? "1" : "0", line => { if (line is "@spotlight-failed" or "@spotlight-too-few") problem = SpotlightProblem(on, line); }, limit.Token); }
        catch (Exception e) when (e is not OperationCanceledException) { problem = SpotlightProblem(on, ""); }
        catch (OperationCanceledException) { if (ending) return null; problem = SpotlightProblem(on, ""); }
        if (problem == null) spotlightOn = on;
        return problem;
    }
    static string SpotlightProblem(bool on, string line) =>
        L.T(line == "@spotlight-too-few" ? "Zoom wyróżnia wideo dopiero przy co najmniej 3 uczestnikach." : on ? "Zoom nie wyróżnił wideo." : "Zoom nie zdjął wyróżnienia.");
    // The spotlight icon switches it at once; the tiles then follow that choice.
    async Task ToggleSpotlight()
    {
        if (switching || meetingBusy || !meetingActive || demo) return;
        switching = true; spotlightButton.Enabled = false;
        try { notice = await Spotlight(!spotlightOn); spotlightWanted = spotlightOn; }
        finally { switching = false; }
        if (!ending) RefreshState();
    }

    async Task ShowWindow()
    {
        if (mirror != null || switching || sharingBusy || quickStarting) return;
        if (controller.Screen is not Screen screen || screen.Primary) { notice = L.T("Drugi monitor nie jest dostępny"); RefreshState(); return; }
        nint picked = WindowPicker.Pick(this, screen);
        if (picked == 0) return;
        if (!WindowPicker.Pickable(picked, screen)) { notice = L.T("Tego okna nie można pokazać."); RefreshState(); return; }
        string title = Native.Title(picked);
        using (var confirm = new MirrorConfirm(picked, title.Length > 60 ? title[..60] + "…" : title) { TopMost = true, StartPosition = FormStartPosition.Manual })
        {
            confirm.Load += (_, _) => confirm.Location = MirrorRules.Above(Bounds, confirm.Size, Screen.FromControl(this).WorkingArea);
            meetingConfirmOpen = true;
            try { if (confirm.ShowDialog(this) != DialogResult.Yes || !Native.IsWindow(picked)) return; }
            finally { meetingConfirmOpen = false; }
        }
        mirrorPlacement = WindowPicker.Save(picked);
        WindowPicker.Resize(picked, settings.MirrorPageOnly);
        controller.Paused = true; notice = null; mirrorTile.Text = title;
        void Start()
        {
            mirror = new MirrorWindow(picked, screen.Bounds, settings.MirrorCursor, settings.MirrorPageOnly);
            mirror.SourceClosed += () => BeginInvoke(async () => await EndMirror());
            mirror.Show();
        }
        await Faded(screen, Start);
        Native.SetForegroundWindow(picked);
        RefreshState();
    }
    // Runs the change behind the black curtain when "Płynne przejście przez czerń" is on.
    async Task Faded(Screen screen, Action change)
    {
        if (!settings.Fade) { change(); return; }
        switching = true;
        try { using var curtain = new FadeWindow(screen.Bounds); await curtain.Animate(Math.Clamp(settings.Duration, 180, 1000), change); }
        finally { switching = false; }
    }
    // Closes the mirror and puts the window back; returns false when nothing was shown.
    bool StopMirror()
    {
        if (mirror is not MirrorWindow shown) return false;
        mirror = null; nint source = shown.Source; shown.Dispose();
        WindowPicker.Restore(source, mirrorPlacement);
        controller.Paused = false;
        return true;
    }
    async Task EndMirror()
    {
        if (mirror == null) return;
        // A window closed or a tile clicked during a fade ends the show once the curtain is gone.
        if (switching) { BeginInvoke(async () => { await Task.Delay(300); await EndMirror(); }); return; }
        if (ending || controller.Screen is not Screen screen) { StopMirror(); return; }
        await Faded(screen, () => { StopMirror(); controller.Scan(settings); if (!controller.Select(Source.Library)) notice = controller.Message; });
        if (!ending) RefreshState();
    }

    void OpenSettings()
    {
        settingsOpen = true;
        Native.UnregisterHotKey(Handle, 1); Native.UnregisterHotKey(Handle, 3); hotkeyRegistered = false;
        using var dialog = new SettingsForm(settings, allowZoomSignIn: !demo) { TopMost = true };
        ProgressWindow.Yield = true;
        DialogResult result;
        bool layoutChanged = false;
        try { result = dialog.ShowDialog(this); }
        finally { ProgressWindow.Yield = false; }
        if (result == DialogResult.OK)
        {
            if (settings.Monitor != dialog.Result.Monitor) controller.Release();
            layoutChanged = System.Text.Json.JsonSerializer.Serialize(settings.Windows) != System.Text.Json.JsonSerializer.Serialize(dialog.Result.Windows);
            settings = dialog.Result;
            ZoomOAuth.ClientId = settings.ActiveClientId;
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
        if (layoutChanged && MeetingControls.MeetingOpen()) _ = ArrangeWindows(ask: false, primary: true);
    }

    async Task CheckMeetingSchedule()
    {
        if (demo || ending || quickStarting || settingsOpen || meetingBusy || meetingConfirmOpen || sharingBusy || switching || !settings.Schedule.Enabled) return;
        try
        {
            scheduleLedger ??= new MeetingScheduleLedger();
            var due = settings.Schedule.Due(DateTime.Now).OrderBy(item => item.MeetingAt).FirstOrDefault(item => !scheduleLedger.Contains(item));
            if (due.Key == null) return;
            if (!ZoomOAuth.HasSavedSession)
            {
                notice = L.T("Połącz konto Zoom w Ustawieniach → Start."); RefreshState(); return;
            }
            if (!MeetingControls.MeetingOpen())
            {
                notice = L.T("Automatyczny start oczekuje: otwórz konferencję Zoom jako gospodarz."); RefreshState(); return;
            }
            // Persist before any side effects. An error or restart must not
            // repeatedly switch the camera and microphone on for this occurrence.
            if (!scheduleLedger.Claim(due) || meetingActive) return;
            await ChangeMeetingMode(automatic: true, board: settings.Schedule.Board && BoardTimeline.Show(DateTime.Now, due) ? due : null);
        }
        catch (Exception e) { notice = L.T("Nie udało się obsłużyć harmonogramu: ") + e.Message; RefreshState(); }
    }

    // Puts JW and the second Zoom window right on the presentation monitor, then restores the chosen tile.
    async Task ArrangeWindows(bool ask = true, bool primary = false)
    {
        if (demo || ending || quickStarting || settingsOpen || meetingBusy || meetingConfirmOpen || sharingBusy || switching || mirror != null) return;
        if (ask && !Ask(L.T("Ustaw okna"), L.T("Ponownie ustawić okna JW Library\noraz Zoom?"))) return;
        var keep = controller.Selected;
        switching = true; controller.Paused = true; windowsButton.Enabled = false;
        notice = L.T("Ustawiam okna na monitorach…"); hint.Text = notice;
        try
        {
            await MeetingWorker.Run(ask || primary ? "arrange-windows" : "arrange-zoom", _ => { }, meetingCancellation.Token, TimeSpan.FromSeconds(60));
            notice = ask || primary ? L.T("Okna ustawione.") : null;
        }
        catch (OperationCanceledException) { return; }
        catch (Exception e) { notice = ask ? e.Message : null; }
        finally { controller.Paused = false; switching = false; windowsButton.Enabled = true; if (!ending) RefreshState(); }
        // Re-apply the chosen tile directly: Switch() could minimize the panel after an automatic restore.
        if (!ending) { controller.Scan(settings); if (!controller.Select(keep == Source.Zoom ? Source.Zoom : Source.Library) && ask) notice = controller.Message; RefreshState(); }
    }

    bool Ask(string title, string question)
    {
        using var confirm = ConfirmDialog(title, question, TopMost);
        meetingConfirmOpen = true;
        try { return confirm.ShowDialog(this) == DialogResult.Yes; }
        finally { meetingConfirmOpen = false; }
    }

    bool AskStart()
    {
        using var confirm = ConfirmDialog(L.T("ZACZNIJ SPOTKANIE"), L.T("Czy rozpocząć spotkanie?"), true);
        var area = Screen.PrimaryScreen!.WorkingArea;
        confirm.StartPosition = FormStartPosition.Manual;
        confirm.Load += (_, _) => confirm.Location = new(area.Left + (area.Width - confirm.Width) / 2, area.Top + (area.Height - confirm.Height) / 2);
        meetingConfirmOpen = true;
        try { return confirm.ShowDialog() == DialogResult.Yes; }
        finally { meetingConfirmOpen = false; }
    }

    internal static Form ConfirmDialog(string title, string question, bool topMost)
    {
        var confirm = new Form { Text = title, Icon = Theme.Icon(), AutoScaleMode = AutoScaleMode.Dpi, ClientSize = new(470, 180), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = Theme.Bg, ForeColor = Theme.Text, TopMost = topMost };
        confirm.Controls.Add(Theme.Label(question, 24, 22, 422, 90, 15, Theme.Text, FontStyle.Bold));
        var yes = Theme.Button(L.T("Tak"), 251, 121, 90, 33); yes.DialogResult = DialogResult.Yes; confirm.Controls.Add(yes);
        var no = Theme.Button(L.T("Nie"), 354, 121, 90, 33); no.DialogResult = DialogResult.No; confirm.Controls.Add(no); confirm.AcceptButton = no; confirm.CancelButton = no;
        return confirm;
    }

    // board: a scheduled occurrence whose countdown board is shared first; participants are
    // locked and muted on the board's timeline and the regular start runs at the meeting time.
    async Task ChangeMeetingMode(bool automatic = false, ScheduledMeeting? board = null)
    {
        if (meetingBusy || meetingConfirmOpen || quickStarting || settingsOpen || sharingBusy || ending) return;
        if (!ZoomOAuth.HasSavedSession)
        {
            notice = L.T("Połącz konto Zoom w Ustawieniach → Start."); RefreshState(); return;
        }
        bool activate = automatic || !meetingActive;
        if (automatic && meetingActive) return;
        if (!automatic && !Ask(L.T(activate ? "ZACZNIJ SPOTKANIE" : "ZAKOŃCZ SPOTKANIE"), L.T(activate ? "Zaczynamy spotkanie?" : "Czy to koniec spotkania?"))) return;
        meetingBusy = true; options.Enabled = false;
        notice = L.T("Sprawdzanie połączenia z Zoom") + "…"; RefreshState();
        checklist?.Dispose();
        var window = checklist = new MeetingProgress(activate, this, messages: settings.Messages, board: board != null);
        window.RetryRequested += async (_, _) =>
        {
            if (window != checklist || activate == meetingActive || !MeetingControls.MeetingOpen()) return;
            // Repeat the same operation with the normal manual confirmation. Earlier
            // steps may have been rolled back, so re-check them against Zoom.
            // A countdown the host stopped continues straight away: they already chose to start.
            await ChangeMeetingMode(automatic: window.StoppedByUser);
        };
        stepsButton.ForeColor = Theme.Purple;
        // A running checklist closed by the user leaves its header button lit, so it is easy to find again.
        window.VisibleChanged += (_, _) => { if (window == checklist) stepsButton.BackColor = !window.Visible && meetingBusy ? Color.FromArgb(65, 55, 100) : Theme.Bg; };
        window.Show();
        var timings = new TimedLog();
        string? chatWarning = null, spotlightWarning = null;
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
                        chatWarning = L.T("Wiadomość wysłana. Zoom SDK zakończył połączenie z błędem.");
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
        CountdownBoard? shown = null;
        try
        {
            if (board is ScheduledMeeting due)
            {
                boardCancellation = CancellationTokenSource.CreateLinkedTokenSource(meetingCancellation.Token);
                var token = boardCancellation.Token;
                boardUntil = due.MeetingAt;
                window.Report(L.T("Plansza z odliczaniem")); notice = L.T("Plansza z odliczaniem") + "…"; RefreshState();
                shown = new CountdownBoard(settings.Messages.RenderBoard((int)Math.Ceiling((due.MeetingAt - DateTime.Now).TotalMinutes)), due.MeetingAt, LibraryPresentation.Display(settings)?.Bounds);
                shown.Show();
                try { await CountdownBoard.Share(shown, token, line => timings.Add(line)); }
                catch (OperationCanceledException) { throw; }
                catch { window.StepWarning("Plansza z odliczaniem", L.T("Zoom nie udostępnił planszy.")); shown.Dispose(); }
                await Announce();
                notice = chatWarning ?? L.T("Plansza z odliczaniem") + "…"; RefreshState();
                await Until(due.MeetingAt, token, window, due.MeetingAt);
                // The board stays shared at 00:00 until the host decides; "No" ends it like a cancelled countdown.
                timings.Add("Countdown reached 00:00");
                if (settings.Schedule.ManualStart && !AskStart()) throw new OperationCanceledException();
                if (settings.Schedule.ManualStart) timings.Add("Host confirmed the start");
                if (!shown.IsDisposed) await CountdownBoard.StopSharing(token, line => timings.Add(line));
                timings.Add("Board share stopped");
                shown.Dispose(); boardUntil = null; RefreshState();
                // Zoom moves its second window off the shared screen; put it back before the meeting starts.
                await Task.Delay(500, token);
                if (!StartupWindows.SecondaryZoomReady(settings))
                    try { await MeetingWorker.Run("arrange-zoom", _ => { }, token, TimeSpan.FromSeconds(30)); }
                    catch (Exception e) when (e is not OperationCanceledException) { timings.Add("Second Zoom window not restored: " + e.Message); }
                    finally { controller.Scan(settings); if (controller.Selected != Source.None) controller.Select(controller.Selected); }
                // Waits in short slices so a closed Zoom meeting ends the countdown at once.
                static async Task Until(DateTime at, CancellationToken token, MeetingProgress window, DateTime meetingAt)
                {
                    try { await Wait(); } finally { window.ShowCountdown(null); }
                    async Task Wait()
                    {
                    while (DateTime.Now < at)
                    {
                        window.ShowCountdown(MeetingScheduleSettings.Countdown(DateTime.Now, meetingAt));
                        if (!MeetingControls.MeetingOpen()) throw new InvalidOperationException(L.T("Konferencja Zoom została zamknięta."));
                        await Task.Delay(TimeSpan.FromMilliseconds(Math.Min(1000, Math.Max(1, (at - DateTime.Now).TotalMilliseconds))), token);
                    }
                    }
                }
            }
            else if (activate) await Announce();
            var progress = new Progress<string>(text =>
            {
                if (ending || !meetingBusy || window != checklist) return;
                if (text is "@spotlight-failed" or "@spotlight-too-few")
                {
                    spotlightWarning = SpotlightProblem(activate, text);
                    window.StepWarning(activate ? "Wyróżnienie mojego wideo" : "Zdjęcie wyróżnienia", spotlightWarning);
                    return;
                }
                window.Report(text);
                notice = text + "…"; RefreshState();
            });
            if (activate) meetingStartedAt = DateTime.Now;
            bool zoomShown = activate && settings.AutoSpotlight && controller.Selected == Source.Zoom;
            await ZoomSdk.Run(activate ? "start" : "stop", zoomShown ? "no-spotlight" : "", text => ((IProgress<string>)progress).Report(text), meetingCancellation.Token, timing: line => timings.Add(line));
            meetingActive = spotlightWanted = activate; spotlightOn = activate && !zoomShown && spotlightWarning == null;
            pollRun++;
            if (activate && settings.PollEnabled) _ = OpenPollsLater(pollRun);
            if (!activate)
            {
                openingAttempted = openingConfirmed = false;
                await Announce();
            }
            window.Finish(true);
            stepsButton.ForeColor = chatWarning == null ? Theme.Muted : Color.FromArgb(255, 202, 112);
            notice = chatWarning ?? spotlightWarning ?? L.T(activate ? "Zebranie rozpoczęte." : "Tryb gotowości: kamera wyłączona, audio odłączone.");
        }
        catch (OperationCanceledException) when (boardUntil != null && !ending)
        {
            if (shown is { IsDisposed: false }) await CountdownBoard.StopSharing(meetingCancellation.Token, line => timings.Add(line));
            window.Stopped();
            notice = L.T("Zatrzymane przez użytkownika");
            return;
        }
        catch (OperationCanceledException) { window.Dispose(); return; }
        catch (Exception e)
        {
            window.Finish(false);
            timings.Add("Failed: " + e.Message);
            stepsButton.ForeColor = Color.FromArgb(255, 135, 140);
            notice = L.T("Nie udało się potwierdzić ustawień zebrania: ") + e.Message;
            return;
        }
        finally
        {
            // Keeps earlier runs: a failed start must not be overwritten by the next stop.
            try
            {
                string log = Path.Combine(AppContext.BaseDirectory, "czas-spotkania.txt");
                if (timings.Count > 0) File.WriteAllLines(log, (File.Exists(log) ? File.ReadAllLines(log) : [])
                    .Append($"=== {DateTime.Now:yyyy-MM-dd HH:mm:ss} {(activate ? board != null ? "start z planszą" : "start" : "stop")}").Concat(timings).TakeLast(800));
            }
            catch { }
            shown?.Dispose(); boardUntil = null; boardCancellation?.Dispose(); boardCancellation = null;
            meetingBusy = false; stepsButton.BackColor = Theme.Bg; if (!ending) { options.Enabled = true; RefreshState(); }
        }
        await Task.Delay(1500);
        if (!window.IsDisposed) window.HideAfterSuccess();
    }
    int pollRun;
    // Opens Zoom's Polls window once, the set number of minutes after the meeting started.
    async Task OpenPollsLater(int run)
    {
        try { await Task.Delay(TimeSpan.FromMinutes(settings.PollMinutes), meetingCancellation.Token); } catch (OperationCanceledException) { return; }
        if (run != pollRun || !meetingActive || meetingBusy || ending) return;
        try { await MeetingWorker.Run("open-polls", _ => { }, meetingCancellation.Token, TimeSpan.FromSeconds(30)); }
        catch (Exception e) when (e is not OperationCanceledException) { if (!ending) { notice = L.T("Zoom nie otworzył ankiet."); RefreshState(); } }
        catch (OperationCanceledException) { }
    }
    void RegisterShortcut()
    {
        Native.UnregisterHotKey(Handle, 1); Native.UnregisterHotKey(Handle, 3); hotkeyRegistered = false;
        if (settings.ShareHotkeyKey != 0 && !Native.RegisterHotKey(Handle, 3, settings.ShareHotkeyModifiers | 0x4000, settings.ShareHotkeyKey))
            notice = L.T("Skrót do udostępniania ekranu jest zajęty. W ustawieniach wybierz inną kombinację.");
        if (settings.HotkeyKey == 0) return;
        hotkeyRegistered = Native.RegisterHotKey(Handle, 1, settings.HotkeyModifiers | 0x4000, settings.HotkeyKey);
        if (!hotkeyRegistered) notice = L.T("Wybrany skrót jest zajęty. W ustawieniach wybierz inną kombinację.");
    }
    // A meeting already open in Zoom shows TRWA SPOTKANIE when its started conditions hold.
    async Task DetectMeetingState()
    {
        if (demo || ending || meetingBusy || quickStarting || !MeetingControls.MeetingOpen()) return;
        bool active = false, spotlighted = false;
        try { await ZoomSdk.Run("state", "", line => { active |= line == "@meeting-active"; spotlighted |= line == "@spotlighted"; }, meetingCancellation.Token); }
        catch { return; }
        if (ending || meetingBusy || quickStarting) return;
        meetingActive = active; spotlightOn = spotlightWanted = spotlighted; if (active) meetingStartedAt = DateTime.Now; RefreshState(); RefreshCountdown();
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
        _ = DetectMeetingState();
        // Run after the progress window has closed and its foreground handoff has settled.
        BeginInvoke(() => { if (!ending && !IsDisposed) StartupWindows.PlacePanel(this); });
    }
    protected override void WndProc(ref Message m)
    {
        if (Native.StartupStartedMessage != 0 && m.Msg == Native.StartupStartedMessage)
        { BeginQuickStart(); return; }
        if (Native.StartupLibraryReadyMessage != 0 && m.Msg == Native.StartupLibraryReadyMessage)
        {
            if (quickStarting && !ending)
            {
                controller.Scan(settings);
                if (controller.Pair.Library?.Handle == m.WParam && controller.Select(Source.Library))
                {
                    RefreshState();
                    m.Result = 1;
                }
            }
            return;
        }
        if (Native.StartupReadyMessage != 0 && m.Msg == Native.StartupReadyMessage)
        { CompleteQuickStart(m.WParam != -1); return; }
        if (m.Msg == 0x0021)
        {
            var point = PointToClient(Cursor.Position);
            if (library != null && zoom != null && (library.Bounds.Contains(point) || zoom.Bounds.Contains(point)))
            { m.Result = 3; return; }
        }
        if (m.Msg == 0x0312 && m.WParam == 1)
        { if (quickStarting || sharingBusy || mirror != null) return; startupChoicePending = false; _ = Switch(Rules.DuringSharing(Rules.Toggle(pending ?? controller.Selected, controller.VisibleSource()), controller.ZoomLocked)); return; }
        // The share shortcut does what the share button does, only while that button is offered.
        if (m.Msg == 0x0312 && m.WParam == 3)
        { if (sharePresentation.Visible && sharePresentation.Enabled) _ = sharePresentation.Danger ? StopSharing() : SharePresentation(); return; }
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
    readonly CheckBox fade, minimize, hideHints, panelTopmost, autoSpotlight;
    readonly CheckBox mirrorCursor = null!, mirrorPageOnly = null!;
    readonly CheckBox quickStart = null!;
    readonly CheckBox meetingControl = null!;
    readonly CheckBox hostTools = null!;
    readonly CheckBox poll = null!;
    readonly NumericUpDown pollMinutes = null!;
    readonly ComboBox zoomAccount = null!;
    readonly List<ZoomAccountEntry> accounts = [];
    readonly TextBox meetingId = null!;
    readonly TabControl tabs = null!;
    readonly TabPage startTab = null!;
    readonly TabPage meetingsTab = null!;
    readonly MeetingScheduleEditor scheduleEditor = null!;
    Func<WindowLayout> layoutValue = () => new();
    internal static readonly Font TabFont = Theme.Font(10);
    readonly MeetingMessagesEditor messagesEditor = null!;
    readonly TabPage messagesTab = null!;
    readonly Label startValidation = null!;
    readonly TrackBar duration;
    readonly TextBox keyBox, shareKeyBox;
    readonly Label validation;
    uint key, modifiers, shareKey, shareModifiers;
    public SettingsForm(Settings value, bool allowZoomSignIn = false)
    {
        Result = value; key = value.HotkeyKey; modifiers = value.HotkeyModifiers; shareKey = value.ShareHotkeyKey; shareModifiers = value.ShareHotkeyModifiers; accounts.AddRange(value.ZoomAccounts);
        Text = L.T("Ustawienia programu"); Icon = Theme.Icon(); ClientSize = new(508, 790);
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
        autoSpotlight = Check(L.T("Automatyczne wyróżnienie przy zmianie ekranu"), 345, value.AutoSpotlight);
        Controls.Add(Theme.Label(L.T("Twój skrót do przełączania"), 25, 354, 420, 26, 11, Theme.Text, FontStyle.Bold));
        Controls.Add(Theme.Label(L.T("Skrót do udostępniania ekranu"), 25, 436, 420, 26, 11, Theme.Text, FontStyle.Bold));
        validation = Theme.Label(L.T("Kliknij pole i naciśnij kombinację z Ctrl, Alt lub Shift."), 25, 510, 435, 44, 9, Theme.Muted); Controls.Add(validation);
        TextBox HotkeyBox(int y, uint shownModifiers, uint shownKey, Action<uint, uint> set)
        {
            var box = new TextBox { Location = new(25, y), Size = new(327, 30), ReadOnly = true, BackColor = Theme.Surface, ForeColor = Theme.Text, Font = Theme.Font(11), Text = Theme.Hotkey(shownModifiers, shownKey), AccessibleName = L.T("Naciśnij własny skrót klawiaturowy") };
            box.KeyDown += (_, e) =>
            {
                e.SuppressKeyPress = true;
                if (e.KeyCode is Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin) return;
                uint mod = (e.Control ? 2u : 0) | (e.Alt ? 1u : 0) | (e.Shift ? 4u : 0);
                if (!Rules.IsValidHotkey(mod, (uint)e.KeyCode)) { validation.Text = L.T("Dodaj Ctrl, Alt lub Shift do wybranego klawisza."); return; }
                set(mod, (uint)e.KeyCode); box.Text = Theme.Hotkey(mod, (uint)e.KeyCode); validation.Text = "";
            };
            Controls.Add(box);
            var clear = Theme.Button(L.T("Wyczyść"), 365, y - 2, 93, 31); Controls.Add(clear);
            clear.Click += (_, _) => { set(0, 0); box.Text = Theme.Hotkey(0, 0); validation.Text = ""; };
            return box;
        }
        keyBox = HotkeyBox(388, modifiers, key, (m, k) => { modifiers = m; key = k; });
        shareKeyBox = HotkeyBox(470, shareModifiers, shareKey, (m, k) => { shareModifiers = m; shareKey = k; });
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
            if (key != 0 && key == shareKey && modifiers == shareModifiers) { validation.Text = L.T("Wybierz dwa różne skróty."); return; }
            foreach (var (m, k) in new[] { (modifiers, key), (shareModifiers, shareKey) })
            {
                if (k == 0) continue;
                if (!Native.RegisterHotKey(Handle, 2, m | 0x4000, k)) { validation.Text = L.T("Ten skrót jest już zajęty. Wybierz inną kombinację."); return; }
                Native.UnregisterHotKey(Handle, 2);
            }
            Result = new Settings { Language = ((LanguageOption)languages!.SelectedItem!).Id, Monitor = ((MonitorOption)monitors.SelectedItem!).Id, Fade = fade.Checked, Duration = duration.Value, HideZoomSelectionHints = hideHints.Checked, MinimizePanel = minimize.Checked, PanelTopmost = panelTopmost.Checked, AutoSpotlight = autoSpotlight.Checked, QuickStartEnabled = quickStart.Checked, MeetingControlEnabled = meetingControl.Checked, HostToolsPanel = hostTools.Checked, PollEnabled = poll.Checked, PollMinutes = (int)pollMinutes.Value, MeetingId = QuickStart.NormalizeId(meetingId.Text), ZoomAccounts = accounts, ZoomAccount = zoomAccount.SelectedIndex, HotkeyKey = key, HotkeyModifiers = modifiers, ShareHotkeyKey = shareKey, ShareHotkeyModifiers = shareModifiers, Schedule = scheduleEditor.Value };
            Result.Messages = messagesEditor.Value;
            Result.Windows = layoutValue(); Result.MirrorCursor = mirrorCursor.Checked; Result.MirrorPageOnly = mirrorPageOnly.Checked;
            DialogResult = DialogResult.OK; Close();
        };
        foreach (Control control in Controls) { if (control.Top >= 350) control.Top += 32; control.Top += 72; }
        Controls.Add(Theme.Label(L.T("Język aplikacji"), 25, 25, 222, 29, 11, Theme.Text, FontStyle.Bold));
        languages = new ComboBox { Location = new(260, 22), Size = new(198, 29), DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Font(10), AccessibleName = "Language / Język / Язык / Kalba" };
        languages.Items.AddRange(new object[] { new LanguageOption("pl", "Polski"), new LanguageOption("en", "English"), new LanguageOption("ru", "Русский"), new LanguageOption("lt", "Lietuvių") });
        languages.SelectedIndex = value.Language == "en" ? 1 : value.Language == "ru" ? 2 : value.Language == "lt" ? 3 : 0;
        Controls.Add(languages);

        tabs = new TabControl { Location = new(12, 12), Size = new(484, 719), ItemSize = new(0, 36), Font = TabFont, Padding = new Point(12, 4), DrawMode = TabDrawMode.OwnerDrawFixed };
        tabs.DrawItem += (_, e) =>
        {
            bool selected = e.Index == tabs.SelectedIndex;
            using var brush = new SolidBrush(selected ? Page : WindowBackground); e.Graphics.FillRectangle(brush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, tabs.TabPages[e.Index].Text, tabs.Font, e.Bounds, selected ? Blue : SecondaryInk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            if (selected) { using var accent = new SolidBrush(Blue); e.Graphics.FillRectangle(accent, e.Bounds.Left + 12, e.Bounds.Bottom - 3, e.Bounds.Width - 24, 3); }
        };
        var general = new TabPage(L.T("Ogólne")) { BackColor = Theme.Bg };
        startTab = new TabPage(L.T("Start")) { BackColor = Theme.Bg };
        meetingsTab = new TabPage(L.T("Spotkania")) { BackColor = Page };
        scheduleEditor = new MeetingScheduleEditor(value.Schedule, () => messagesEditor.Value) { Dock = DockStyle.Fill };
        meetingsTab.Controls.Add(scheduleEditor);
        messagesTab = new TabPage(L.T("Wiadomości")) { BackColor = Page };
        messagesEditor = new MeetingMessagesEditor(value, () => scheduleEditor.Value.LeadMinutes) { Dock = DockStyle.Fill };
        messagesTab.Controls.Add(messagesEditor);
        var windowsTab = new TabPage(L.T("Okna")) { BackColor = Theme.Bg };
        var icons = Native.DesktopIconSpacing(0); int iconWidth = icons.Width, iconHeight = icons.Height;
        NumericUpDown Field(string caption, int x, int y, int max)
        {
            windowsTab.Controls.Add(Theme.Label(L.T(caption), x, y + 2, 150, 28, 10, Theme.Text));
            var field = new NumericUpDown { Location = new(x + 150, y), Size = new(80, 29), Minimum = 0, Maximum = max, Font = Theme.Font(10), AccessibleName = L.T(caption) };
            windowsTab.Controls.Add(field); return field;
        }
        windowsTab.Controls.Add(Theme.Label(L.T("Proporcje okien"), 24, 24, 420, 30, 11, Theme.Text, FontStyle.Bold));
        var jwShare = Field("JW Library", 24, 62, 90); var zoomShare = Field("Zoom", 24, 100, 90);
        windowsTab.Controls.Add(Theme.Label("%", 260, 64, 30, 28, 10, Theme.Text)); windowsTab.Controls.Add(Theme.Label("%", 260, 102, 30, 28, 10, Theme.Text));
        jwShare.Minimum = zoomShare.Minimum = 10;
        jwShare.ValueChanged += (_, _) => zoomShare.Value = 100 - jwShare.Value;
        zoomShare.ValueChanged += (_, _) => jwShare.Value = 100 - zoomShare.Value;
        windowsTab.Controls.Add(Theme.Label(L.T("Odstępy (w pikselach ekranu)"), 24, 156, 420, 30, 11, Theme.Text, FontStyle.Bold));
        var gapField = Field("Między oknami", 24, 194, 800); var topField = Field("Od góry", 24, 232, 800); var bottomField = Field("Od dołu", 24, 270, 800);
        var leftField = Field("Od lewej", 24, 308, 800); var rightField = Field("Od prawej", 24, 346, 800);
        windowsTab.Controls.Add(Theme.Label(L.T("Proporcje dotyczą miejsca po odjęciu odstępów. Od lewej i od góry domyślnie zostają ikony pulpitu."), 24, 390, 420, 70, 9, Theme.Muted));
        void ShowLayout(WindowLayout layout)
        {
            jwShare.Value = Math.Clamp(layout.JwPercent, 10, 90); gapField.Value = Math.Clamp(layout.Gap, 0, 800); bottomField.Value = Math.Clamp(layout.Bottom, 0, 800);
            leftField.Value = Math.Clamp(layout.Left ?? iconWidth, 0, 800); topField.Value = Math.Clamp(layout.Top ?? iconHeight, 0, 800); rightField.Value = Math.Clamp(layout.Right, 0, 800);
        }
        ShowLayout(value.Windows);
        var defaults = Theme.Button(L.T("Przywróć domyślne"), 24, 466, 300, 32); defaults.Click += (_, _) => ShowLayout(new()); windowsTab.Controls.Add(defaults);
        mirrorCursor = new CheckBox { Text = L.T("Pokazuj kursor na drugim ekranie"), Location = new(24, 520), Size = new(420, 30), Font = Theme.Font(10), ForeColor = Theme.Text, Checked = value.MirrorCursor };
        windowsTab.Controls.Add(mirrorCursor);
        mirrorPageOnly = new CheckBox { Text = L.T("Ukrywaj panel sterowania udostępnianego okna"), Location = new(24, 552), Size = new(420, 30), Font = Theme.Font(10), ForeColor = Theme.Text, Checked = value.MirrorPageOnly };
        windowsTab.Controls.Add(mirrorPageOnly);
        windowsTab.Controls.Add(Theme.Label(L.T("W przeglądarce: tylko strona, bez kart i paska adresu."), 24, 584, 420, 56, 9, Theme.Muted));
        layoutValue = () => new WindowLayout { JwPercent = (int)jwShare.Value, Gap = (int)gapField.Value, Bottom = (int)bottomField.Value, Left = (int)leftField.Value == iconWidth ? null : (int)leftField.Value, Top = (int)topField.Value == iconHeight ? null : (int)topField.Value, Right = (int)rightField.Value };
        var existing = Controls.Cast<Control>().Where(c => c != save && c != cancel).ToArray();
        foreach (var control in existing) general.Controls.Add(control);
        tabs.TabPages.AddRange([general, startTab, meetingsTab, messagesTab, windowsTab]); Controls.Add(tabs);
        // Headers are as wide as their captions; the pages keep the window's own font.
        foreach (TabPage page in tabs.TabPages) page.Font = Font;
        cancel.Location = new(280, 745); save.Location = new(393, 745);

        quickStart = new CheckBox { Text = L.T("Szybki start"), Location = new(24, 24), Size = new(420, 30), Font = Theme.Font(12, FontStyle.Bold), ForeColor = Theme.Text, Checked = value.QuickStartEnabled };
        startTab.Controls.Add(quickStart);
        startTab.Controls.Add(Theme.Label(L.T("Skrót na pulpicie uruchomi JW Library, Zoom i MANAGER SPOTKANIA."), 24, 69, 420, 55, 10, Theme.Muted));
        startTab.Controls.Add(Theme.Label(L.T("ID głównego spotkania Zoom"), 24, 139, 420, 30, 11, Theme.Text, FontStyle.Bold));
        meetingId = new TextBox { Location = new(24, 174), Size = new(420, 30), Font = Theme.Font(11), Text = value.MeetingId, MaxLength = 32, BackColor = Theme.Surface, ForeColor = Theme.Text, AccessibleName = L.T("ID głównego spotkania Zoom") }; startTab.Controls.Add(meetingId);
        startTab.Controls.Add(Theme.Label(L.T("Zoom musi być zalogowany na konto gospodarza tego spotkania."), 24, 222, 420, 54, 10, Theme.Muted));
        foreach (var row in new[] { ("Bez łączenia z audio", 276), ("Kamera wyłączona", 304) })
        {
            startTab.Controls.Add(Theme.Label("✓", 24, row.Item2, 24, 28, 12, Color.FromArgb(26, 126, 78), FontStyle.Bold));
            startTab.Controls.Add(Theme.Label(L.T(row.Item1), 53, row.Item2 + 1, 391, 28, 10, Theme.Text));
        }
        hostTools = new CheckBox { Text = L.T("Otwieraj panel Narzędzia prowadzącego"), Location = new(24, 332), Size = new(420, 30), Checked = value.HostToolsPanel, Font = Theme.Font(10) };
        startTab.Controls.Add(hostTools);
        meetingControl = new CheckBox { Text = L.T("Sterowanie spotkaniem"), Location = new(24, 364), Size = new(420, 30), Checked = value.MeetingControlEnabled, Font = Theme.Font(10, FontStyle.Bold) };
        startTab.Controls.Add(meetingControl);
        startValidation = Theme.Label(L.T("Skrót zostanie utworzony po zapisaniu ustawień."), 24, 429, 420, 33, 9, Theme.Muted); startTab.Controls.Add(startValidation);
        zoomAccount = new ComboBox { Location = new(24, 466), Size = new(250, 29), DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Font(10), AccessibleName = L.T("Konto Zoom") };
        startTab.Controls.Add(zoomAccount);
        var addAccount = Theme.Button("+", 282, 463, 36, 33);
        var renameAccount = Theme.Button("✎", 322, 463, 36, 33);
        var removeAccount = Theme.Button("−", 362, 463, 36, 33);
        var accountHelp = Theme.Button("ⓘ", 402, 463, 36, 33);
        var accountTips = new ToolTip();
        FormClosed += (_, _) => accountTips.Dispose();
        foreach (var (button, tip) in new[] { (addAccount, "Dodaj konto Zoom"), (renameAccount, "Edytuj konto"), (removeAccount, "Usuń konto"), (accountHelp, "Jak dodać konto Zoom") })
        { button.AccessibleName = L.T(tip); accountTips.SetToolTip(button, L.T(tip)); startTab.Controls.Add(button); }
        var zoomSignIn = Theme.Button(L.T("Połącz z Zoom"), 24, 505, 175, 33);
        zoomSignIn.Enabled = allowZoomSignIn;
        startTab.Controls.Add(zoomSignIn);
        CancellationTokenSource? signIn = null;
        var zoomStatus = Theme.Label("", 24, 543, 420, 49, 9, Theme.Muted);
        startTab.Controls.Add(zoomStatus);
        poll = new CheckBox { Text = L.T("Ankieta po"), Location = new(24, 396), Size = new(150, 30), Checked = value.PollEnabled, Font = Theme.Font(10, FontStyle.Bold) };
        pollMinutes = new NumericUpDown { Location = new(178, 397), Size = new(60, 29), Minimum = 1, Maximum = 120, Value = Math.Clamp(value.PollMinutes, 1, 120), Font = Theme.Font(10), AccessibleName = L.T("Ankieta po") };
        startTab.Controls.AddRange([poll, pollMinutes, Theme.Label(L.T("min od rozpoczęcia spotkania"), 246, 400, 212, 26, 10, Theme.Text)]);
        void FillAccounts(int selected)
        {
            zoomAccount.Items.Clear();
            zoomAccount.Items.AddRange(accounts.Select(a => (object)a.Name).ToArray());
            zoomAccount.SelectedIndex = accounts.Count == 0 ? -1 : Math.Clamp(selected, 0, accounts.Count - 1);
            removeAccount.Enabled = accounts.Count > 1;
            renameAccount.Enabled = accounts.Count > 0; zoomSignIn.Enabled = accounts.Count > 0 && allowZoomSignIn;
            if (accounts.Count == 0) zoomStatus.Text = L.T("Dodaj konto Zoom przyciskiem +.");
        }
        // Shows whether the account picked in the list already has a saved authorization.
        void ShowZoomStatus()
        {
            string previous = ZoomOAuth.ClientId; ZoomOAuth.ClientId = accounts[zoomAccount.SelectedIndex].ClientId;
            zoomStatus.Text = L.T(ZoomOAuth.HasSavedSession ? "Zapisano autoryzację Zoom SDK." : "Połącz konto, aby używać Zoom SDK.");
            ZoomOAuth.ClientId = previous;
        }
        zoomAccount.SelectedIndexChanged += (_, _) => { if (signIn is null && zoomAccount.SelectedIndex >= 0) ShowZoomStatus(); };
        FillAccounts(value.ZoomAccount);
        addAccount.Click += (_, _) =>
        {
            using var dialog = new ZoomAccountDialog(accounts, null) { TopMost = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) { accounts.Add(dialog.Result!); FillAccounts(accounts.Count - 1); }
        };
        renameAccount.Click += (_, _) =>
        {
            int index = zoomAccount.SelectedIndex;
            using var dialog = new ZoomAccountDialog(accounts, index) { TopMost = true };
            if (dialog.ShowDialog(this) == DialogResult.OK) { accounts[index] = dialog.Result!; FillAccounts(index); }
        };
        removeAccount.Click += (_, _) =>
        {
            int index = zoomAccount.SelectedIndex;
            using var confirm = MainForm.ConfirmDialog(L.T("Usuń konto"), L.T("Usunąć konto z listy?") + "\n" + accounts[index].Name, topMost: true);
            if (accounts.Count > 1 && confirm.ShowDialog(this) == DialogResult.Yes) { accounts.RemoveAt(index); FillAccounts(index - 1); }
        };
        accountHelp.Click += (_, _) => ZoomAccountDialog.ShowHelp(this);
        FormClosed += (_, _) => signIn?.Cancel();
        zoomSignIn.Click += async (_, _) =>
        {
            if (!allowZoomSignIn || signIn is not null || zoomAccount.SelectedIndex < 0) return;
            using var attempt = new CancellationTokenSource();
            signIn = attempt;
            zoomSignIn.Enabled = save.Enabled = zoomAccount.Enabled = addAccount.Enabled = renameAccount.Enabled = removeAccount.Enabled = false;
            zoomStatus.Text = L.T("Autoryzuj Managera w przeglądarce.");
            string previous = ZoomOAuth.ClientId; ZoomOAuth.ClientId = accounts[zoomAccount.SelectedIndex].ClientId;
            try
            {
                await ZoomOAuth.SignIn(attempt.Token);
                if (!IsDisposed) zoomStatus.Text = L.T("Zapisano autoryzację Zoom SDK.");
            }
            catch (OperationCanceledException)
            {
                if (!IsDisposed) zoomStatus.Text = L.T("Autoryzacja Zoom została przerwana.");
            }
            catch (Exception e)
            {
                if (!IsDisposed) zoomStatus.Text = e.Message;
            }
            finally
            {
                signIn = null; ZoomOAuth.ClientId = previous;
                if (!IsDisposed) { zoomSignIn.Enabled = save.Enabled = zoomAccount.Enabled = addAccount.Enabled = renameAccount.Enabled = true; removeAccount.Enabled = accounts.Count > 1; }
            }
        };
        void UpdateStartFields()
        {
            meetingId.Enabled = quickStart.Checked;
            meetingId.BackColor = quickStart.Checked ? Page : Color.FromArgb(237, 241, 246);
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

// Meeting log lines carry the time since the command began.
internal sealed class TimedLog : List<string>
{
    readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    internal new void Add(string line) => base.Add($"{clock.ElapsedMilliseconds} ms: {line}");
}
