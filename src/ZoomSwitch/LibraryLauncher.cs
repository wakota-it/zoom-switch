using System.Runtime.InteropServices;

namespace Ekran;

internal static class LibraryLauncher
{
    const string AppId = "WatchtowerBibleandTractSo.45909CDBADF3C_5rz59y55nfz3e!App";
    [ComImport, Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IApplicationActivationManager
    {
        [PreserveSig] int ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string appId, [MarshalAs(UnmanagedType.LPWStr)] string? arguments, uint options, out uint pid);
    }
    [DllImport("ole32.dll", PreserveSig = true)]
    static extern int CoCreateInstance(ref Guid clsid, nint outer, uint context, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IApplicationActivationManager manager);
    [DllImport("ole32.dll", PreserveSig = true)]
    static extern int CoAllowSetForegroundWindow([MarshalAs(UnmanagedType.IUnknown)] object manager, nint reserved);

    internal static void Launch()
    {
        IApplicationActivationManager? manager = null;
        try
        {
            var clsid = new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C");
            var iid = typeof(IApplicationActivationManager).GUID;
            // A short-lived worker must use LOCAL_SERVER so activation arguments
            // remain alive after the worker exits (Microsoft's usage guidance).
            Marshal.ThrowExceptionForHR(CoCreateInstance(ref clsid, 0, 4, ref iid, out manager));
            _ = CoAllowSetForegroundWindow(manager, 0);
            Marshal.ThrowExceptionForHR(manager.ActivateApplication(AppId, null, 0, out _));
        }
        catch (Exception e) { throw new InvalidOperationException(L.T("Nie udało się uruchomić JW Library.") + $" (0x{e.HResult:X8})", e); }
        finally { if (manager != null) Marshal.FinalReleaseComObject(manager); }
    }
    internal static bool IsOpen() => Native.Windows().Any(h => Native.IsWindowVisible(h) && !Native.IsIconic(h) && !Native.Cloaked(h) && Native.Title(h).Contains("JW Library", StringComparison.OrdinalIgnoreCase) && Native.Class(h) is "ApplicationFrameWindow" or "Windows.UI.Core.CoreWindow");
    internal static void LaunchReady(CancellationToken token)
    {
        Launch();
        int stable = 0;
        for (int i = 0; i < 50; i++)
        {
            token.ThrowIfCancellationRequested();
            bool ready = Native.Windows().Any(h => Native.IsWindowVisible(h) && !Native.IsIconic(h) && !Native.Cloaked(h) && Native.Title(h).Contains("JW Library", StringComparison.OrdinalIgnoreCase) && Native.Class(h) == "ApplicationFrameWindow" && Native.HasChild(h, "Windows.UI.Core.CoreWindow"));
            stable = ready ? stable + 1 : 0;
            if (stable >= 5) return;
            token.WaitHandle.WaitOne(150);
        }
        throw new InvalidOperationException(L.T("JW Library nie otworzyła okna. Uruchom ją ponownie."));
    }
    internal static void EnsureOpen(CancellationToken token)
    {
        for (int i = 0; i < 40; i++)
        {
            token.ThrowIfCancellationRequested();
            if (IsOpen()) return;
            token.WaitHandle.WaitOne(125);
        }
        throw new InvalidOperationException(L.T("JW Library nie otworzyła okna. Uruchom ją ponownie."));
    }
}
