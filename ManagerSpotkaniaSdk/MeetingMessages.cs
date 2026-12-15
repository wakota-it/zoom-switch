namespace Ekran;

internal sealed class MeetingMessages
{
    internal const string StartStep = "Wiadomość powitalna na czacie";
    internal const string StopStep = "Wiadomość końcowa na czacie";
    internal static readonly string[] Languages = ["pl", "en", "ru", "lt"];
    public bool AtStart { get; set; }
    public bool AtEnd { get; set; }
    public string Language { get; set; } = "";
    public Dictionary<string, string> Templates { get; set; } = new();
    internal bool Enabled(bool start) => start ? AtStart : AtEnd;
    internal static string Default(string lang, bool start) => (lang, start) switch
    {
        ("en", true) => "Dear sisters and brothers, the meeting will begin in {minuty}. We are muting all microphones now. We hope you enjoy the meeting!",
        ("en", false) => "Dear sisters and brothers, you can now unmute yourselves.",
        ("ru", true) => "Дорогие сёстры и братья! Через {minuty} начнётся встреча собрания. Сейчас мы отключим все микрофоны. Желаем вам приятного просмотра!",
        ("ru", false) => "Дорогие сёстры и братья! Теперь вы можете самостоятельно включать свои микрофоны.",
        ("lt", true) => "Brangios sesės ir broliai, po {minuty} prasidės sueiga. Dabar nutildysime visų mikrofonus. Linkime malonios sueigos!",
        ("lt", false) => "Brangios sesės ir broliai, dabar jau galite patys įsijungti mikrofonus.",
        (_, true) => "Drogie siostry i bracia, za {minuty} zacznie się zebranie. W związku z tym wyciszamy wszystkie mikrofony i życzymy miłego odbioru zebrania!",
        _ => "Drogie siostry i bracia, już możecie sami włączać swoje mikrofony."
    };
    static string Key(string lang, bool start) => lang + (start ? "-start" : "-end");
    internal static string DefaultBoard(string lang) => lang switch
    {
        "en" => "The meeting will begin shortly. Microphones will be muted for the duration of the event. Enjoy the programme.",
        "ru" => "Встреча скоро начнётся. На время встречи микрофоны будут отключены. Приятного просмотра.",
        "lt" => "Sueiga netrukus prasidės. Renginio metu mikrofonai bus išjungti. Malonaus žiūrėjimo.",
        _ => "Spotkanie rozpocznie się już wkrótce. Mikrofony zostaną wyłączone na czas trwania wydarzenia. Życzymy miłego odbioru."
    };
    internal string BoardTemplate(string lang) => Templates.GetValueOrDefault(lang + "-board") ?? DefaultBoard(lang);
    internal void UpdateBoard(string lang, string value)
    {
        if (value == DefaultBoard(lang)) Templates.Remove(lang + "-board");
        else Templates[lang + "-board"] = value;
    }
    internal string RenderBoard(int minutes) =>
        BoardTemplate(Language).Trim().Replace("{minuty}", Minutes(Language, minutes)).Replace("{min}", minutes.ToString());
    internal string Template(string lang, bool start) => Templates.GetValueOrDefault(Key(lang, start)) ?? Default(lang, start);
    internal void Update(string lang, bool start, string value)
    {
        if (value == Default(lang, start)) Templates.Remove(Key(lang, start));
        else Templates[Key(lang, start)] = value;
    }
    internal static string Minutes(string lang, int n)
    {
        int last = n % 10;
        bool teens = n % 100 is >= 11 and <= 19;
        bool few = last is >= 2 and <= 4 && !teens;
        string unit = lang switch
        {
            "en" => n == 1 ? "minute" : "minutes",
            "ru" => last == 1 && !teens ? "минуту" : few ? "минуты" : "минут",
            "lt" => last == 1 && !teens ? "minutės" : "minučių",
            _ => n == 1 ? "minutę" : few ? "minuty" : "minut"
        };
        return $"{n} {unit}";
    }
    internal string Render(bool start, int lead)
    {
        string template = Template(Language, start).Trim();
        if (lead == 0 && start && template == Default(Language, true))
            return Language switch
            {
                "en" => "Dear sisters and brothers, the meeting is starting now. We are muting all microphones. We hope you enjoy the meeting!",
                "ru" => "Дорогие сёстры и братья! Встреча собрания начинается. Мы отключаем все микрофоны. Желаем вам приятного просмотра!",
                "lt" => "Brangios sesės ir broliai, sueiga prasideda. Nutildome visų mikrofonus. Linkime malonios sueigos!",
                _ => "Drogie siostry i bracia, zaczynamy zebranie. Wyciszamy wszystkie mikrofony i życzymy miłego odbioru zebrania!"
            };
        return template.Replace("{minuty}", Minutes(Language, lead)).Replace("{min}", lead.ToString());
    }
    internal string[] Steps(bool start, bool board = false)
    {
        var standard = start ? MeetingControls.StartSteps : MeetingControls.StopSteps;
        string[] chat = Enabled(start) ? [start ? StartStep : StopStep] : [];
        if (board && start) return ["Plansza z odliczaniem", .. chat, .. standard];
        return start ? [.. chat, .. standard] : [.. standard, .. chat];
    }
}
