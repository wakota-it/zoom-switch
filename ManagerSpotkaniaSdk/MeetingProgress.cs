using System.Drawing.Drawing2D;

namespace Ekran;

internal sealed class MeetingProgress : ProgressWindow
{
    const int FirstRow = 86, RowHeight = 40;
    static readonly Color Amber = Color.FromArgb(255, 202, 112);
    int warning = -1;
    internal bool IsPreview => preview;
    int Completed => Math.Max(0, current) - (warning >= 0 && warning < current ? 1 : 0);
    static readonly Color Green = Color.FromArgb(86, 220, 158), Red = Color.FromArgb(255, 135, 140);
    readonly bool starting;
    readonly Form? panel;
    readonly Label heading, counter;
    readonly Label[] rows;
    readonly Button dismiss, retry;
    readonly bool preview;
    bool reopened;
    internal bool Starting => starting;
    internal event EventHandler? RetryRequested;
    internal void EnableRetry(bool enabled) => retry.Enabled = enabled;
    int current = -1;
    // While the board counts down its row (the first) shows the clock and later finished rows are ticked.
    string? clock;
    readonly Label clockLabel;
    bool Waiting(int i) => clock != null && i == 0;
    bool Done(int i) => !Waiting(i) && (i < current || clock != null && i == current);
    bool finished, failed;
    protected override bool ShowWithoutActivation => true;

    internal MeetingProgress(bool starting, Form? panel, bool preview = false, MeetingMessages? messages = null, bool board = false)
    {
        this.starting = starting;
        this.panel = panel;
        this.preview = preview;
        var steps = (messages ?? new MeetingMessages()).Steps(starting, board);
        ClientSize = new(488, FirstRow + steps.Length * RowHeight + 22);
        StartPosition = panel == null ? FormStartPosition.CenterScreen : FormStartPosition.Manual;
        Text = L.T(starting ? "Rozpoczynanie spotkania" : "Kończenie spotkania");
        heading = Theme.Label(Text, 26, 22, 370, 36, 15, Theme.Text, FontStyle.Bold);
        counter = Theme.Label("", 352, 22, 65, 36, 11, Theme.Purple, FontStyle.Bold);
        counter.TextAlign = ContentAlignment.MiddleRight;
        var close = Theme.Button("✕", 426, 24, 34, 32);
        close.FlatAppearance.BorderSize = 0; close.BackColor = Theme.Bg; close.ForeColor = Theme.Muted; close.AccessibleName = L.T("Zamknij");
        close.Click += (_, _) => Close();
        Controls.AddRange([heading, counter, close]);
        rows = steps.Select((key, i) =>
        {
            var label = Theme.Label(L.T(key), 73, FirstRow + i * RowHeight + 1, 383, RowHeight - 2, 10, Theme.Muted);
            label.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(label);
            return label;
        }).ToArray();
        clockLabel = Theme.Label("", 340, FirstRow + 1, 116, RowHeight - 2, 11, Theme.Purple, FontStyle.Bold);
        clockLabel.TextAlign = ContentAlignment.MiddleRight; clockLabel.Visible = false;
        Controls.Add(clockLabel); clockLabel.BringToFront();
        dismiss = Theme.Button(L.T("Zamknij"), 346, ClientSize.Height - 10, 112, 31);
        dismiss.Visible = false;
        dismiss.Click += (_, _) => Close();
        Controls.Add(dismiss);
        retry = Theme.Button(L.T("Spróbuj ponownie"), 30, dismiss.Top, 206, 31);
        retry.BackColor = Color.FromArgb(65, 55, 100);
        retry.FlatAppearance.BorderColor = Theme.Purple;
        retry.Visible = false;
        retry.Click += (_, _) => { if (failed && retry.Enabled) RetryRequested?.Invoke(this, EventArgs.Empty); };
        Controls.Add(retry);
        if (preview)
        {
            heading.Text = L.T("Lista kroków spotkania");
            ShowActions();
        }
        Shown += (_, _) => { if (preview || finished) StopGlow(); };
        FormClosing += (_, e) =>
        {
            if (panel == null || e.CloseReason != CloseReason.UserClosing) return;
            e.Cancel = true;
            Hide();
        };
        glowTimer.Tick += (_, _) => Invalidate();
        RefreshRows();
        if (panel != null)
        {
            panel.LocationChanged += Align;
            panel.SizeChanged += Align;
            Load += Align;
            Align(null, EventArgs.Empty);
        }
    }

