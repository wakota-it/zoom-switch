namespace Ekran;

internal static class NativeTests
{
    sealed class TestWindow : Form
    {
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000; return p; } }
        public TestWindow()
        {
            Text = "Zoom Switch native test";
            ShowInTaskbar = false; FormBorderStyle = FormBorderStyle.FixedToolWindow;
            StartPosition = FormStartPosition.Manual;
            Bounds = new(-30000, -30000, 320, 240);
        }
    }

    internal static int Run()
    {
        int checks = 0;
        void Check(bool success, string name) { if (!success) throw new Exception("FAIL: " + name); checks++; }
        using var target = new TestWindow();
        using var otherApp = new TestWindow();
        try
        {
            // Both fixtures stay off-screen and never activate. No user windows are modified.
            target.Show(); otherApp.Show();
            var display = Native.Bounds(target.Handle);
            List<nint> Order() => Native.Windows().Where(h => h == target.Handle || h == otherApp.Handle).ToList();
            bool Covered() => Rules.IsCovered(target.Handle, display, Native.Layers(Order(), display));
            Check(Native.Raise(target.Handle), "first raise accepted");
            Check(Native.Raise(otherApp.Handle), "foreign topmost fixture raised");
            Check(Covered(), "detect real topmost window covering target");
            Check(Native.Raise(target.Handle), "raise an already-topmost target accepted");
            Check(!Covered() && Order()[0] == target.Handle, "target really above other topmost window after one raise");
            Check(Native.Topmost(otherApp.Handle), "third-party topmost property is preserved");
            Check(Native.Raise(otherApp.Handle) && Covered(), "detect a later occlusion");
            otherApp.Hide();
            Check(!Covered(), "hidden fixture does not cause repeated raising");
            otherApp.Show(); Native.Raise(otherApp.Handle);
            Check(Native.Raise(target.Handle) && !Covered(), "raise again after competing window reappears");
            Console.WriteLine($"PASS: {checks} native window checks. Only off-screen test windows were changed.");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
        finally { otherApp.Close(); target.Close(); }
    }
}
