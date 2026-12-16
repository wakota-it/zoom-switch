using System.Runtime.InteropServices;

namespace Ekran;

internal static class MirrorRules
{
    // Window bounds whose client area is the largest 16:9 up to Full HD inside the area, centered.
    internal static Rectangle Fit(Rectangle area, Size frame)
    {
        int width = Math.Min(1920, Math.Min(area.Width - frame.Width, (area.Height - frame.Height) * 16 / 9));
        int height = width * 9 / 16;
        var size = new Size(width + frame.Width, height + frame.Height);
        return new(area.Left + (area.Width - size.Width) / 2, area.Top + (area.Height - size.Height) / 2, size.Width, size.Height);
    }
    internal static Rectangle Letterbox(Size source, Rectangle target)
    {
        if (source.Width <= 0 || source.Height <= 0) return Rectangle.Empty;
        double scale = Math.Min((double)target.Width / source.Width, (double)target.Height / source.Height);
        int width = (int)Math.Round(source.Width * scale), height = (int)Math.Round(source.Height * scale);
        return new(target.Left + (target.Width - width) / 2, target.Top + (target.Height - height) / 2, width, height);
    }
    internal static Point? Cursor(Point cursor, Rectangle client, Rectangle dest) => client.Contains(cursor) && client.Width > 0 && client.Height > 0
        ? new(dest.Left + (cursor.X - client.Left) * dest.Width / client.Width, dest.Top + (cursor.Y - client.Top) * dest.Height / client.Height) : null;
    // Only ordinary program windows (as in Alt+Tab): click-through, no-activate and tool windows are overlays.
    internal static bool HoverCandidate(int exStyle) => (exStyle & 0x20) == 0 && (exStyle & 0x08000000) == 0 && ((exStyle & 0x80) == 0 || (exStyle & 0x40000) != 0);
    // The shown part relative to the client area: the page when found, otherwise the whole client area.
    internal static Rectangle Crop(Rectangle client, Rectangle? page)
    {
        var shown = page is Rectangle p ? Rectangle.Intersect(p, client) : client;
        return shown.IsEmpty ? new(0, 0, client.Width, client.Height) : new(shown.X - client.X, shown.Y - client.Y, shown.Width, shown.Height);
    }
    // Above the panel so it is not missed; below it when there is no room, kept on the screen.
    internal static Point Above(Rectangle panel, Size dialog, Rectangle work)
    {
        int y = panel.Top - dialog.Height - 8;
        if (y < work.Top) y = panel.Bottom + 8;
        return new(Math.Clamp(panel.Left + (panel.Width - dialog.Width) / 2, work.Left, work.Right - dialog.Width), Math.Clamp(y, work.Top, work.Bottom - dialog.Height));
    }
    internal static nint Under(Point point, IEnumerable<(nint Handle, Rectangle Bounds)> windows) => windows.FirstOrDefault(w => w.Bounds.Contains(point)).Handle;
    internal static bool Pickable(string process, string cls, string title, bool own, bool onPresentation) => !own && !onPresentation
        && !process.Equals("Zoom", StringComparison.OrdinalIgnoreCase) && !title.Contains("JW Library", StringComparison.OrdinalIgnoreCase)
        && cls is not ("Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd");
}