    internal void ToggleVisibility()
    {
        if (Visible) { Hide(); return; }
        reopened = true;
        Align(null, EventArgs.Empty);
        Show();
    }

    internal void HideAfterSuccess()
    {
        if (finished && !failed && !reopened && warning < 0) Hide();
    }

    internal void RefreshLanguage()
    {
        if (IsDisposed) return;
        L.Refresh(this);
        RefreshRows();
    }

    void ShowActions()
    {
        Height += (int)Math.Round(ClientSize.Width * 44.0 / 488);
        dismiss.Visible = true;
        retry.Visible = failed;
        Align(null, EventArgs.Empty);
    }

    internal static Point Placement(Rectangle anchor, Size window, Rectangle work, int gap)
    {
        int x = anchor.Left + (anchor.Width - window.Width) / 2;
        int y = anchor.Top - window.Height - gap;
        if (y < work.Top && anchor.Bottom + gap + window.Height <= work.Bottom) y = anchor.Bottom + gap;
        return new(Math.Clamp(x, work.Left, Math.Max(work.Left, work.Right - window.Width)),
            Math.Clamp(y, work.Top, Math.Max(work.Top, work.Bottom - window.Height)));
    }

    void Align(object? sender, EventArgs e)
    {
        if (panel == null || panel.IsDisposed || IsDisposed) return;
        var bounds = panel.WindowState == FormWindowState.Minimized ? panel.RestoreBounds : Native.VisibleBounds(panel.Handle);
        var work = Screen.FromRectangle(bounds).WorkingArea;
        Location = Placement(bounds, Size, work, LogicalToDeviceUnits(8));
    }

    internal void Report(string stage)
    {
        if (IsDisposed || finished) return;
        int index = Array.FindIndex(rows, row => row.Text == L.T(stage));
        if (index <= current) return;
        current = index;
        RefreshRows();
    }

    // Shows the remaining time on the board row; null returns to the normal step display.
    internal void ShowCountdown(string? text)
    {
        if (IsDisposed || finished || clock == text) return;
        clock = text;
        clockLabel.Text = text ?? ""; clockLabel.Visible = text != null;
        RefreshRows();
    }

    internal void MessageWarning() =>
        StepWarning(starting ? MeetingMessages.StartStep : MeetingMessages.StopStep, L.T("Nie potwierdzono wysłania wiadomości."));

    // One amber row per checklist; a later warning replaces the earlier marker.
    internal void StepWarning(string stage, string text)
    {
        if (IsDisposed || finished) return;
        int index = Array.FindIndex(rows, row => row.Text == L.T(stage));
        if (index < 0) return;
        warning = index;
        rows[index].Text = text;
        RefreshRows();
    }

    internal bool StoppedByUser { get; private set; }
    internal void Stopped()
    {
        Finish(false);
        StoppedByUser = true;
        heading.Text = L.T("Zatrzymane przez użytkownika"); heading.ForeColor = Amber;
        retry.Text = retry.AccessibleName = L.T("Kontynuuj rozpoczynanie");
        retry.Width = dismiss.Left - retry.Left - 24;
    }

    internal void Finish(bool success)
    {
        if (IsDisposed || finished) return;
        clock = null; clockLabel.Visible = false;
        finished = true;
        failed = !success;
        StopGlow();
        if (success)
        {
            current = rows.Length;
            heading.Text = L.T(starting ? "Spotkanie rozpoczęte" : "Tryb gotowości");
            heading.ForeColor = warning < 0 ? Green : Amber;
        }
        else
        {
            heading.Text = L.T("Nie ukończono wszystkich kroków");
            heading.Font = Theme.Font(12, FontStyle.Bold);
            heading.ForeColor = Red;
        }
        ShowActions();
        RefreshRows();
    }

