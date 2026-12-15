namespace Ekran;

internal static class StartupWindowHost
{
    internal static Task<bool> Run(Settings settings, CancellationToken token)
    {
        var result = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                using var form = new QuickStartForm(settings, externalCancellation: token);
                using var close = token.Register(() =>
                {
                    try { if (form.IsHandleCreated && !form.IsDisposed) form.BeginInvoke(() => form.Close()); }
                    catch (InvalidOperationException) { }
                });
                Application.Run(form);
                result.TrySetResult(form.Succeeded);
            }
            catch (Exception e) { result.TrySetException(e); }
        }) { IsBackground = true, Name = "MANAGER SPOTKANIA progress" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return result.Task;
    }
}
