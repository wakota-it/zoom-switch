namespace Ekran;

// 1280×720 board shared in Zoom before a scheduled meeting. It lies under every window
// (Zoom still captures it), never takes focus and comes back if minimized (e.g. Win+D).
internal sealed class CountdownBoard : Form
{
    readonly string text;
    readonly DateTime meetingAt;
    readonly System.Windows.Forms.Timer tick = new() { Interval = 250 };
    static readonly string Family = FontFamily.Families.Any(f => f.Name == "Noto Serif") ? "Noto Serif" : "Cambria";
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; } } // NOACTIVATE | TOOLWINDOW

    // presentation: the second monitor's bounds; the board then sits centered under JW and Zoom there.
    internal CountdownBoard(string text, DateTime meetingAt, Rectangle? presentation)
    {
        this.text = text; this.meetingAt = meetingAt;
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; Text = "Plansza";
        AutoScaleMode = AutoScaleMode.None; BackColor = Color.Black; DoubleBuffered = true;
        Bounds = presentation is Rectangle area ? Placement(area, area) : Placement(ZoomMeeting(), Screen.PrimaryScreen!.Bounds);
        tick.Tick += (_, _) =>
        {
            if (Native.IsIconic(Handle)) Native.ShowWindowAsync(Handle, 4); // SW_SHOWNOACTIVATE
            Native.SetWindowPos(Handle, 1, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); // HWND_BOTTOM, NOSIZE|NOMOVE|NOACTIVATE
            Invalidate();
        };
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Native.SetWindowPos(Handle, 1, 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); // straight to the bottom, no flash over Zoom or JW
        tick.Start();
    }
    protected override void Dispose(bool disposing) { if (disposing) tick.Dispose(); base.Dispose(disposing); }
    protected override void OnPaint(PaintEventArgs e) => Paint(e.Graphics, ClientSize, text, MeetingScheduleSettings.Countdown(DateTime.Now, meetingAt));

    // Look of the JW Library yeartext slide: white bold serif on black, one block centered both ways.
    internal static void Paint(Graphics g, Size size, string text, string clock)
    {
        g.Clear(Color.Black); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var body = new Font(Family, 68, FontStyle.Bold, GraphicsUnit.Pixel);
        using var big = new Font(Family, 90, FontStyle.Bold, GraphicsUnit.Pixel);
        using var format = new StringFormat { Alignment = StringAlignment.Center };
        int width = Math.Min(1180, size.Width - 40), gap = 44;
        var a = g.MeasureString(text, body, width, format); var b = g.MeasureString(clock, big, width, format);
        float top = (size.Height - (a.Height + gap + b.Height)) / 2, left = (size.Width - width) / 2f;
        g.DrawString(text, body, Brushes.White, new RectangleF(left, top, width, a.Height), format);
        g.DrawString(clock, big, Brushes.White, new RectangleF(left, top + a.Height + gap, width, b.Height), format);
    }

    internal static Rectangle Placement(Rectangle? zoomMeeting, Rectangle primary)
    {
        var board = new Rectangle(primary.Location, new Size(1280, 720));
        if (zoomMeeting is Rectangle z && primary.Contains(z.Left + z.Width / 2, z.Top + z.Height / 2))
            board.Location = new(z.Left + (z.Width - 1280) / 2, z.Top + (z.Height - 720) / 2);
        board.X = Math.Clamp(board.X, primary.Left, Math.Max(primary.Left, primary.Right - 1280));
        board.Y = Math.Clamp(board.Y, primary.Top, Math.Max(primary.Top, primary.Bottom - 720));
        return board;
    }

    static Rectangle? ZoomMeeting()
    {
        nint h = Native.Windows().FirstOrDefault(h => Native.IsWindowVisible(h) && Native.Class(h) == "ConfMultiTabContentWndClass" &&
            Native.ProcessName(h).Equals("Zoom", StringComparison.OrdinalIgnoreCase) && Native.HasChild(h, "ZPControlPanelClass"));
        return h == 0 ? null : Native.Bounds(h);
    }

    internal static Task Share(CountdownBoard board, CancellationToken token, Action<string> timing) =>
        ZoomSdk.Run("share-window", board.Handle.ToInt64().ToString(), _ => { }, token, timing);

    // Ends the board's share before the window goes; a failure leaves Zoom to notice the closed window.
    internal static async Task StopSharing(CancellationToken token, Action<string> timing)
    {
        try { await ZoomSdk.Run("stop-share", "", _ => { }, token, timing); } catch (Exception e) when (e is not OperationCanceledException) { }
    }
}
