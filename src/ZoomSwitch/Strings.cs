namespace Ekran;

internal static partial class L
{
    public static string Language { get; private set; } = "pl";
    internal static readonly Dictionary<string, (string En, string Ru)> Catalog = new()
    {
        ["Przełącznik Zoom"] = ("Zoom Switch", "Переключатель Zoom"),
        ["Przełącznik Zoom — podgląd testowy"] = ("Zoom Switch — test preview", "Переключатель Zoom — тестовый режим"),
        ["Przełącznik — błąd"] = ("Zoom Switch — error", "Переключатель — ошибка"),
        ["Przełącznik Zoom jest już uruchomiony. Otwórz go z paska zadań."] = ("Zoom Switch is already running. Open it from the taskbar.", "Переключатель Zoom уже запущен. Откройте его на панели задач."),
        ["PRZEŁĄCZNIK ZOOM"] = ("ZOOM SWITCH", "ПЕРЕКЛЮЧАТЕЛЬ ZOOM"),
        ["Co pokazać?"] = ("What to show?", "Что показать?"),
        ["Wyszukuję drugi monitor…"] = ("Looking for the second monitor…", "Поиск второго монитора…"),
        ["Materiały i multimedia"] = ("Materials and media", "Материалы и медиа"),
        ["Obraz ze spotkania"] = ("Meeting video", "Видео встречи"),
        ["Pokaż "] = ("Show ", "Показать "),
        ["Wybierz okno, które ma być na wierzchu"] = ("Choose the window to keep in front", "Выберите окно переднего плана"),
        ["Ustawienia"] = ("Settings", "Настройки"),
        ["Wysuwam wybrane okno…"] = ("Bringing the selected window to the front…", "Выбранное окно выводится на передний план…"),
        ["Podczas udostępniania Zoom jest zablokowany. Na ekranie prezentacji pozostaje JW Library."] = ("Zoom is locked while sharing. JW Library stays on the presentation display.", "Во время демонстрации Zoom заблокирован. На экране презентации остаётся JW Library."),
        ["Skrót: "] = ("Shortcut: ", "Сочетание: "),
        ["Nie ustawiono"] = ("Not set", "Не задано"),
        ["Spacja"] = ("Space", "Пробел"),
        [" (zajęty)"] = (" (in use)", " (занято)"),
        ["TRYB TESTOWY  ·  "] = ("TEST MODE  ·  ", "ТЕСТОВЫЙ РЕЖИМ  ·  "),
        ["Drugi monitor nie jest dostępny"] = ("The second monitor is not available", "Второй монитор недоступен"),
        ["●  Na wierzchu: JW Library"] = ("●  In front: JW Library", "●  На переднем плане: JW Library"),
        ["●  Na wierzchu: Zoom"] = ("●  In front: Zoom", "●  На переднем плане: Zoom"),
        ["Nie udało się odczytać okien: "] = ("Could not read the windows: ", "Не удалось прочитать список окон: "),
        ["Przełączenie nie powiodło się: "] = ("Could not switch windows: ", "Не удалось переключить окна: "),
        ["Nie udało się zapisać ustawień obok EXE: "] = ("Could not save settings beside the EXE: ", "Не удалось сохранить настройки рядом с EXE: "),
        ["Wybrany skrót jest zajęty. W ustawieniach wybierz inną kombinację."] = ("This shortcut is already in use. Choose another combination in Settings.", "Это сочетание клавиш уже занято. Выберите другое в настройках."),
        ["Ustawienia przełącznika"] = ("Zoom Switch settings", "Настройки переключателя"),
        ["Język aplikacji"] = ("Application language", "Язык приложения"),
        ["Ekran prezentacji"] = ("Presentation display", "Экран презентации"),
        ["Automatycznie — pierwszy dodatkowy monitor"] = ("Automatic — first additional monitor", "Автоматически — первый дополнительный монитор"),
        ["Oba dodatkowe okna umieść na tym samym monitorze."] = ("Place both secondary windows on the same display.", "Разместите оба дополнительных окна на одном мониторе."),
        ["Płynne przejście przez czerń"] = ("Smooth fade through black", "Плавный переход через чёрный экран"),
        ["Pilnuj wybranego okna na wierzchu"] = ("Keep the selected window in front", "Удерживать выбранное окно сверху"),
        ["Ukryj oznaczenia monitora przy wyborze w Zoom"] = ("Hide Zoom display-selection markers", "Скрывать метки выбора монитора в Zoom"),
        ["Ukryto oznaczenia monitora Zoom."] = ("Zoom display-selection markers are hidden.", "Метки выбора монитора Zoom скрыты."),
        ["Po wyborze minimalizuj panel na pasek zadań"] = ("Minimize the panel to the taskbar after choosing", "Сворачивать панель после выбора окна"),
        ["Twój skrót do przełączania"] = ("Your switching shortcut", "Ваше сочетание для переключения"),
        ["Kliknij pole i naciśnij kombinację z Ctrl, Alt lub Shift."] = ("Click the field and press a combination with Ctrl, Alt or Shift.", "Нажмите на поле и введите сочетание с Ctrl, Alt или Shift."),
        ["Naciśnij własny skrót klawiaturowy"] = ("Press your keyboard shortcut", "Нажмите своё сочетание клавиш"),
        ["Dodaj Ctrl, Alt lub Shift do wybranego klawisza."] = ("Combine the key with Ctrl, Alt or Shift.", "Добавьте Ctrl, Alt или Shift к выбранной клавише."),
        ["Wyczyść"] = ("Clear", "Очистить"),
        ["Anuluj"] = ("Cancel", "Отмена"),
        ["Zapisz"] = ("Save", "Сохранить"),
        ["Ten skrót jest już zajęty. Wybierz inną kombinację."] = ("This shortcut is already in use. Choose another combination.", "Это сочетание уже занято. Выберите другое."),
        ["Wyszukuję dodatkowe okna…"] = ("Looking for secondary windows…", "Поиск дополнительных окон…"),
        ["Układ okien się zmienił. Sprawdź drugi monitor i spróbuj ponownie."] = ("The window layout has changed. Check the second display and try again.", "Расположение окон изменилось. Проверьте второй монитор и повторите попытку."),
        ["Wybrane okno jest ukryte lub zminimalizowane. Przywróć je na drugim monitorze."] = ("The selected window is hidden or minimized. Restore it on the second display.", "Выбранное окно скрыто или свёрнуто. Восстановите его на втором мониторе."),
        ["Na wierzchu: JW Library"] = ("In front: JW Library", "На переднем плане: JW Library"),
        ["Na wierzchu: Zoom"] = ("In front: Zoom", "На переднем плане: Zoom"),
        ["Windows nie pozwolił zmienić warstwy okna. Sprawdź, czy obie aplikacje działają bez uprawnień administratora."] = ("Windows could not change the window order. Make sure both applications are running without administrator privileges.", "Windows не удалось изменить порядок окон. Убедитесь, что оба приложения работают без прав администратора."),
        ["Wybrane okno zostało zminimalizowane lub ukryte. Przywróć je, aby było widoczne."] = ("The selected window was minimized or hidden. Restore it to make it visible.", "Выбранное окно было свёрнуто или скрыто. Восстановите его, чтобы оно было видно."),
        ["Wybór zwolniony. Możesz znów swobodnie zmieniać kolejność okien."] = ("Selection released. You can freely change the window order again.", "Выбор отменён. Теперь порядок окон можно менять свободно."),
        ["Podłącz drugi monitor i wybierz go w ustawieniach."] = ("Connect a second display and select it in Settings.", "Подключите второй монитор и выберите его в настройках."),
        ["Na tym monitorze jest kilka pasujących okien. Pozostaw tam tylko dodatkowe okna aplikacji."] = ("Several matching windows are on this display. Leave only the secondary application windows there.", "На этом мониторе несколько подходящих окон. Оставьте на нём только дополнительные окна приложений."),
        ["Nie znaleziono dodatkowego okna JW Library na wybranym monitorze."] = ("No secondary JW Library window was found on the selected display.", "Дополнительное окно JW Library не найдено на выбранном мониторе."),
        ["Nie znaleziono dodatkowego okna Zoom. Włącz Podwójne okno i umieść je na tym monitorze."] = ("No secondary Zoom window was found. Enable Dual window mode and place it on this display.", "Дополнительное окно Zoom не найдено. Включите режим двух окон и перенесите его на этот монитор."),
        ["Oba okna są gotowe. Wybierz, co ma być na wierzchu."] = ("Both windows are ready. Choose which one to keep in front.", "Оба окна готовы. Выберите, какое будет на переднем плане."),
        ["Okno testowe"] = ("Test window", "Тестовое окно")
    };
    static readonly Dictionary<string, string> Reverse = MakeReverse();
    static Dictionary<string, string> MakeReverse()
    {
        var result = new Dictionary<string, string>();
        foreach (var item in Catalog) { result.TryAdd(item.Value.En, item.Key); result.TryAdd(item.Value.Ru, item.Key); }
        foreach (var item in Lithuanian) result.TryAdd(item.Value, item.Key);
        return result;
    }
    public static void Set(string? language) => Language = language is "en" or "ru" or "lt" ? language : "pl";
    public static string T(string key)
    {
        if (!Catalog.TryGetValue(key, out var values))
        { if (!Reverse.TryGetValue(key, out var original)) return key; key = original; values = Catalog[key]; }
        return Language == "en" ? values.En : Language == "ru" ? values.Ru : Language == "lt" ? Lithuanian.GetValueOrDefault(key, key) : key;
    }
    public static void Refresh(Control root)
    {
        root.Text = T(root.Text);
        if (root.AccessibleName != null) root.AccessibleName = T(root.AccessibleName);
        foreach (Control child in root.Controls) Refresh(child);
        root.Invalidate(true);
    }
}
