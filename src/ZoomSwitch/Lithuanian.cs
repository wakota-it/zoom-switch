namespace Ekran;

internal static partial class L
{
    // A property keeps this catalog independent of partial-class field initialization order.
    internal static IReadOnlyDictionary<string, string> Lithuanian => LithuanianCatalog.Entries;
    static class LithuanianCatalog
    {
        internal static readonly Dictionary<string, string> Entries = new()
        {
            ["Przełącznik Zoom"] = "Zoom perjungiklis",
            ["Przełącznik Zoom — podgląd testowy"] = "Zoom perjungiklis — bandymo režimas",
            ["Przełącznik — błąd"] = "Zoom perjungiklis — klaida",
            ["Przełącznik Zoom jest już uruchomiony. Otwórz go z paska zadań."] = "Zoom perjungiklis jau paleistas. Atidarykite jį užduočių juostoje.",
            ["PRZEŁĄCZNIK ZOOM"] = "ZOOM PERJUNGIKLIS",
            ["Co pokazać?"] = "Ką rodyti?",
            ["Wyszukuję drugi monitor…"] = "Ieškoma antrojo monitoriaus…",
            ["Materiały i multimedia"] = "Leidiniai ir medija",
            ["Obraz ze spotkania"] = "Susitikimo vaizdas",
            ["Pokaż "] = "Rodyti ",
            ["Wybierz okno, które ma być na wierzchu"] = "Pasirinkite langą, kuris bus viršuje",
            ["Ustawienia"] = "Nustatymai",
            ["Wysuwam wybrane okno…"] = "Pasirinktas langas iškeliamas į viršų…",
            ["Podczas udostępniania Zoom jest zablokowany. Na ekranie prezentacji pozostaje JW Library."] = "Bendrinant ekraną Zoom užrakintas. Pristatymo ekrane lieka JW Library.",
            ["Skrót: "] = "Klavišai: ",
            ["Nie ustawiono"] = "Nenustatyta",
            ["Spacja"] = "Tarpas",
            [" (zajęty)"] = " (užimtas)",
            ["TRYB TESTOWY  ·  "] = "BANDYMO REŽIMAS  ·  ",
            ["Drugi monitor nie jest dostępny"] = "Antrasis monitorius nepasiekiamas",
            ["●  Na wierzchu: JW Library"] = "●  Viršuje: JW Library",
            ["●  Na wierzchu: Zoom"] = "●  Viršuje: Zoom",
            ["Nie udało się odczytać okien: "] = "Nepavyko nuskaityti langų: ",
            ["Przełączenie nie powiodło się: "] = "Nepavyko perjungti langų: ",
            ["Nie udało się zapisać ustawień obok EXE: "] = "Nepavyko išsaugoti nustatymų šalia EXE: ",
            ["Wybrany skrót jest zajęty. W ustawieniach wybierz inną kombinację."] = "Šis klavišų derinys jau naudojamas. Nustatymuose pasirinkite kitą.",
            ["Ustawienia przełącznika"] = "Zoom perjungiklio nustatymai",
            ["Język aplikacji"] = "Programos kalba",
            ["Ekran prezentacji"] = "Pristatymo ekranas",
            ["Automatycznie — pierwszy dodatkowy monitor"] = "Automatiškai — pirmasis papildomas monitorius",
            ["Oba dodatkowe okna umieść na tym samym monitorze."] = "Abu papildomus langus perkelkite į tą patį monitorių.",
            ["Płynne przejście przez czerń"] = "Sklandus perėjimas per juodą ekraną",
            ["Pilnuj wybranego okna na wierzchu"] = "Pasirinktą langą laikyti viršuje",
            ["Ukryj oznaczenia monitora przy wyborze w Zoom"] = "Slėpti „Zoom“ ekrano pasirinkimo žymas",
            ["Ukryto oznaczenia monitora Zoom."] = "„Zoom“ ekrano pasirinkimo žymos paslėptos.",
            ["Po wyborze minimalizuj panel na pasek zadań"] = "Pasirinkus sumažinti skydelį į užduočių juostą",
            ["Twój skrót do przełączania"] = "Jūsų perjungimo klavišų derinys",
            ["Kliknij pole i naciśnij kombinację z Ctrl, Alt lub Shift."] = "Spustelėkite lauką ir paspauskite derinį su Ctrl, Alt arba Shift.",
            ["Naciśnij własny skrót klawiaturowy"] = "Paspauskite savo klavišų derinį",
            ["Dodaj Ctrl, Alt lub Shift do wybranego klawisza."] = "Prie pasirinkto klavišo pridėkite Ctrl, Alt arba Shift.",
            ["Wyczyść"] = "Išvalyti",
            ["Anuluj"] = "Atšaukti",
            ["Zapisz"] = "Išsaugoti",
            ["Ten skrót jest już zajęty. Wybierz inną kombinację."] = "Šis klavišų derinys jau naudojamas. Pasirinkite kitą.",
            ["Wyszukuję dodatkowe okna…"] = "Ieškoma papildomų langų…",
            ["Układ okien się zmienił. Sprawdź drugi monitor i spróbuj ponownie."] = "Langų išdėstymas pasikeitė. Patikrinkite antrąjį monitorių ir bandykite dar kartą.",
            ["Wybrane okno jest ukryte lub zminimalizowane. Przywróć je na drugim monitorze."] = "Pasirinktas langas paslėptas arba sumažintas. Atkurkite jį antrajame monitoriuje.",
            ["Na wierzchu: JW Library"] = "Viršuje: JW Library",
            ["Na wierzchu: Zoom"] = "Viršuje: Zoom",
            ["Windows nie pozwolił zmienić warstwy okna. Sprawdź, czy obie aplikacje działają bez uprawnień administratora."] = "„Windows“ nepavyko pakeisti langų tvarkos. Patikrinkite, ar abi programos veikia be administratoriaus teisių.",
            ["Wybrane okno zostało zminimalizowane lub ukryte. Przywróć je, aby było widoczne."] = "Pasirinktas langas buvo sumažintas arba paslėptas. Atkurkite jį, kad būtų matomas.",
            ["Wybór zwolniony. Możesz znów swobodnie zmieniać kolejność okien."] = "Pasirinkimas atšauktas. Vėl galite laisvai keisti langų tvarką.",
            ["Podłącz drugi monitor i wybierz go w ustawieniach."] = "Prijunkite antrąjį monitorių ir pasirinkite jį nustatymuose.",
            ["Na tym monitorze jest kilka pasujących okien. Pozostaw tam tylko dodatkowe okna aplikacji."] = "Šiame monitoriuje yra keli tinkami langai. Palikite tik papildomus programų langus.",
            ["Nie znaleziono dodatkowego okna JW Library na wybranym monitorze."] = "Pasirinktame monitoriuje nerastas papildomas „JW Library“ langas.",
            ["Nie znaleziono dodatkowego okna Zoom. Włącz Podwójne okno i umieść je na tym monitorze."] = "Nerastas papildomas „Zoom“ langas. Įjunkite dviejų langų režimą ir perkelkite jį į šį monitorių.",
            ["Oba okna są gotowe. Wybierz, co ma być na wierzchu."] = "Abu langai paruošti. Pasirinkite, kuris bus viršuje.",
            ["Okno testowe"] = "Bandymo langas"
        };
    }
}