    void RefreshRows()
    {
        counter.Text = $"{Completed} / {rows.Length}";
        counter.ForeColor = failed ? Red : warning >= 0 ? Amber : finished ? Green : Theme.Purple;
        for (int i = 0; i < rows.Length; i++)
        {
            var label = rows[i];
            if (i == warning)
            {
                label.ForeColor = Amber;
                label.BackColor = Theme.Bg;
                label.AccessibleName = "! " + label.Text;
                continue;
            }
            bool active = Waiting(i) || i == current && !Done(i);
            label.ForeColor = i > current && !Waiting(i) ? Theme.Muted : active && failed ? Red : Theme.Text;
            label.BackColor = active ? (failed ? Color.FromArgb(53, 32, 42) : Color.FromArgb(43, 40, 65)) : Theme.Bg;
            label.AccessibleName = (Done(i) ? "✓ " : active ? failed ? "× " : "… " : "") + label.Text + (Waiting(i) ? " " + clock : "");
        }
        AccessibleName = heading.Text + " " + counter.Text;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        // Use the actual layout scale, including Windows display scaling.
        // The labels may already be scaled by WinForms on this monitor.
        float s = ClientSize.Width / 488f, width = ClientSize.Width - 60 * s;
        using var track = new Pen(Color.FromArgb(54, 60, 77), 4 * s) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        g.DrawLine(track, 30*s, 68*s, 30*s + width, 68*s);
        if (current > 0)
        {
            track.Color = warning >= 0 ? Amber : finished && !failed ? Green : Theme.Purple;
            g.DrawLine(track, 30*s, 68*s, 30*s + width * Completed / rows.Length, 68*s);
        }
        clockLabel.BackColor = rows[0].BackColor;
        for (int i = 0; i < rows.Length; i++)
        {
            float r = 10*s, x = rows[i].Left - r - 16*s, y = rows[i].Top + rows[i].Height / 2f;
            var ring = new RectangleF(x-r, y-r, 2*r, 2*r);
            using var pen = new Pen(Color.FromArgb(80, 90, 112), 1.6f*s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            if (i == warning)
            {
                pen.Color = Amber;
                g.DrawEllipse(pen, ring);
                pen.Width = 2.4f*s;
                g.DrawLine(pen, x, y-5*s, x, y+s);
                g.DrawLine(pen, x, y+5*s, x, y+5.1f*s);
            }
            else if (Done(i))
            {
                using var fill = new SolidBrush(Green);
                g.FillEllipse(fill, ring);
                pen.Color = Theme.Bg; pen.Width = 2*s;
                g.DrawLines(pen, new PointF[] { new(x-4*s, y), new(x-s, y+3*s), new(x+4.5f*s, y-3*s) });
            }
            else if (i == current || Waiting(i))
            {
                using var bg = new SolidBrush(rows[i].BackColor);
                g.FillRoundedRectangle(bg, new RectangleF(21*s, rows[i].Top, ClientSize.Width - 42*s, rows[i].Height), new SizeF(10*s, 10*s));
                pen.Color = failed ? Red : Theme.Purple; pen.Width = 2.4f*s;
                if (failed)
                {
                    g.DrawLine(pen, x-5*s, y-5*s, x+5*s, y+5*s);
                    g.DrawLine(pen, x+5*s, y-5*s, x-5*s, y+5*s);
                }
                else if (Waiting(i)) g.DrawEllipse(pen, ring);
                else g.DrawArc(pen, ring, (float)(glowClock.Elapsed.TotalMilliseconds * .3 % 360), 252);
            }
            else g.DrawEllipse(pen, ring);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && panel != null)
        {
            panel.LocationChanged -= Align;
            panel.SizeChanged -= Align;
        }
        base.Dispose(disposing);
    }
}
