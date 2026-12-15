using System.Diagnostics;
using System.Text;

namespace Ekran;

internal static class MeetingWorker
{
    internal static async Task Run(string command, Action<string> progress, CancellationToken token, TimeSpan? timeout = null, Action<string>? timing = null)
    {
        token.ThrowIfCancellationRequested();
        if (command is "start" or "stop" or "chat-start" or "chat-end")
        {
            bool chat = command.StartsWith("chat-", StringComparison.Ordinal);
            var settings = chat ? Settings.Load() : null;
            bool opening = command == "chat-start";
            if (settings is not null && !settings.Messages.Enabled(opening)) return;
            var payload = settings?.Messages.Render(opening, settings.Schedule.LeadMinutes) ?? "";
            await ZoomSdk.Run(chat ? "chat" : command, payload, progress, token, timing).ConfigureAwait(false);
            return;
        }
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        start.ArgumentList.Add("--meeting-command"); start.ArgumentList.Add(command);
        using var process = Process.Start(start) ?? throw new InvalidOperationException(L.T("Nie udało się uruchomić sterowania Zoom."));
        string lastStage = "";
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(timeout ?? TimeSpan.FromSeconds(35));
        var output = Task.Run(async () =>
        {
            while (await process.StandardOutput.ReadLineAsync() is string line)
            {
                if (line.StartsWith("@timing ", StringComparison.Ordinal)) { timing?.Invoke(line[8..]); continue; }
                lastStage = line; progress(line);
            }
        });
        var errors = process.StandardError.ReadToEndAsync();
        using var stop = deadline.Token.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(); }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
        });
        try
        {
            await process.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
            deadline.Token.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException)
        {
            // Only our dedicated worker is terminated. Never terminate Zoom or JW Library.
            await process.WaitForExitAsync().ConfigureAwait(false); await output.ConfigureAwait(false); await errors.ConfigureAwait(false);
            if (token.IsCancellationRequested) throw new OperationCanceledException(token);
            throw new TimeoutException(L.T("Zoom nie odpowiedział na czas. Sprawdź jego ustawienia przed ponowną próbą.") + (lastStage.Length == 0 ? "" : " " + lastStage));
        }
        await output.ConfigureAwait(false);
        string error = (await errors.ConfigureAwait(false)).Trim();
        if (process.ExitCode != 0) throw new InvalidOperationException(error.Length == 0 ? L.T("Zoom nie potwierdził wykonania poleceń.") : error);
    }

    internal static int Execute(string command)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (command == "test") { Console.WriteLine("worker-test"); return 0; }
        if (command == "test-timeout") { Console.WriteLine("worker-test"); Thread.Sleep(5000); return 0; }
        if (command is not ("probe" or "probe-audio-menu" or "probe-join" or "probe-home" or "probe-jw" or "test-join-input" or "test-join-options" or "test-jw-cycle" or "open-join" or "open-jw" or "prepare-jw" or "apply-layout" or "open-participants" or "open-polls" or "probe-more" or "probe-panes" or "open-startup-panels" or "open-share-picker" or "quick-start" or "arrange-windows" or "arrange-zoom")) return 2;
        try
        {
            Task.Run(() =>
            {
                if (command == "probe-join") { QuickStart.ProbeJoin(Console.WriteLine); return; }
                if (command == "probe-jw") { LibraryPresentation.Probe(Console.WriteLine); return; }
                if (command == "open-jw") { LibraryLauncher.Launch(); LibraryLauncher.EnsureOpen(CancellationToken.None); Console.WriteLine("JW_WINDOW_CONFIRMED"); return; }
                if (command == "prepare-jw") { LibraryLauncher.LaunchReady(CancellationToken.None); LibraryPresentation.Prepare(Settings.Load(), CancellationToken.None); Console.WriteLine("JW_PRESENTATION_READY"); return; }
                if (command == "test-jw-cycle") { LibraryPresentation.TestCycle(Settings.Load(), CancellationToken.None); Console.WriteLine("JW_CYCLE_CONFIRMED"); return; }
                if (command == "apply-layout") { StartupWindows.PrepareSecondaryZoom(Settings.Load(), CancellationToken.None); StartupWindows.ArrangePrimary(CancellationToken.None); Native.NotifyPanelStartup(ready: true); Console.WriteLine("WINDOW_LAYOUT_CONFIRMED"); return; }
                if (command == "probe-home") { QuickStart.ProbeHomeLookup(Console.WriteLine); return; }
                if (command == "test-join-input") { QuickStart.TestJoinInput(Console.WriteLine); return; }
                if (command == "test-join-options") { QuickStart.TestJoinOptions(Console.WriteLine); return; }
                if (command == "open-join") { Console.WriteLine(QuickStart.OpenJoinFromHome() ? "JOIN_DIALOG_REQUESTED" : "JOIN_BUTTON_NOT_FOUND"); return; }
                if (command == "probe-panes") { new MeetingControls(CancellationToken.None, Console.WriteLine).ProbePanes(); return; }
                if (command == "probe-more") { new MeetingControls(CancellationToken.None, Console.WriteLine).ProbeMoreMenu(); return; }
                if (command == "open-polls") { new MeetingControls(CancellationToken.None).OpenPolls(); Console.WriteLine("POLLS_OPEN"); return; }
                if (command == "open-participants") { new MeetingControls(CancellationToken.None).EnsureParticipantsOpen(); Console.WriteLine("PARTICIPANTS_PANEL_READY"); return; }
                if (command == "open-share-picker") { new MeetingControls(CancellationToken.None).OpenSharePicker(); return; }
                if (command == "open-startup-panels") { var panels = new MeetingControls(CancellationToken.None); panels.PrepareStartupPanels(); panels.VerifyDockedPanels(); Console.WriteLine("STARTUP_PANELS_READY"); Console.WriteLine("DIVIDER_DRAG " + panels.FitHostTools()); return; }
                if (command == "probe-audio-menu") { new MeetingControls(CancellationToken.None, Console.WriteLine).ProbeAudioMenu(); return; }
                if (command == "arrange-zoom") { QuickStart.ArrangeWindows(Settings.Load(), Console.WriteLine, CancellationToken.None, zoomOnly: true); return; }
                if (command == "arrange-windows") { QuickStart.ArrangeWindows(Settings.Load(), Console.WriteLine, CancellationToken.None); return; }
                if (command == "quick-start") { QuickStart.Launch(Settings.Load(), Console.WriteLine, CancellationToken.None); return; }
                new MeetingControls(CancellationToken.None, Console.WriteLine).Probe();
            }).GetAwaiter().GetResult();
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}
