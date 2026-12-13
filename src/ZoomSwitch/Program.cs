using System.Text.Json;

namespace Ekran;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("--self-test")) return Tests.Run();
        L.Set(Settings.Load().Language);
        ApplicationConfiguration.Initialize();
        using var mutex = new Mutex(true, "Local\\Ekran.Portable.Switcher.1", out bool first);
        if (!first)
        {
            MessageBox.Show(L.T("Przełącznik ekranu jest już uruchomiony. Otwórz go z paska zadań."), L.T("Przełącznik ekranu"));
            return 0;
        }
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => MessageBox.Show(e.Exception.Message, L.T("Przełącznik — błąd"));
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
    public bool Guard { get; set; } = true;
    public bool HideZoomSelectionHints { get; set; } = true;
    public bool MinimizePanel { get; set; } = false;
    public uint HotkeyModifiers { get; set; }
    public uint HotkeyKey { get; set; }
    public static string FilePath => Path.Combine(AppContext.BaseDirectory, "ustawienia.json");
    public static Settings Load()
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new(); }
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
    public static bool NeedsRepair(Source chosen, bool wantedVisible, bool otherTopmost, bool wantedTopmost, bool wantedAbove) =>
        chosen != Source.None && wantedVisible && (otherTopmost || !wantedTopmost || !wantedAbove);
    public static bool IsValidHotkey(uint modifiers, uint key) =>
        key != 0 && key is not (16 or 17 or 18 or 91 or 92) && (modifiers & 1) + (modifiers & 2) + (modifiers & 4) != 0 && (modifiers & 8) == 0;
    public static double Ease(double t) { t = Math.Clamp(t, 0, 1); return t * t * (3 - 2 * t); }
}