// A live DWM picture of another window's client area, drawn into a rectangle of a top-level form.
internal sealed class WindowThumbnail : IDisposable
{
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct ThumbnailProperties { public uint Flags; public Rect Destination, Source; public byte Opacity; public int Visible, ClientAreaOnly; }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(nint destination, nint source, out nint thumbnail);
    [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(nint thumbnail);
    [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(nint thumbnail, ref ThumbnailProperties properties);
    nint handle;
    internal WindowThumbnail(nint destination, nint source) { if (DwmRegisterThumbnail(destination, source, out handle) != 0) handle = 0; }
    internal bool Registered => handle != 0;
    // Letterboxes the source (or its crop, relative to the client area) into the area and returns where it landed.
    internal Rectangle Place(nint source, Rectangle area, Rectangle? crop = null)
    {
        var client = MirrorWindow.ClientBounds(source);
        if (handle == 0 || client.Width <= 0 || client.Height <= 0) return Rectangle.Empty;
        var part = crop ?? new Rectangle(0, 0, client.Width, client.Height);
        var dest = MirrorRules.Letterbox(part.Size, area);
        var properties = new ThumbnailProperties
        {
            Flags = 0x1 | 0x2 | 0x8 | 0x10, Destination = new Rect { Left = dest.Left, Top = dest.Top, Right = dest.Right, Bottom = dest.Bottom },
            Source = new Rect { Left = part.Left, Top = part.Top, Right = part.Right, Bottom = part.Bottom }, Visible = 1, ClientAreaOnly = 1
        };
        DwmUpdateThumbnailProperties(handle, ref properties);
        return dest;
    }
    public void Dispose() { if (handle != 0) { DwmUnregisterThumbnail(handle); handle = 0; } }
}

// The question before showing a window, with its live thumbnail so it is clear what was clicked.
internal sealed class MirrorConfirm : Form
{
    readonly nint source;
    readonly Panel preview = new() { Location = new(75, 20), Size = new(320, 180), BackColor = Color.Black };
    WindowThumbnail? thumbnail;
    internal bool Registered => thumbnail?.Registered == true;
    internal MirrorConfirm(nint source, string title)
    {
        this.source = source;
        Text = title; Icon = Theme.Icon(); AutoScaleMode = AutoScaleMode.Dpi; ClientSize = new(470, 380);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; BackColor = Theme.Bg; ForeColor = Theme.Text;
        Controls.Add(preview);
        Controls.Add(Theme.Label(L.T("Czy chcesz udostępnić to okno?"), 24, 222, 422, 90, 15, Theme.Text, FontStyle.Bold));
        var yes = Theme.Button(L.T("Tak"), 251, 321, 90, 33); yes.DialogResult = DialogResult.Yes; Controls.Add(yes);
        var no = Theme.Button(L.T("Nie"), 354, 321, 90, 33); no.DialogResult = DialogResult.No; Controls.Add(no); AcceptButton = no; CancelButton = no;
    }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        thumbnail = new WindowThumbnail(Handle, source); thumbnail.Place(source, preview.Bounds);
    }
    protected override void Dispose(bool disposing) { if (disposing) thumbnail?.Dispose(); base.Dispose(disposing); }
}

// A live DWM thumbnail of another window, filling the presentation monitor.
internal sealed class MirrorWindow : Form
{
    [StructLayout(LayoutKind.Sequential)] struct Rect { public int Left, Top, Right, Bottom; }
    [DllImport("user32.dll")] static extern bool GetClientRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll")] static extern bool ClientToScreen(nint hwnd, ref Point point);
    internal static Rectangle ClientBounds(nint hwnd)
    {
        if (!GetClientRect(hwnd, out var r)) return Rectangle.Empty;
        Point topLeft = new(0, 0), bottomRight = new(r.Right, r.Bottom);
        ClientToScreen(hwnd, ref topLeft); ClientToScreen(hwnd, ref bottomRight);
        return Rectangle.FromLTRB(topLeft.X, topLeft.Y, bottomRight.X, bottomRight.Y);
    }

