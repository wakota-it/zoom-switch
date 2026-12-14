namespace Ekran;

internal static class NativeTests
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ShowWindow(nint hwnd, int command);
    sealed class TestWindow : Form
    {
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000000; return p; } }
        public TestWindow()
        {
            Text = "MANAGER SPOTKANIA native test";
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
            ShowWindow(target.Handle, 4); ShowWindow(otherApp.Handle, 4);
            Check(Native.IsWindowVisible(target.Handle) && Native.IsWindowVisible(otherApp.Handle), "fixtures have visible native windows without activating");
            using var check = new CheckBox { Text = "Native checked state fixture", AutoSize = true };
            target.Controls.Add(check); check.CreateControl();
            var accessible = LegacyAccessibility.Find(target.Handle, check.Text);
            Check(accessible != null && !accessible.Checked, "read unchecked MSAA state");
            accessible!.Invoke();
            Application.DoEvents();
            Check(accessible.Checked && check.Checked, "invoke MSAA checkbox without screen input");
            accessible.Invoke();
            Application.DoEvents();
            Check(!accessible.Checked && !check.Checked, "restore MSAA checkbox state");
            check.ThreeState = true; check.CheckState = CheckState.Indeterminate;
            bool mixedRejected = false;
            try { _ = accessible.Checked; } catch (NotSupportedException) { mixedRejected = true; }
            Check(mixedRejected, "never treat an indeterminate permission as confirmed disabled");
            check.CheckState = CheckState.Unchecked;
            Control parent = target;
            for (int i = 0; i < 20; i++)
            {
                var pane = new Panel { Size = new Size(200, 150) };
                parent.Controls.Add(pane); pane.CreateControl(); parent = pane;
            }
            var deepCheck = new CheckBox { Text = "Deep host-tools permission fixture", AutoSize = true };
            parent.Controls.Add(deepCheck); deepCheck.CreateControl();
            var deepAccessible = LegacyAccessibility.Find(target.Handle, deepCheck.Text);
            Check(deepAccessible != null && !deepAccessible.Checked, "find host-tools-style checkbox nested beyond fourteen accessibility levels");
            deepAccessible!.Invoke(); Application.DoEvents();
            Check(deepAccessible.Checked && deepCheck.Checked, "operate the deeply nested checkbox without searching another window");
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
            var targetBounds = Native.Bounds(target.Handle); var otherBounds = Native.Bounds(otherApp.Handle);
            Check(Native.Raise(otherApp.Handle) && Covered(), "simulate a newly opened topmost Zoom join dialog");
            Check(StartupWindows.KeepProgressVisible(target.Handle) && !Covered(), "progress protection raises an already-topmost loader over a competing dialog");
            Check(Native.Bounds(target.Handle) == targetBounds && Native.Bounds(otherApp.Handle) == otherBounds && Native.Topmost(otherApp.Handle), "progress repair preserves both window positions and the other window's topmost flag");
            Check(StartupWindows.KeepProgressVisible(target.Handle) && !Covered(), "stable progress remains above the dialog");
            foreach (var language in new[] { "pl", "en", "ru", "lt" })
            {
                L.Set(language);
                foreach (bool start in new[] { true, false })
                {
                    var steps = start ? MeetingControls.StartSteps : MeetingControls.StopSteps;
                    using var checklist = new MeetingProgress(start, null);
                    checklist.StartPosition = FormStartPosition.Manual;
                    checklist.Location = new(-30000, -30000);
                    checklist.Show();
                    var labels = checklist.Controls.OfType<Label>().Skip(2).ToArray();
                    for (int i = 0; i < steps.Length; i++)
                    {
                        checklist.Report(L.T(steps[i]));
                        Check(labels.Count(l => l.AccessibleName!.StartsWith("✓")) == i &&
                            labels[i].AccessibleName!.StartsWith("…"), "only earlier completed actions are checked");
                    }
                    checklist.Finish(start);
                    checklist.Report(L.T(steps[0]));
                    Check(start ? labels.All(l => l.AccessibleName!.StartsWith("✓")) : labels[^1].AccessibleName!.StartsWith("×"),
                        "late reports cannot replace confirmed success or mark a failed action as complete");
                    int attempts = 0;
                    checklist.RetryRequested += (_, _) => attempts++;
                    var retry = checklist.Controls.OfType<Button>().Single(b => b.Text == L.T("Spróbuj ponownie"));
                    var close = checklist.Controls.OfType<Button>().Single(b => b.Text == L.T("Zamknij"));
                    Check(retry.Visible == !start && close.Visible && retry.Right < close.Left && retry.Top >= labels[^1].Bottom,
                        "localized retry appears only on failure, without overlapping rows or close");
                    checklist.ToggleVisibility();
                    Check(!checklist.Visible && !checklist.IsDisposed, "hiding keeps the last checklist");
                    checklist.ToggleVisibility();
                    Check(checklist.Visible && attempts == 0 && retry.Visible == !start, "reopen without executing a meeting command");
                    checklist.EnableRetry(false); retry.PerformClick();
                    Check(attempts == 0, "busy or unavailable meetings block retry");
                    checklist.EnableRetry(true); retry.PerformClick();
                    Check(attempts == (start ? 0 : 1), "only a failed checklist can request one retry");
                    var chat = new MeetingMessages { AtStart = true, AtEnd = true };
                    using var announced = new MeetingProgress(start, null, messages: chat);
                    foreach (var step in chat.Steps(start))
                    {
                        announced.Report(L.T(step));
                        if (step == MeetingMessages.StartStep || step == MeetingMessages.StopStep) announced.MessageWarning();
                    }
                    announced.Finish(true);
                    var withChat = announced.Controls.OfType<Label>().Skip(2).ToArray();
                    Check(withChat.Length == steps.Length + 1 && withChat.Count(l => l.AccessibleName!.StartsWith("✓")) == steps.Length &&
                        withChat[start ? 0 : steps.Length].AccessibleName!.StartsWith("!") &&
                        announced.AccessibleName!.EndsWith(start ? "6 / 7" : "3 / 4"), "missing chat is never reported as a successful send");
                }
            }
            Console.WriteLine($"PASS: {checks} native window checks. Only off-screen test windows were changed.");
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
        finally { otherApp.Close(); target.Close(); }
    }
}
