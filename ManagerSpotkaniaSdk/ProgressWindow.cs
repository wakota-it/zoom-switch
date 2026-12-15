using System.Diagnostics;

namespace Ekran;

internal abstract class ProgressWindow : Form
{
    System.Threading.Timer? visibilityTimer;
    readonly object visibilityGate = new();
    int visibilityInFlight;
    nint progressHandle;
    protected readonly System.Windows.Forms.Timer glowTimer = new() { Interval = 30 };
    protected readonly Stopwatch glowClock = new();
    System.Drawing.Drawing2D.GraphicsPath? frameOutline;
    Size frameSize;
    PointF[] framePoints = [];
    double[] frameDistances = [];
    double perimeter;
    bool glowMoving;
    readonly Native.EventProc visibilityEvent;
    readonly List<nint> visibilityHooks = new();
    volatile bool closing;
    // Set while the settings window is open: progress windows then stop raising themselves above it.
    internal static volatile bool Yield;

    protected ProgressWindow()
    {
        AutoScaleMode = AutoScaleMode.Dpi;
        DoubleBuffered = true;
        BackColor = Theme.Bg; ForeColor = Theme.Text;
        FormBorderStyle = FormBorderStyle.None; MaximizeBox = MinimizeBox = false; TopMost = true; ShowInTaskbar = false;
        visibilityEvent = (_, _, hwnd, obj, _, _, _) =>
        {
            if (obj != 0 || hwnd == progressHandle) return;
            QueueVisibilityCheck();
        };
        Shown += (_, _) =>
        {
            UpdateFrame(); glowMoving = true; glowClock.Restart(); glowTimer.Start();
            progressHandle = Handle;
            foreach (var range in new[] { (3u, 3u), (0x8002u, 0x8004u) })
            {
                nint hook = Native.SetWinEventHook(range.Item1, range.Item2, 0, visibilityEvent, 0, 0, 0);
                if (hook != 0) visibilityHooks.Add(hook);
            }
            QueueVisibilityCheck();
            visibilityTimer = new System.Threading.Timer(_ => QueueVisibilityCheck(), null, 150, 200);
        };
    }

    protected void StopGlow()
    {
        glowMoving = false;
        glowTimer.Stop();
        Invalidate();
    }

    void QueueVisibilityCheck()
    {
        if (closing || Yield || progressHandle == 0 || Interlocked.Exchange(ref visibilityInFlight, 1) != 0) return;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try { lock (visibilityGate) { if (!closing) StartupWindows.KeepProgressVisible(progressHandle); } }
            finally { Interlocked.Exchange(ref visibilityInFlight, 0); }
        });
    }
    void UpdateFrame()
    {
        if (frameSize == ClientSize || ClientSize.Width < 30 || ClientSize.Height < 30) return;
        frameSize = ClientSize;
        float scale = DeviceDpi / 96f, inset = 6 * scale;
        frameOutline?.Dispose(); frameOutline = new();
        frameOutline.AddRoundedRectangle(new RectangleF(inset, inset, Width - 2 * inset - 1, Height - 2 * inset - 1), new SizeF(20 * scale, 20 * scale));
        using (var shape = new System.Drawing.Drawing2D.GraphicsPath())
        {
            shape.AddRoundedRectangle(new RectangleF(0, 0, Width - 1, Height - 1), new SizeF(24 * scale, 24 * scale));
            var oldRegion = Region; Region = new Region(shape); oldRegion?.Dispose();
        }
        using var flat = (System.Drawing.Drawing2D.GraphicsPath)frameOutline.Clone();
        flat.Flatten(null, 0.3f);
        framePoints = flat.PathPoints.Append(flat.PathPoints[0]).ToArray();
        frameDistances = new double[framePoints.Length];
        for (int i = 1; i < framePoints.Length; i++)
        {
            double dx = framePoints[i].X - framePoints[i - 1].X, dy = framePoints[i].Y - framePoints[i - 1].Y;
            frameDistances[i] = frameDistances[i - 1] + Math.Sqrt(dx * dx + dy * dy);
        }
        perimeter = frameDistances[^1];
    }
    PointF FramePoint(double fraction)
    {
        double distance = (fraction - Math.Floor(fraction)) * perimeter;
        int index = Array.BinarySearch(frameDistances, distance);
        if (index < 0) index = ~index - 1;
        index = Math.Clamp(index, 0, framePoints.Length - 2);
        double length = frameDistances[index + 1] - frameDistances[index];
        float t = length == 0 ? 0 : (float)((distance - frameDistances[index]) / length);
        return new(framePoints[index].X + (framePoints[index + 1].X - framePoints[index].X) * t,
            framePoints[index].Y + (framePoints[index + 1].Y - framePoints[index].Y) * t);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e); UpdateFrame();
        if (frameOutline == null || perimeter == 0) return;
        var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        float scale = DeviceDpi / 96f;
        foreach (var (width, alpha) in new[] { (12f, 10), (7f, 17), (3f, 28), (1f, 85) })
        { using var pen = new Pen(Color.FromArgb(alpha, 200, 213, 245), width * scale); g.DrawPath(pen, frameOutline); }
        if (!glowMoving) return;
        double head = glowClock.Elapsed.TotalSeconds / 4.8;
        const int steps = 56;
        foreach (var (width, opacity) in new[] { (12f, 0.13), (6f, 0.30), (1.7f, 1.0) })
        {
            using var pen = new Pen(Color.White, width * scale) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round };
            for (int i = 0; i < steps; i++)
            {
                double intensity = Math.Pow((i + 1.0) / steps, 1.8);
                pen.Color = Color.FromArgb(Math.Max(1, (int)(255 * opacity * intensity)), 220, 230, 255);
                g.DrawLine(pen, FramePoint(head - 0.20 + 0.20 * i / steps), FramePoint(head - 0.20 + 0.20 * (i + 1) / steps));
            }
        }
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            lock (visibilityGate) closing = true;
            visibilityTimer?.Dispose(); glowTimer.Dispose(); frameOutline?.Dispose();
            foreach (nint hook in visibilityHooks) Native.UnhookWinEvent(hook);
            visibilityHooks.Clear();
        }
        base.Dispose(disposing);
    }
}