    readonly nint source;
    readonly Rectangle screen;
    readonly System.Windows.Forms.Timer tick = new() { Interval = 30 };
    readonly CursorOverlay? cursor;
    readonly bool pageOnly;
    readonly Func<nint, Rectangle?> pageArea;
    Rectangle? crop;
    Size measured;
    int retry;
    Task<Rectangle?>? lookup;
    DateTime lookupStarted;
    bool pageUnsupported;
    WindowThumbnail? thumbnail;
    internal event Action? SourceClosed;
    internal bool Registered => thumbnail?.Registered == true;
    internal nint Source => source;
    internal Rectangle Destination { get; private set; }
    internal MirrorWindow(nint source, Rectangle screen, bool showCursor, bool pageOnly = false, Func<nint, Rectangle?>? pageArea = null)
    {
        this.source = source; this.screen = screen; this.pageOnly = pageOnly; this.pageArea = pageArea ?? WindowPicker.PageArea;
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; Bounds = screen;
        BackColor = Color.Black; ShowInTaskbar = false; TopMost = true; Text = L.T("Pokaż okno");
        if (showCursor) cursor = new CursorOverlay();
        tick.Tick += (_, _) => Sync();
    }
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80; return p; } }
    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // The monitor may have another DPI: place the window in physical pixels after it exists,
        // keeping its z-order so a fade curtain raised meanwhile stays above it.
        Native.SetWindowPos(Handle, 0, screen.X, screen.Y, screen.Width, screen.Height, 0x0004 | 0x0010);
        thumbnail = new WindowThumbnail(Handle, source);
        Sync(); tick.Start();
    }
    void Sync()
    {
        if (!Native.IsWindow(source)) { tick.Stop(); SourceClosed?.Invoke(); return; }
        var client = ClientBounds(source);
        if (client.Width <= 0 || client.Height <= 0 || thumbnail == null) return;
        // The page is looked up in the background when the window size changes, and every second until a browser
        // reports it. A program that does not answer within 2 s (e.g. Acrobat Reader) is shown whole from then on.
        if (pageOnly && !pageUnsupported && lookup == null && (client.Size != measured || crop == null && ++retry % 33 == 0))
        {
            measured = client.Size; lookupStarted = DateTime.UtcNow;
            lookup = Task.Run(() => pageArea(source));
        }
        if (lookup is { IsCompleted: true } done) { crop = done.Result is Rectangle page ? MirrorRules.Crop(client, page) : null; lookup = null; }
        else if (lookup != null && DateTime.UtcNow - lookupStarted > TimeSpan.FromSeconds(2)) { pageUnsupported = true; crop = null; lookup = null; }
        Destination = thumbnail.Place(source, ClientRectangle, crop);
        if (cursor == null) return;
        Native.GetCursorPos(out var position);
        var shown = crop is Rectangle part ? new Rectangle(client.X + part.X, client.Y + part.Y, part.Width, part.Height) : client;
        if (MirrorRules.Cursor(position, shown, Destination) is Point at)
        {
            if (!cursor.Visible) cursor.Show();
            Native.SetWindowPos(cursor.Handle, new nint(-1), Left + at.X - 2, Top + at.Y - 2, 0, 0, 0x0001 | 0x0010); // the arrow tip is at (2, 2)
        }
        else if (cursor.Visible) cursor.Hide();
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) { tick.Dispose(); cursor?.Dispose(); thumbnail?.Dispose(); }
        base.Dispose(disposing);
    }
}

// A click-through arrow drawn above the mirror where the host's cursor is in the shown window.
internal sealed class CursorOverlay : Form
{
    internal CursorOverlay()
    {
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; TopMost = true;
        BackColor = Color.Magenta; TransparencyKey = Color.Magenta; Size = new(28, 41);
    }
    // A classic arrow, drawn without smoothing so no edge pixel mixes with the transparent key colour.
    static readonly Point[] Arrow = { new(2, 2), new(2, 32), new(9, 25), new(14, 37), new(19, 35), new(14, 24), new(24, 24) };
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80 | 0x20 | 0x80000; return p; } }
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.None;
        e.Graphics.FillPolygon(Brushes.White, Arrow);
        using var outline = new Pen(Color.Black, 2); e.Graphics.DrawPolygon(outline, Arrow);
    }
}

// A cyan ring around the window under the picker's cursor; clicks pass through it.
internal sealed class HighlightFrame : Form
{
    const int Thickness = 4;
    internal HighlightFrame()
    {
        FormBorderStyle = FormBorderStyle.None; StartPosition = FormStartPosition.Manual; ShowInTaskbar = false; TopMost = true; BackColor = Theme.Cyan;
        Opacity = 0.95; // a layered window is drawn only once its opacity is set
    }
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x80 | 0x20 | 0x80000; return p; } }
    internal void Place(Rectangle window)
    {
        var outer = Rectangle.Inflate(window, Thickness, Thickness);
        Native.SetWindowPos(Handle, new nint(-1), outer.X, outer.Y, outer.Width, outer.Height, 0x0010);
        var ring = new Region(new Rectangle(0, 0, outer.Width, outer.Height)); ring.Exclude(new Rectangle(Thickness, Thickness, window.Width, window.Height));
        var old = Region; Region = ring; old?.Dispose();
    }
}

internal static class WindowPicker
{
    [StructLayout(LayoutKind.Sequential)] internal struct Placement { public int Length, Flags, ShowCommand; public Point MinPosition, MaxPosition; public Rectangle Normal; }
    [DllImport("user32.dll")] static extern bool GetWindowPlacement(nint hwnd, ref Placement placement);
    [DllImport("user32.dll")] static extern bool SetWindowPlacement(nint hwnd, ref Placement placement);
    [DllImport("user32.dll")] static extern bool ShowWindow(nint hwnd, int command);

