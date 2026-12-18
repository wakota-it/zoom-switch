using System.Diagnostics;
using System.Text;

namespace Ekran;

internal static class ZoomSdk
{
    internal const string Name = "MANAGER SPOTKANIA SDK";
    internal static string Title => L.T("MANAGER SPOTKANIA") + " SDK";

    internal static async Task Run(string action, string payload, Action<string> progress,
        CancellationToken cancellation, Action<string>? timing = null)
    {
        var executable = Path.Combine(AppContext.BaseDirectory, "ZoomSdk", "MeetingBridge.exe");
        if (!File.Exists(executable)) throw new InvalidOperationException("Brakuje folderu ZoomSdk w paczce Managera.");
        bool sharing = action == "share-presentation";
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(TimeSpan.FromSeconds(sharing ? 22 : 75));
        string token;
        try
        {
            timing?.Invoke("Checking Zoom authorization");
            token = await ZoomOAuth.AccessToken(deadline.Token).WaitAsync(deadline.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw Timeout(sharing);
        }
        var start = new ProcessStartInfo(executable)
        {
            WorkingDirectory = Path.GetDirectoryName(executable)!,
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        start.ArgumentList.Add(action);
        timing?.Invoke("Starting Zoom SDK helper");
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Nie udało się uruchomić Zoom Plugin SDK.");
        using var stop = deadline.Token.Register(() =>
        {
            try { if (!process.HasExited) process.Kill(); }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
        });
        var output = ReadEvents(process, action, progress, timing);
        var errors = process.StandardError.ReadToEndAsync();
        try
        {
            try
            {
                await process.StandardInput.WriteLineAsync(token.AsMemory(), deadline.Token).ConfigureAwait(false);
                await process.StandardInput.WriteAsync(payload.AsMemory(), deadline.Token).ConfigureAwait(false);
                process.StandardInput.Close();
            }
            catch (IOException) { }
            await process.WaitForExitAsync(deadline.Token).ConfigureAwait(false);
            await Task.WhenAll(output, errors).WaitAsync(deadline.Token).ConfigureAwait(false);
            deadline.Token.ThrowIfCancellationRequested();
            if (process.ExitCode != 0) throw new InvalidOperationException(Error(process.ExitCode));
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            throw Timeout(sharing);
        }
    }

    static TimeoutException Timeout(bool sharing) => new(sharing
        ? L.T("Zoom nie odpowiedział na czas. Sprawdź stan udostępniania w Zoom.")
        : "Zoom Plugin SDK nie odpowiedział na czas.");

    static async Task ReadEvents(Process process, string action, Action<string> progress, Action<string>? timing)
    {
        var steps = action == "start" ? MeetingControls.StartSteps : MeetingControls.StopSteps;
        while (await process.StandardOutput.ReadLineAsync().ConfigureAwait(false) is string line)
        {
            if (line.StartsWith("@timing ", StringComparison.Ordinal)) timing?.Invoke(line[8..]);
            else if (line.StartsWith("@step ", StringComparison.Ordinal) &&
                     int.TryParse(line.AsSpan(6), out int index) && index >= 0 && index < steps.Length)
                progress(L.T(steps[index]));
            else if (line is "@sending" or "@sent" or "@participants-open" or "@share-options-unconfirmed" or "@spotlight-failed" or "@spotlight-too-few" or "@spotlighted" or "@meeting-active") progress(line);
            else if (line == "@startup-media") progress(L.T("Sprawdzam rozłączenie audio i wyłączenie kamery…"));
            else if (line == "@startup-panels") progress(L.T("Otwieram panele uczestników i prowadzącego…"));
        }
    }

    static string Error(int code) => code switch
    {
        3 => "Zoom SDK nie połączył się z klientem. Sprawdź, czy Zoom Workplace jest otwarty i zalogowany na to samo konto.",
        5 => "Zoom SDK nie wykrył otwartego spotkania z uprawnieniami gospodarza.",
        6 => "Zoom SDK nie potwierdził zmiany ustawień spotkania.",
        7 => "Zoom SDK nie potwierdził uruchomienia spotkania.",
        8 => "Zoom SDK nie potwierdził wysyłki do wszystkich uczestników.",
        10 => L.T("Zoom SDK nie potwierdził rozłączenia dźwięku komputera."),
        11 => L.T("Zoom SDK nie potwierdził wyłączenia kamery."),
        12 => L.T("Zoom SDK nie potwierdził blokady mikrofonów uczestników po wyciszeniu."),
        13 => L.T("Monitor prezentacji nie jest już dostępny."),
        14 => L.T("Zoom nie zezwala teraz na rozpoczęcie udostępniania."),
        16 => L.T("Zoom nie potwierdził rozpoczęcia udostępniania ekranu."),
        17 => L.T("Sprawdź w Zoom, czy ekran jest nadal udostępniany."),
        _ => $"Zoom Plugin SDK zakończył polecenie z kodem {code}."
    };
}
