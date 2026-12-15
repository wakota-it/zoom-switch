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
        if (command is not ("open-polls" or "quick-start" or "arrange-windows" or "arrange-zoom")) return 2;
        try
        {
            Task.Run(() =>
            {
                if (command == "open-polls") { new MeetingControls(CancellationToken.None).OpenPolls(); Console.WriteLine("POLLS_OPEN"); return; }
                if (command == "arrange-zoom") { QuickStart.ArrangeWindows(Settings.Load(), Console.WriteLine, CancellationToken.None, zoomOnly: true); return; }
                if (command == "arrange-windows") { QuickStart.ArrangeWindows(Settings.Load(), Console.WriteLine, CancellationToken.None); return; }
                if (command == "quick-start") { QuickStart.Launch(Settings.Load(), Console.WriteLine, CancellationToken.None); return; }
            }).GetAwaiter().GetResult();
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}
