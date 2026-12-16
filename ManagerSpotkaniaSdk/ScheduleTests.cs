namespace Ekran;

internal static class ScheduleTests
{
    internal static void Run(Action<bool, string> check)
    {
        var boardMeeting = new ScheduledMeeting("weekday:x", new DateTime(2026, 12, 15, 18, 30, 0), new DateTime(2026, 12, 15, 18, 27, 0));
        check(BoardTimeline.Show(boardMeeting.StartAt, boardMeeting), "board shows from the automatic start");
        check(BoardTimeline.Show(new DateTime(2026, 12, 15, 18, 29, 0), boardMeeting), "board shows after a restart during the countdown");
        check(!BoardTimeline.Show(new DateTime(2026, 12, 15, 18, 30, 10), boardMeeting), "no board after the meeting time");
        var zeroLead = boardMeeting with { StartAt = boardMeeting.MeetingAt };
        check(!BoardTimeline.Show(zeroLead.StartAt, zeroLead), "no board with zero lead time");
        var msgs = new MeetingMessages { Language = "pl" };
        check(msgs.RenderBoard(3) == "Spotkanie rozpocznie się już wkrótce. Mikrofony zostaną wyłączone na czas trwania wydarzenia. Życzymy miłego odbioru.", "default Polish board text");
        msgs.UpdateBoard("pl", MeetingMessages.DefaultBoard("pl")); check(!msgs.Templates.ContainsKey("pl-board"), "default board text is not stored");
        msgs.UpdateBoard("pl", "Za {minuty} start"); check(msgs.RenderBoard(1) == "Za 1 minutę start", "custom board text renders minutes");
        var primary = new Rectangle(0, 0, 3072, 1728);
        check(CountdownBoard.Placement(new Rectangle(1000, 0, 2072, 1680), primary) == new Rectangle(1396, 480, 1280, 720), "board centered under Zoom meeting window");
        check(CountdownBoard.Placement(null, primary) == new Rectangle(0, 0, 1280, 720), "board in primary corner without Zoom window");
        check(CountdownBoard.Placement(new Rectangle(-1360, 0, 1360, 768), primary) == new Rectangle(0, 0, 1280, 720), "Zoom on another screen falls back to primary");
        var withChat = new MeetingMessages { AtStart = true };
        var boardSteps = withChat.Steps(true, board: true);
        check(boardSteps[0] == "Plansza z odliczaniem" && boardSteps[1] == MeetingMessages.StartStep && boardSteps[2] == MeetingControls.StartSteps[0] && boardSteps[^1] == MeetingControls.StartSteps[^1], "board checklist order");
        check(withChat.Steps(true)[0] == MeetingMessages.StartStep, "manual start checklist unchanged");
        check(new MeetingMessages().Steps(true, board: true)[1] == MeetingControls.StartSteps[0], "board checklist without chat: muting waits for the meeting time");
        check(System.Text.Json.JsonSerializer.Deserialize<Settings>("{}")!.Schedule.Board == false, "board is off for existing settings");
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
        var once = new MeetingScheduleSettings { Enabled = true, Weekday = DayOfWeek.Tuesday, Weekend = DayOfWeek.Sunday, WeekdayTime = "18:30", WeekendTime = "11:00", LeadMinutes = 10,
            OneTime = [new DateTime(2026, 12, 17, 10, 0, 0), new DateTime(2026, 12, 15, 10, 0, 0), new DateTime(2026, 12, 15, 18, 30, 0)] };
        check(once.Due(new DateTime(2026, 12, 17, 9, 50, 0)).Single() is { Key: "once:2026-12-17_10:00", MeetingAt.Hour: 10 }, "a one-time meeting starts on its own date and hour");
        check(!once.Due(new DateTime(2026, 12, 18, 9, 50, 0)).Any() && !once.Due(new DateTime(2026, 12, 17, 9, 49, 0)).Any(), "a one-time meeting runs only on its date after the lead time");
        check(once.Due(new DateTime(2026, 12, 15, 9, 50, 0)).Count() == 1 && once.Due(new DateTime(2026, 12, 15, 18, 20, 0)).Count() == 1, "a one-time meeting and the regular one both run on the same day");
        check(once.UpcomingToday(new DateTime(2026, 12, 15, 8, 0, 0)) == new DateTime(2026, 12, 15, 10, 0, 0) && once.UpcomingToday(new DateTime(2026, 12, 15, 11, 0, 0)) == new DateTime(2026, 12, 15, 18, 30, 0)
            && once.UpcomingToday(new DateTime(2026, 12, 17, 8, 0, 0)) == new DateTime(2026, 12, 17, 10, 0, 0), "the panel counts down to the nearest regular or one-time meeting today");
        check(System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(new Settings { Schedule = once }))!.Schedule.OneTime.Count == 3
            && System.Text.Json.JsonSerializer.Deserialize<Settings>("{}")!.Schedule.OneTime.Count == 0, "one-time meetings survive a settings round trip and start empty");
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