    // A dimmed overlay on the panel's screen: the window under the cursor is ringed when it can be shown,
    // a click picks it, Esc cancels.
    internal static nint Pick(Form owner, Screen? presentation)
    {
        nint picked = 0, ringed = 0;
        using var frame = new HighlightFrame();
        using var timer = new System.Windows.Forms.Timer { Interval = 40 };
        using var overlay = new Form
        {
            FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual, Bounds = Screen.FromControl(owner).Bounds,
            BackColor = Color.Black, Opacity = 0.25, TopMost = true, ShowInTaskbar = false, Cursor = Cursors.Cross, KeyPreview = true
        };
        nint Candidate() { var h = Hovered(Cursor.Position, [overlay.Handle, frame.Handle]); return Pickable(h, presentation) ? h : 0; }
        timer.Tick += (_, _) =>
        {
            var h = Candidate();
            if (Native.KeyDown(0x1B)) { overlay.Close(); return; }
            if (h == ringed) return;
            ringed = h;
            if (h == 0) frame.Hide(); else { frame.Place(Native.VisibleBounds(h)); frame.Show(); }
        };
        overlay.Shown += (_, _) => timer.Start();
        overlay.MouseUp += (_, _) => { picked = Hovered(Cursor.Position, [overlay.Handle, frame.Handle]); overlay.Close(); };
        overlay.KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) overlay.Close(); };
        overlay.FormClosed += (_, _) => { timer.Stop(); frame.Hide(); };
        overlay.ShowDialog(owner);
        return picked;
    }
    // The topmost visible top-level window under the point, skipping the picker's own windows.
    internal static nint Hovered(Point point, nint[] skip) => MirrorRules.Under(point, Native.Windows()
        .Where(h => !skip.Contains(h) && MirrorRules.HoverCandidate(Native.GetStyle(h, -20)) && Native.IsWindowVisible(h) && !Native.IsIconic(h) && !Native.Cloaked(h) && !Native.EmptyRegion(h))
        .Select(h => (h, Native.VisibleBounds(h))));
    internal static bool Pickable(nint hwnd, Screen? presentation) => hwnd != 0 && Native.IsWindowVisible(hwnd) && MirrorRules.Pickable(Native.ProcessName(hwnd), Native.Class(hwnd), Native.Title(hwnd),
        Native.GetWindowThreadProcessId(hwnd, out uint pid) != 0 && pid == Environment.ProcessId, presentation != null && Native.MonitorDevice(hwnd) == presentation.DeviceName);
    internal static Placement Save(nint hwnd) { var p = new Placement { Length = Marshal.SizeOf<Placement>() }; GetWindowPlacement(hwnd, ref p); return p; }
    internal static void Restore(nint hwnd, Placement placement) { if (Native.IsWindow(hwnd)) SetWindowPlacement(hwnd, ref placement); }
    // The visible web page (UI Automation document) of a browser or other document window.
    internal static Rectangle? PageArea(nint hwnd)
    {
        try
        {
            var document = System.Windows.Automation.AutomationElement.FromHandle(hwnd).FindFirst(System.Windows.Automation.TreeScope.Descendants,
                new System.Windows.Automation.PropertyCondition(System.Windows.Automation.AutomationElement.ControlTypeProperty, System.Windows.Automation.ControlType.Document));
            if (document?.Current.BoundingRectangle is not { IsEmpty: false } r || r.Width < 50 || r.Height < 50) return null;
            return new((int)r.X, (int)r.Y, (int)r.Width, (int)r.Height);
        }
        catch (Exception) { return null; }
    }
    // Runs a lookup that another program may never answer, giving up after the timeout.
    internal static Rectangle? Within(Func<Rectangle?> lookup, int milliseconds)
    {
        var task = Task.Run(lookup);
        return task.Wait(milliseconds) ? task.Result : null;
    }
    // Gives the window (or its page) a 16:9 area on its own screen, restoring it first when maximized.
    internal static void Resize(nint hwnd, bool pageOnly = false)
    {
        ShowWindow(hwnd, 9);
        var window = Native.Bounds(hwnd); var client = (pageOnly ? Within(() => PageArea(hwnd), 1500) : null) ?? MirrorWindow.ClientBounds(hwnd);
        var fit = MirrorRules.Fit(Screen.FromHandle(hwnd).WorkingArea, new(window.Width - client.Width, window.Height - client.Height));
        Native.SetWindowPos(hwnd, 0, fit.X, fit.Y, fit.Width, fit.Height, 0x0004 | 0x0010);
    }
}
