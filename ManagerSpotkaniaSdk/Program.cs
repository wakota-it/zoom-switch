using System.Text.Json;

namespace Ekran;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--meeting-command") { ApplicationConfiguration.Initialize(); L.Set(Settings.Load().Language); return MeetingWorker.Execute(args[1]); }
        if (args.Contains("--self-test")) return Tests.Run();
        if (args.Contains("--native-test")) { ApplicationConfiguration.Initialize(); return NativeTests.Run(); }
        L.Set(Settings.Load().Language);
        ApplicationConfiguration.Initialize();
        if (args.Contains("--startup-preview")) { using var preview = new QuickStartForm(Settings.Load(), preview: true); Application.Run(preview); return 0; }
        if (args.Contains("--meeting-preview"))
        {
            L.Set(args.LastOrDefault());
            bool start = !args.Contains("--stop");
            using var preview = new MeetingProgress(start, null) { ShowInTaskbar = true };
            preview.Shown += async (_, _) =>
            {
                foreach (string step in start ? MeetingControls.StartSteps : MeetingControls.StopSteps)
                {
                    if (preview.IsDisposed) return;
                    preview.Report(L.T(step));
                    await Task.Delay(2400);
                }
                preview.Finish(!args.Contains("--error"));
                await Task.Delay(3000);
                if (!preview.IsDisposed) preview.Close();
            };
            Application.Run(preview); return 0;
        }
        if (args.Contains("--settings-preview"))
        {
            L.Set(args.LastOrDefault());
            using var preview = new SettingsForm(new Settings { Language = L.Language });
            preview.Text += " [preview]";
            if (args.Contains("--messages")) preview.ShowMessagesTab(); else preview.ShowMeetingsTab();
            preview.ShowDialog(); return 0;
        }
        using var mutex = new Mutex(true, "Local\\ManagerSpotkaniaSdk.Switcher.1", out bool first);
        bool quickStart = args.Contains("--quick-start");
        if (!first && !quickStart)
        {
            MessageBox.Show(L.T("MANAGER SPOTKANIA jest już uruchomiony. Otwórz go z paska zadań."), L.T("MANAGER SPOTKANIA"));
            return 0;
        }
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => MessageBox.Show(e.Exception.Message, L.T("MANAGER SPOTKANIA — błąd"));
        if (quickStart)
        {
            using var launchMutex = new Mutex(true, "Local\\ManagerSpotkaniaSdk.QuickStart.1", out bool launchFirst);
            if (!launchFirst) return 0;
            if (!first)
            {
                Native.NotifyPanelStartup(ready: false);
                using var launch = new QuickStartForm(Settings.Load());
                Application.Run(launch);
                Native.NotifyPanelStartup(ready: true, succeeded: launch.Succeeded);
                return 0;
            }
            using var panel = new MainForm(args.Contains("--demo"));
            using var startupCancellation = new CancellationTokenSource();
            panel.FormClosed += (_, _) => startupCancellation.Cancel();
            panel.Shown += async (_, _) =>
            {
                panel.BeginQuickStart();
                try
                {
                    bool succeeded = await StartupWindowHost.Run(Settings.Load(), startupCancellation.Token);
                    panel.CompleteQuickStart(succeeded);
                }
                catch (Exception e)
                {
                    panel.CompleteQuickStart(false);
                    if (!panel.IsDisposed) MessageBox.Show(panel, e.Message, L.T("MANAGER SPOTKANIA — błąd"));
                }
                finally { launchMutex.ReleaseMutex(); }
            };
            Application.Run(panel);
            return 0;
        }
        using var form = new MainForm(args.Contains("--demo"));
        Application.Run(form);
        return 0;
    }
}

internal enum Source { None, Library, Zoom }

internal sealed class Settings
{
    public string Language { get; set; } = "pl";
    public string Monitor { get; set; } = "";
    public bool Fade { get; set; } = true;
    public int Duration { get; set; } = 420;
    public bool HideZoomSelectionHints { get; set; } = true;
    public bool MinimizePanel { get; set; } = false;
    public bool PanelTopmost { get; set; } = false;
    public bool AutoSpotlight { get; set; } = true;
    public bool QuickStartEnabled { get; set; }
    public bool MeetingControlEnabled { get; set; } = true;
    public bool HostToolsPanel { get; set; } = true;
    public bool PollEnabled { get; set; }
    public int PollMinutes { get; set; } = 5;
    public string MeetingId { get; set; } = "";
    public string ProtectedMeetingPasscode { get; set; } = "";
    public MeetingScheduleSettings Schedule { get; set; } = new();
    public WindowLayout Windows { get; set; } = new();
    public bool MirrorCursor { get; set; }
    public bool MirrorPageOnly { get; set; }
    public MeetingMessages Messages { get; set; } = new();
    public uint HotkeyModifiers { get; set; }
    public uint HotkeyKey { get; set; }
    public uint ShareHotkeyModifiers { get; set; }
    public uint ShareHotkeyKey { get; set; }
    public List<ZoomAccountEntry> ZoomAccounts { get; set; } = [];
    public int ZoomAccount { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string ActiveClientId => (ZoomAccount >= 0 && ZoomAccount < ZoomAccounts.Count ? ZoomAccounts[ZoomAccount] : ZoomAccounts.FirstOrDefault())?.ClientId ?? "";
    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "ustawienia-sdk.json");
    public static Settings Load()
    {
        try
        {
            var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new();
            settings.Schedule ??= new();
            settings.Messages ??= new();
            settings.Messages.Templates ??= new();
            settings.ZoomAccounts ??= [];
            ZoomOAuth.ClientId = settings.ActiveClientId;
            return settings;
        }
        catch { return new(); }
    }
    public void Save()
    {
        var temp = FilePath + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temp, FilePath, true);
    }
}

internal static class Rules
{
    public static bool IsSelectionHintClass(string name) => name is "ZMonitorNumberIndicator" or "MonitorNumberIndicatorWnd" or "AVMonitorNumberIndicatorWnd";
    public static Source Toggle(Source chosen, Source visible) =>
        (chosen == Source.None ? visible : chosen) == Source.Library ? Source.Zoom : Source.Library;
    public static bool NeedsRepair(Source chosen, bool wantedVisible, bool wantedTopmost, bool covered) =>
        chosen != Source.None && wantedVisible && (!wantedTopmost || covered);
    public static bool IsCovered(nint selected, Rectangle display, IEnumerable<LayerWindow> windows)
    {
        foreach (var window in windows)
        {
            if (window.Handle == selected) return false;
            if (window.Rendered && window.Bounds.IntersectsWith(display)) return true;
        }
        return false;
    }
    public static Source DuringSharing(Source requested, bool locked) => locked ? Source.Library : requested;
    public static bool IsValidHotkey(uint modifiers, uint key) =>
        key != 0 && key is not (16 or 17 or 18 or 91 or 92) && (modifiers & 1) + (modifiers & 2) + (modifiers & 4) != 0 && (modifiers & 8) == 0;
    public static double Ease(double t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
}

internal readonly record struct LayerWindow(nint Handle, Rectangle Bounds, bool Rendered);
