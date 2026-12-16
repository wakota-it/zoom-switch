namespace Ekran;

internal sealed class MeetingScheduleEditor : UserControl
{
    readonly CheckBox enabled;
    readonly ComboBox weekday, weekend;
    readonly MaskedTextBox weekdayTime, weekendTime;
    readonly NumericUpDown lead;
    readonly CheckBox board, manual, timer;
    readonly Label validation;
    readonly DateTimePicker onceDate;
    readonly MaskedTextBox onceTime;
    readonly ListBox onceList;
    List<DateTime> once;
    sealed record DayOption(DayOfWeek Day, string Text) { public override string ToString() => Text; }
    public MeetingScheduleEditor(MeetingScheduleSettings settings, Func<MeetingMessages>? messages = null)
    {
        BackColor = Color.White; ForeColor = Color.FromArgb(27, 38, 57); Font = Theme.Font(10); AccessibleName = L.T("Spotkania");
        AutoScaleMode = AutoScaleMode.Dpi; Size = new(476, 614); AutoScroll = true;
        enabled = new CheckBox { Text = L.T("Automatyczny start spotkania"), Location = new(24, 24), Size = new(426, 36), Font = Theme.Font(11, FontStyle.Bold), Checked = settings.Enabled };
        Controls.Add(enabled);
        AddText("Włączy Twoją kamerę, mikrofon i audio oraz wyciszy uczestników i zablokuje im włączanie mikrofonów.", 70, 67, 9);
        AddText("W tygodniu", 151, 29, 11, bold: true);
        weekday = DaySelector(new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday }, settings.Weekday, 187, L.T("W tygodniu"));
        weekdayTime = TimeField(settings.WeekdayTime, 187, L.T("W tygodniu") + " HH:mm");
        AddText("W weekend", 237, 29, 11, bold: true);
        weekend = DaySelector(new[] { DayOfWeek.Saturday, DayOfWeek.Sunday }, settings.Weekend, 273, L.T("W weekend"));
        weekendTime = TimeField(settings.WeekendTime, 273, L.T("W weekend") + " HH:mm");
        AddText("Jednorazowe spotkania", 323, 29, 11, bold: true);
        onceDate = new DateTimePicker { Location = new(24, 359), Size = new(245, 30), Format = DateTimePickerFormat.Short, AccessibleName = L.T("Jednorazowe spotkania") };
        Controls.Add(onceDate);
        onceTime = TimeField("", 359, L.T("Jednorazowe spotkania") + " HH:mm");
        var add = new Button { Text = L.T("Dodaj"), Location = new(24, 405), Size = new(120, 32) };
        var change = new Button { Text = L.T("Zapisz zmianę"), Location = new(154, 405), Size = new(170, 32) };
        var remove = new Button { Text = L.T("Usuń"), Location = new(334, 405), Size = new(116, 32) };
        onceList = new ListBox { Location = new(24, 447), Size = new(426, 110), IntegralHeight = false, AccessibleName = L.T("Jednorazowe spotkania") };
        Controls.AddRange(new Control[] { add, change, remove, onceList });
        once = settings.OneTime.Where(m => m > DateTime.Now).Distinct().ToList(); ShowOnce(null);
        add.Click += (_, _) => { if (PickedOnce() is DateTime m && !once.Contains(m)) { once.Add(m); ShowOnce(m); } };
        change.Click += (_, _) => { if (onceList.SelectedIndex >= 0 && PickedOnce() is DateTime m) { once[onceList.SelectedIndex] = m; once = once.Distinct().ToList(); ShowOnce(m); } };
        remove.Click += (_, _) => { if (onceList.SelectedIndex >= 0) { once.RemoveAt(onceList.SelectedIndex); ShowOnce(null); } };
        onceList.SelectedIndexChanged += (_, _) => { if (onceList.SelectedIndex >= 0) { onceDate.Value = once[onceList.SelectedIndex].Date; onceTime.Text = once[onceList.SelectedIndex].ToString("HH:mm"); } };
        AddText("Ile minut przed spotkaniem?", 578, 30, 11, bold: true);
        lead = new NumericUpDown { Location = new(24, 618), Size = new(110, 30), Minimum = 0, Maximum = 1440, Value = Math.Clamp(settings.LeadMinutes, 0, 1440), AccessibleName = L.T("Ile minut przed spotkaniem?"), Font = Theme.Font(11) };
        Controls.Add(lead);
        Controls.Add(new Label { Text = L.T("minut"), Location = new(145, 620), Size = new(270, 28), ForeColor = Color.FromArgb(75, 91, 112) });
        board = new CheckBox { Text = L.T("Plansza z odliczaniem"), Location = new(24, 670), Size = new(266, 30), Font = Theme.Font(10, FontStyle.Bold), Checked = settings.Board };
        var boardText = new Button { Text = L.T("Tekst planszy…"), Location = new(300, 670), Size = new(150, 30) };
        boardText.Click += (_, _) => { if (messages != null) { var owner = FindForm(); using var dialog = new BoardTextDialog(messages(), (int)lead.Value) { TopMost = owner?.TopMost == true }; dialog.ShowDialog(owner); } };
        Controls.Add(board); Controls.Add(boardText);
        manual = new CheckBox { Text = L.T("Manualne rozpoczęcie spotkania"), Location = new(48, 704), Size = new(402, 30), Checked = settings.ManualStart };
        Controls.Add(manual);
        AddText("Po odliczaniu zapyta, czy rozpocząć spotkanie.", 736, 24, 9, left: 48);
        AddText("Tylko przy automatycznym starcie z harmonogramu.", 766, 24, 9);
        void Follow() { board.Enabled = boardText.Enabled = enabled.Checked; manual.Enabled = enabled.Checked && board.Checked; }
        enabled.CheckedChanged += (_, _) => Follow(); board.CheckedChanged += (_, _) => Follow(); Follow();
        AddText("Godziny w formacie HH:mm, według czasu lokalnego komputera. Program i konferencja Zoom muszą być otwarte.", 804, 74, 9);
        validation = new Label { Location = new(24, 944), Size = new(426, 48), ForeColor = Color.FromArgb(174, 45, 59), Font = Theme.Font(9) };
        Controls.Add(validation);
        timer = new CheckBox { Text = L.T("Odliczanie czasu spotkania"), Location = new(24, 882), Size = new(426, 30), Font = Theme.Font(10, FontStyle.Bold), Checked = settings.MeetingTimer };
        Controls.Add(timer);
        AddText("Panel pokaże czas od rozpoczęcia spotkania.", 914, 24, 9);
    }
    DateTime? PickedOnce() => onceTime.MaskCompleted && MeetingScheduleSettings.Time(onceTime.Text, out var time) ? onceDate.Value.Date.Add(time.ToTimeSpan()) : null;
    void ShowOnce(DateTime? select)
    {
        once.Sort(); onceList.Items.Clear();
        foreach (var m in once) onceList.Items.Add($"{m:yyyy-MM-dd} ({L.T(DayNames[(int)m.DayOfWeek])}) {m:HH:mm}");
        onceList.SelectedIndex = select is DateTime chosen ? once.IndexOf(chosen) : -1;
    }
    static readonly string[] DayNames = { "Niedziela", "Poniedziałek", "Wtorek", "Środa", "Czwartek", "Piątek", "Sobota" };
    void AddText(string key, int top, int height, float size, bool bold = false, int left = 24) => Controls.Add(new Label
    {
        Text = L.T(key), Location = new(left, top), Size = new(450 - left, height), BackColor = Color.Transparent,
        ForeColor = bold ? ForeColor : Color.FromArgb(75, 91, 112), Font = Theme.Font(size, bold ? FontStyle.Bold : FontStyle.Regular)
    });
    ComboBox DaySelector(DayOfWeek[] days, DayOfWeek selected, int top, string caption)
    {
        var combo = new ComboBox { Location = new(24, top), Size = new(245, 30), DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = caption };
        foreach (var day in days) combo.Items.Add(new DayOption(day, L.T(DayNames[(int)day])));
        combo.SelectedIndex = Math.Max(0, Array.IndexOf(days, selected)); Controls.Add(combo); return combo;
    }
    MaskedTextBox TimeField(string value, int top, string caption)
    {
        var field = new MaskedTextBox("00:00") { Location = new(294, top), Size = new(156, 30), Text = value, Font = Theme.Font(12), TextAlign = HorizontalAlignment.Center, BorderStyle = BorderStyle.FixedSingle, BackColor = Color.White, ForeColor = ForeColor, AccessibleName = caption, Culture = System.Globalization.CultureInfo.InvariantCulture };
        Controls.Add(field); return field;
    }
    internal MeetingScheduleSettings Value => new()
    {
        Enabled = enabled.Checked, Weekday = ((DayOption)weekday.SelectedItem!).Day, Weekend = ((DayOption)weekend.SelectedItem!).Day,
        WeekdayTime = weekdayTime.MaskCompleted ? weekdayTime.Text : "", WeekendTime = weekendTime.MaskCompleted ? weekendTime.Text : "", LeadMinutes = (int)lead.Value, Board = board.Checked, ManualStart = manual.Checked, MeetingTimer = timer.Checked, OneTime = once.ToList()
    };
    internal bool ValidateSchedule()
    {
        bool valid = !enabled.Checked || Value.Valid;
        validation.Text = valid ? "" : L.T("Uzupełnij obie poprawne godziny i wybierz dni spotkań.");
        if (!valid) weekdayTime.Focus();
        return valid;
    }
}
