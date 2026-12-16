using System.Globalization;
using System.Text.Json;

namespace Ekran;

internal sealed class MeetingScheduleSettings
{
    public bool Enabled { get; set; }
    public DayOfWeek Weekday { get; set; } = DayOfWeek.Monday;
    public DayOfWeek Weekend { get; set; } = DayOfWeek.Saturday;
    public string WeekdayTime { get; set; } = "";
    public string WeekendTime { get; set; } = "";
    public int LeadMinutes { get; set; } = 5;
    public bool Board { get; set; }
    public bool ManualStart { get; set; }
    public bool MeetingTimer { get; set; }
    public List<DateTime> OneTime { get; set; } = new();
    internal static string Elapsed(TimeSpan time) => $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}";
    internal static bool Time(string? value, out TimeOnly time) => TimeOnly.TryParseExact(value?.Trim() ?? "", "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    internal bool Valid => Enum.IsDefined(Weekday) && Weekday is not (DayOfWeek.Saturday or DayOfWeek.Sunday)
        && Weekend is DayOfWeek.Saturday or DayOfWeek.Sunday && LeadMinutes is >= 0 and <= 1440
        && Time(WeekdayTime, out _) && Time(WeekendTime, out _);
    internal DateTime? UpcomingToday(DateTime now)
    {
        if (!Valid) return null;
        Time(now.DayOfWeek == Weekday ? WeekdayTime : WeekendTime, out var time);
        var meeting = now.DayOfWeek == Weekday || now.DayOfWeek == Weekend ? now.Date.Add(time.ToTimeSpan()) : DateTime.MinValue;
        return OneTime.Append(meeting).Where(m => m.Date == now.Date && now < m).Order().Cast<DateTime?>().FirstOrDefault();
    }
    internal static string Countdown(DateTime now, DateTime meeting)
    {
        long seconds = Math.Max(0, (long)Math.Ceiling((meeting - now).TotalSeconds));
        return (seconds / 60).ToString("00", CultureInfo.InvariantCulture) + ":" + (seconds % 60).ToString("00", CultureInfo.InvariantCulture);
    }
    internal IEnumerable<ScheduledMeeting> Due(DateTime now)
    {
        if (!Enabled || !Valid) yield break;
        Time(WeekdayTime, out var weekdayTime); Time(WeekendTime, out var weekendTime);
        // Include tomorrow for a lead time crossing midnight and yesterday for
        // the one-minute dispatch window of an occurrence just before midnight.
        for (int offset = -1; offset <= 1; offset++)
        {
            var date = DateOnly.FromDateTime(now).AddDays(offset);
            bool weekday = date.DayOfWeek == Weekday;
            if (!weekday && date.DayOfWeek != Weekend) continue;
            var meeting = date.ToDateTime(weekday ? weekdayTime : weekendTime);
            var start = meeting.AddMinutes(-LeadMinutes);
            if (now >= start && now < meeting.AddMinutes(1))
                yield return new($"{(weekday ? "weekday" : "weekend")}:{meeting:yyyy-MM-dd_HH:mm}", meeting, start);
        }
        // A one-time meeting at a regular meeting's exact time is the same meeting.
        foreach (var meeting in OneTime.Where(m => now >= m.AddMinutes(-LeadMinutes) && now < m.AddMinutes(1)
            && !(m.DayOfWeek == Weekday && TimeOnly.FromDateTime(m) == weekdayTime) && !(m.DayOfWeek == Weekend && TimeOnly.FromDateTime(m) == weekendTime)))
            yield return new($"once:{meeting:yyyy-MM-dd_HH:mm}", meeting, meeting.AddMinutes(-LeadMinutes));
    }
}

internal readonly record struct ScheduledMeeting(string Key, DateTime MeetingAt, DateTime StartAt);

internal static class BoardTimeline
{
    // A board needs a lead time and some time left; participants are muted by the regular start at 0:00.
    internal static bool Show(DateTime now, ScheduledMeeting due) => now < due.MeetingAt && due.MeetingAt > due.StartAt;
}

internal sealed class MeetingScheduleLedger
{
    readonly string path;
    readonly List<string> attempts;
    internal MeetingScheduleLedger(string? path = null)
    {
        this.path = path ?? Path.Combine(AppContext.BaseDirectory, "harmonogram-sdk.json");
        // A corrupt/unreadable ledger must stop automatic execution, rather
        // than forgetting an attempt and turning audio/video on a second time.
        attempts = File.Exists(this.path)
            ? JsonSerializer.Deserialize<List<string>>(File.ReadAllText(this.path)) ?? throw new InvalidDataException("Invalid schedule ledger")
            : new();
    }
    internal bool Contains(ScheduledMeeting occurrence) => attempts.Contains(occurrence.Key);
    internal bool Claim(ScheduledMeeting occurrence)
    {
        if (Contains(occurrence)) return false;
        var next = attempts.Append(occurrence.Key).TakeLast(64).ToList();
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(next));
        File.Move(temporary, path, true);
        attempts.Clear(); attempts.AddRange(next);
        return true;
    }
}
