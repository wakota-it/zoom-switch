using System.Diagnostics;
using System.Text;

namespace Ekran;

internal static class MeetingWorker
{
    internal static async Task Run(string command, Action<string> progress, CancellationToken token, TimeSpan? timeout = null, Action<string>? timing = null)
    {
        token.ThrowIfCancellationRequested();
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        start.ArgumentList.Add("--meeting-command"); start.ArgumentList.Add(command);
        using var process = Process.Start(start) ?? throw new InvalidOperationException(L.T("Nie udało się uruchomić sterowania Zoom."));
        string lastStage = "";
        using var overall = new CancellationTokenSource();
        long startedAt = Stopwatch.GetTimestamp();
        bool isChat = command is "chat-start" or "chat-end";
        if (isChat) overall.CancelAfter(TimeSpan.FromSeconds(90));
        if (timeout == null && command is ("start" or "stop")) overall.CancelAfter(TimeSpan.FromSeconds(90));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token, overall.Token);
        deadline.CancelAfter(timeout ?? TimeSpan.FromSeconds(35));
        var output = Task.Run(async () =>
        {
            while (await process.StandardOutput.ReadLineAsync() is string line)
            {
                if (line.StartsWith("@timing ", StringComparison.Ordinal)) { timing?.Invoke(line[8..]); continue; }
                if (isChat && line is ("@sending" or "@sent"))
                {
                    deadline.CancelAfter(TimeSpan.FromSeconds(line == "@sent" ? 40 : 20));
                    timing?.Invoke($"{Stopwatch.GetElapsedTime(startedAt).TotalMilliseconds:F0} ms: {line}");
                }
                // A slow host-tools pane must not consume the time needed by
                // the later confirmation dialog. Keep an overall hard limit.
                if (timeout == null && command is ("start" or "stop") && line != lastStage)
                    deadline.CancelAfter(TimeSpan.FromSeconds(35));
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
        if (command is "chat-start" or "chat-end")
        {
            try
            {
                var settings = Settings.Load();
                bool first = command == "chat-start";
                if (!settings.Messages.Enabled(first)) return 2;
                var message = settings.Messages.Render(first, settings.Schedule.LeadMinutes);
                Task.Run(() => new MeetingControls(CancellationToken.None).SendAnnouncement(message, marker =>
                {
                    Console.WriteLine(marker); Console.Out.Flush();
                })).GetAwaiter().GetResult();
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
        }
        if (command is not ("start" or "stop" or "probe" or "probe-audio-menu" or "probe-join" or "probe-home" or "probe-jw" or "test-join-input" or "test-join-options" or "test-jw-cycle" or "open-join" or "open-jw" or "prepare-jw" or "apply-layout" or "open-participants" or "open-startup-panels" or "quick-start")) return 2;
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
                if (command == "open-participants") { new MeetingControls(CancellationToken.None).EnsureParticipantsOpen(); Console.WriteLine("PARTICIPANTS_PANEL_READY"); return; }
                if (command == "open-startup-panels") { var panels = new MeetingControls(CancellationToken.None); panels.PrepareStartupPanels(); panels.VerifyDockedPanels(); Console.WriteLine("STARTUP_PANELS_READY"); Console.WriteLine("DIVIDER_DRAG " + panels.FitHostTools()); return; }
                if (command == "probe-audio-menu") { new MeetingControls(CancellationToken.None, Console.WriteLine).ProbeAudioMenu(); return; }
                if (command == "quick-start") { QuickStart.Launch(Settings.Load(), Console.WriteLine, CancellationToken.None); return; }
                var elapsed = Stopwatch.StartNew();
                var controls = new MeetingControls(CancellationToken.None, stage =>
                {
                    Console.WriteLine(stage);
                    if (command is "start" or "stop") Console.WriteLine($"@timing {elapsed.ElapsedMilliseconds} ms: {stage}");
                    Console.Out.Flush();
                });
                if (command == "probe") controls.Probe();
                else { controls.SetMode(command == "start"); Console.WriteLine($"@timing {elapsed.ElapsedMilliseconds} ms: MEETING_MODE_CONFIRMED"); }
            }).GetAwaiter().GetResult();
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}
