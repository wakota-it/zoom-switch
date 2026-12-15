namespace Ekran;

// Edits the countdown board text in the message language chosen on the Messages tab.
internal sealed class BoardTextDialog : Form
{
    internal BoardTextDialog(MeetingMessages draft, int lead)
    {
        Text = L.T("Tekst planszy"); Icon = Theme.Icon(); ClientSize = new(460, 260); FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent; AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White; ForeColor = Color.FromArgb(27, 38, 57); Font = Theme.Font(10);
        var text = new TextBox { Location = new(20, 20), Size = new(420, 120), Multiline = true, ScrollBars = ScrollBars.Vertical, Text = draft.BoardTemplate(draft.Language), AccessibleName = L.T("Tekst planszy") };
        Controls.Add(text);
        Controls.Add(Theme.Label("{minuty} → " + MeetingMessages.Minutes(draft.Language, lead) + "   ·   {min} → " + lead, 20, 148, 420, 24, 9, Theme.Muted));
        var reset = new Button { Text = L.T("Domyślna"), Location = new(20, 205), Size = new(130, 32) };
        reset.Click += (_, _) => text.Text = MeetingMessages.DefaultBoard(draft.Language);
        var ok = new Button { Text = "OK", Location = new(230, 205), Size = new(100, 32), DialogResult = DialogResult.OK };
        var cancel = new Button { Text = L.T("Anuluj"), Location = new(340, 205), Size = new(100, 32), DialogResult = DialogResult.Cancel };
        text.TextChanged += (_, _) => ok.Enabled = !string.IsNullOrWhiteSpace(text.Text);
        Controls.AddRange([reset, ok, cancel]); AcceptButton = null; CancelButton = cancel;
        FormClosing += (_, _) => { if (DialogResult == DialogResult.OK) draft.UpdateBoard(draft.Language, text.Text.Trim()); };
    }
}
