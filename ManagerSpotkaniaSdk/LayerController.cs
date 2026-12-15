namespace Ekran;

internal sealed class LayerController : IDisposable
{
    readonly bool demo;
    readonly Dictionary<nint, (Target Target, bool Topmost)> originals = new();
    readonly SharingGuard sharing = new();
    public bool ZoomLocked => !demo && sharing.Locked;
    public bool SharePickerOpen => !demo && sharing.PickerOpen;
    public string ZoomLockMessage => L.T(PreserveMonitorContents
        ? "Udostępniasz cały monitor prezentacji."
        : "Podczas udostępniania Zoom jest zablokowany. Na ekranie prezentacji pozostaje JW Library.");
    public Source Selected { get; private set; }
    public bool Confirmed { get; private set; }
    public Pair Pair { get; private set; } = new(null, null, L.T("Wyszukuję dodatkowe okna…"));
    public Screen? Screen { get; private set; }
    public string Message { get; private set; } = "";
    public bool Paused { get; set; }
    public bool PreserveMonitorContents { get; set; }
    public LayerController(bool demo) { this.demo = demo; }
    public void Scan(Settings settings)
    {
        Screen = System.Windows.Forms.Screen.AllScreens.FirstOrDefault(s => !s.Primary && s.DeviceName == settings.Monitor)
            ?? (settings.Monitor == "" ? System.Windows.Forms.Screen.AllScreens.FirstOrDefault(s => !s.Primary) : null);
        var windows = Native.Windows();
        if (!demo) sharing.Scan(windows);
        Pair = Finder.Find(Screen, demo, windows);
        Message = Pair.Message;
        if (ZoomLocked && !PreserveMonitorContents)
        {
            if (Pair.Library is Target library && Screen != null && library.Safe(Screen, demo) && Native.IsWindowVisible(library.Handle) && !Native.IsIconic(library.Handle))
            {
                if (Selected != Source.Library) { Selected = Source.Library; Apply(); }
            }
            else if (Selected == Source.Zoom) Release();
        }
    }
    public bool CanSelect(Source source, out string error)
    {
        if (!demo) sharing.Scan(Native.Windows());
        if (source == Source.Zoom && ZoomLocked) { error = ZoomLockMessage; return false; }
        var wanted = Pair.Get(source);
        if (Screen == null || wanted == null) { error = Pair.Message; return false; }
        if (!wanted.Safe(Screen, demo)) { error = L.T("Układ okien się zmienił. Sprawdź drugi monitor i spróbuj ponownie."); return false; }
        if (!Native.IsWindowVisible(wanted.Handle) || Native.IsIconic(wanted.Handle) || Native.Cloaked(wanted.Handle)) { error = L.T("Wybrane okno jest ukryte lub zminimalizowane. Przywróć je na drugim monitorze."); return false; }
        error = ""; return true;
    }
    public Source VisibleSource()
    {
        var order = Native.Windows();
        var j = Pair.Library == null ? -1 : order.IndexOf(Pair.Library.Handle);
        var z = Pair.Zoom == null ? -1 : order.IndexOf(Pair.Zoom.Handle);
        return j >= 0 && (z < 0 || j < z) ? Source.Library : Source.Zoom;
    }
    public bool Select(Source source)
    {
        if (!CanSelect(source, out string error)) { Message = error; return false; }
        Selected = source; Paused = false; PreserveMonitorContents = false;
        return Apply();
    }
    void Remember(Target target)
    {
        if (originals.TryGetValue(target.Handle, out var existing) && existing.Target.Pid == target.Pid && existing.Target.Class == target.Class) return;
        originals[target.Handle] = (target, Native.Topmost(target.Handle));
    }
    bool Apply()
    {
        if (Screen == null || Pair.Get(Selected) is not Target wanted || !wanted.Safe(Screen, demo)) return false;
        Remember(wanted);
        bool otherOk = true;
        if (Pair.Other(Selected) is Target other && other.Safe(Screen, demo))
        { Remember(other); otherOk = Native.Layer(other.Handle, false); }
        Confirmed = false;
        bool ok = Native.Raise(wanted.Handle) && otherOk;
        Message = ok ? (Selected == Source.Library ? L.T("Na wierzchu: JW Library") : L.T("Na wierzchu: Zoom")) : L.T("Windows nie pozwolił zmienić warstwy okna. Sprawdź, czy obie aplikacje działają bez uprawnień administratora.");
        return ok;
    }
    public void Guard()
    {
        if (PreserveMonitorContents) return;
        Confirmed = false;
        if (Paused || Selected == Source.None || Screen == null) return;
        var wanted = Pair.Get(Selected);
        if (wanted == null || !wanted.Safe(Screen, demo)) return;
        var order = Native.Windows();
        bool visible = Native.IsWindowVisible(wanted.Handle) && !Native.IsIconic(wanted.Handle) && !Native.Cloaked(wanted.Handle);
        bool covered = Rules.IsCovered(wanted.Handle, Screen.Bounds, Native.Layers(order, Screen.Bounds));
        if (Rules.NeedsRepair(Selected, visible, Native.Topmost(wanted.Handle), covered)) Apply();
        Confirmed = visible && Native.Topmost(wanted.Handle) && !Rules.IsCovered(wanted.Handle, Screen.Bounds, Native.Layers(Native.Windows(), Screen.Bounds));
        if (!visible) Message = L.T("Wybrane okno zostało zminimalizowane lub ukryte. Przywróć je, aby było widoczne.");
        else if (!Confirmed) Message = L.T("Wysuwam wybrane okno…");
    }
    public void Release()
    {
        Selected = Source.None; Confirmed = false; PreserveMonitorContents = false;
        foreach (var item in originals.Values)
        {
            if (!item.Target.Alive || (item.Target.Source == Source.Zoom && Native.HasChild(item.Target.Handle, "ZPControlPanelClass"))) continue;
            Native.Layer(item.Target.Handle, item.Topmost);
        }
        originals.Clear(); Message = L.T("Wybór zwolniony. Możesz znów swobodnie zmieniać kolejność okien.");
    }
    public void Dispose() => Release();
}

internal sealed class FadeWindow : Form
{
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000 | 0x00000080 | 0x00000020; return p; } }
    public FadeWindow(Rectangle bounds)
    {
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
        StartPosition = FormStartPosition.Manual; Bounds = bounds; BackColor = Color.Black; Opacity = 0;
    }
    public async Task Animate(int duration, Action midpoint)
    {
        using var failSafe = new System.Threading.Timer(_ => { try { BeginInvoke(() => Close()); } catch { } }, null, 3000, Timeout.Infinite);
        Show(); Native.Layer(Handle, true);
        try
        {
            await Ramp(0, 1, duration / 2);
            midpoint();
            Native.Layer(Handle, true);
            await Task.Delay(45);
            await Ramp(1, 0, duration / 2);
        }
        finally { Close(); }
    }
    async Task Ramp(double from, double to, int ms)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (watch.ElapsedMilliseconds < ms && !IsDisposed)
        {
            Opacity = from + (to - from) * Rules.Ease(watch.Elapsed.TotalMilliseconds / ms);
            await Task.Delay(12);
        }
        if (!IsDisposed) Opacity = to;
    }
}
