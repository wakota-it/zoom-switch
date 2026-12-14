namespace Ekran;

internal static class ScheduleTests
{
    internal static void Run(Action<bool, string> check)
    {
        var plan = new MeetingScheduleSettings { Enabled = true, Weekday = DayOfWeek.Tuesday, Weekend = DayOfWeek.Sunday, WeekdayTime = "18:30", WeekendTime = "11:00", LeadMinutes = 10 };
        check(plan.Valid, "a complete two-day meeting plan is valid");
        check(!plan.Due(new DateTime(2026, 12, 15, 18, 19, 59)).Any(), "never start before the selected lead time");
        var due = plan.Due(new DateTime(2026, 12, 15, 18, 20, 0)).Single();
        check(due.StartAt == new DateTime(2026, 12, 15, 18, 20, 0) && due.MeetingAt.Hour == 18 && due.MeetingAt.Minute == 30, "dispatch at the chosen hour minus lead minutes");
        check(!plan.Due(new DateTime(2026, 12, 16, 18, 20, 0)).Any() && !plan.Due(new DateTime(2026, 12, 19, 10, 50, 0)).Any(), "never run on the other weekday or weekend day");
        check(plan.Due(new DateTime(2026, 12, 20, 10, 50, 0)).Count() == 1, "weekend has its own selected day and time");
        check(!plan.Due(new DateTime(2026, 12, 15, 18, 31, 0)).Any(), "do not start unexpectedly after a missed occurrence");
        plan.Enabled = false;
        check(!plan.Due(new DateTime(2026, 12, 15, 18, 20, 0)).Any(), "disabled automatic start makes no occurrence due");
        var weekday = new DateTime(2026, 12, 15, 18, 30, 0);
        var weekend = new DateTime(2026, 12, 20, 11, 0, 0);
        foreach (var meeting in new[] { weekday, weekend })
        {
            check(plan.UpcomingToday(meeting.Date.AddTicks(-1)) == null, "never show tomorrow's meeting");
            check(plan.UpcomingToday(meeting.Date) == meeting && plan.UpcomingToday(meeting.AddSeconds(-1)) == meeting, "show today's countdown until kickoff with automation off");
            check(plan.UpcomingToday(meeting) == null && plan.UpcomingToday(meeting.AddSeconds(1)) == null, "hide immediately at the scheduled hour");
        }
        var clock = new DateTime(2026, 12, 14, 12, 0, 0);
        check(MeetingScheduleSettings.Countdown(clock, clock.AddHours(25).AddSeconds(3)) == "1500:03", "countdown displays total minutes rather than wrapping at an hour or day");
        check(MeetingScheduleSettings.Countdown(clock, clock.AddMilliseconds(1200)) == "00:02" && MeetingScheduleSettings.Countdown(clock, clock.AddSeconds(-1)) == "00:00", "countdown rounds up fractional seconds and never goes negative");
        plan.Enabled = true; plan.WeekendTime = "";
        check(plan.UpcomingToday(weekday.Date) == null, "hide countdown until both meeting times are complete");
        check(!plan.Valid && !plan.Due(new DateTime(2026, 12, 15, 18, 20, 0)).Any(), "both times must be complete before automatic execution");
        plan.WeekendTime = "25:61";
        check(!plan.Valid, "reject impossible hours and minutes");
        plan.WeekendTime = "11:00"; plan.LeadMinutes = -1;
        check(!plan.Valid, "reject a negative lead time");
        plan.LeadMinutes = 0;
        check(plan.Due(new DateTime(2026, 12, 15, 18, 30, 45)).Count() == 1 && !plan.Due(new DateTime(2026, 12, 15, 18, 29, 59)).Any(), "zero lead time still has a one-minute timer dispatch window");
        plan.Weekday = DayOfWeek.Monday; plan.WeekdayTime = "00:05"; plan.LeadMinutes = 10;
        check(plan.UpcomingToday(new DateTime(2026, 12, 13, 23, 55, 0)) == null && plan.UpcomingToday(clock.Date) == clock.Date.AddMinutes(5), "cross-midnight automatic start does not show countdown on the preceding day");
        check(plan.Due(new DateTime(2026, 12, 13, 23, 55, 0)).Single().MeetingAt == new DateTime(2026, 12, 14, 0, 5, 0), "start on the previous calendar day when lead time crosses midnight");
        string folder = Path.Combine(Path.GetTempPath(), "ZoomScheduleTest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "ledger.json");
        try
        {
            var ledger = new MeetingScheduleLedger(path);
            check(ledger.Claim(due) && !ledger.Claim(due), "claim an occurrence only once in the running app");
            check(!new MeetingScheduleLedger(path).Claim(due), "do not repeat an automatic start after restarting the app or repeating a daylight-saving hour");
            File.WriteAllText(path, "not-json");
            bool rejected = false;
            try { _ = new MeetingScheduleLedger(path); } catch (System.Text.Json.JsonException) { rejected = true; }
            check(rejected, "a damaged ledger stops execution instead of forgetting prior starts");
        }
        finally { if (File.Exists(path)) File.Delete(path); Directory.Delete(folder); }
        var old = System.Text.Json.JsonSerializer.Deserialize<Settings>("{}")!;
        check(!old.Schedule.Enabled && old.Schedule.WeekdayTime == "", "old portable settings keep automatic camera and audio start disabled");
        check(old.MeetingControlEnabled, "existing configurations retain the meeting button by default");
        var hiddenControl = System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(new Settings { MeetingControlEnabled = false, Schedule = plan }))!;
        check(!hiddenControl.MeetingControlEnabled && hiddenControl.Schedule.Enabled && hiddenControl.Schedule.Due(new DateTime(2026, 12, 13, 23, 55, 0)).Any(), "hiding the meeting button preserves scheduled execution");
        var saved = System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(new Settings { Schedule = plan }))!;
        check(saved.Schedule.Valid && saved.Schedule.Enabled && saved.Schedule.WeekdayTime == "00:05" && saved.Schedule.LeadMinutes == 10, "both selected days, clock times and lead minutes survive a settings round trip");
    }
}
