namespace Ekran;

internal sealed class MeetingMessagesEditor : UserControl
{
    readonly MeetingMessages draft;
    readonly ComboBox languages;
    readonly CheckBox start, end;
    readonly TextBox opening, closing;
    readonly Label error;
    internal MeetingMessagesEditor(Settings settings, Func<int> lead)
    {
        var saved = settings.Messages;
        draft = new() { Language = saved.Language, Templates = new(saved.Templates) };
        if (!MeetingMessages.Languages.Contains(draft.Language)) draft.Language = settings.Language;
        if (!MeetingMessages.Languages.Contains(draft.Language)) draft.Language = "pl";
        Size = new(476, 554); AutoScaleMode = AutoScaleMode.Dpi; BackColor = Color.White;
        ForeColor = Color.FromArgb(27, 38, 57); Font = Theme.Font(10);
        Controls.Add(Theme.Label(L.T("Język wiadomości"), 22, 23, 235, 30, 11, ForeColor, FontStyle.Bold));
        languages = new ComboBox { Location = new(265, 20), Size = new(185, 30), DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = L.T("Język wiadomości") };
        languages.Items.AddRange(["Polski", "English", "Русский", "Lietuvių"]);
        languages.SelectedIndex = Array.IndexOf(MeetingMessages.Languages, draft.Language);
        Controls.Add(languages);
        Controls.Add(Theme.Label(L.T("Wiadomości trafią do wszystkich na czacie Zoom."), 22, 62, 430, 42, 9, Theme.Muted));
        (start, opening) = Section(101, true, saved.AtStart, 126);
        var hint = Theme.Label("", 22, 273, 430, 46, 9, Theme.Muted);
        Controls.Add(hint);
        (end, closing) = Section(322, false, saved.AtEnd, 107);
        error = Theme.Label("", 22, 482, 430, 65, 9, Color.FromArgb(172, 44, 58));
        Controls.Add(error);
        void RefreshHint() => hint.Text = L.T("Wyprzedzenie z zakładki „Spotkania”") + Environment.NewLine + "{minuty} → " +
            MeetingMessages.Minutes(draft.Language, lead()) + "   ·   {min} → " + lead();
        void LoadText()
        {
            opening.Text = draft.Template(draft.Language, true);
            closing.Text = draft.Template(draft.Language, false);
            RefreshHint();
        }
        LoadText();
        languages.SelectedIndexChanged += (_, _) =>
        {
            SaveText(); draft.Language = MeetingMessages.Languages[languages.SelectedIndex]; LoadText();
        };
        VisibleChanged += (_, _) => { if (Visible) RefreshHint(); };
    }

    (CheckBox, TextBox) Section(int y, bool first, bool enabled, int height)
    {
        string title = L.T(first ? "Na początku spotkania" : "Na końcu spotkania");
        var check = new CheckBox { Text = title, Location = new(24, y), Size = new(292, 30), Font = Theme.Font(10, FontStyle.Bold), Checked = enabled };
        var field = new TextBox { Location = new(24, y + 36), Size = new(426, height), Multiline = true,
            AcceptsReturn = true, ScrollBars = ScrollBars.Vertical, AccessibleName = title, Font = Theme.Font(10) };
        var reset = Theme.Button(L.T("Domyślna"), 320, y, 130, 30);
        reset.Click += (_, _) => field.Text = MeetingMessages.Default(draft.Language, first);
        Controls.AddRange([check, reset, field]);
        return (check, field);
    }

    void SaveText()
    {
        draft.Update(draft.Language, true, opening.Text);
        draft.Update(draft.Language, false, closing.Text);
    }
    internal MeetingMessages Value => draft;
    internal bool ValidateMessages()
    {
        SaveText(); draft.AtStart = start.Checked; draft.AtEnd = end.Checked;
        bool valid = (!draft.AtStart || !string.IsNullOrWhiteSpace(opening.Text)) &&
            (!draft.AtEnd || !string.IsNullOrWhiteSpace(closing.Text));
        error.Text = valid ? "" : L.T("Uzupełnij treść zaznaczonych wiadomości.");
        return valid;
    }
}
