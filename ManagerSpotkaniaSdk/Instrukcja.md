# MANAGER SPOTKANIA SDK

Rozpakuj cały katalog i uruchom `ManagerSpotkaniaSdk.exe`. Katalog `ZoomSdk` musi znajdować się obok pliku EXE. Potrzebujesz Windows x64, zgodnego Zoom Workplace i JW Library, jeśli korzystasz z monitora prezentacji.

Każde konto Zoom potrzebuje własnej aplikacji w Zoom Marketplace. W **Ustawienia → Start** kliknij **ⓘ**, żeby zobaczyć, jak ją założyć, a potem **+**, żeby dodać konto z jego Public client ID. Zaloguj się do Zoom Workplace. W Managerze wybierz konto i kliknij **Połącz z Zoom** i zatwierdź zgodę w przeglądarce na tym samym koncie Zoom. Manager automatycznie odnawia token. Zapis autoryzacji jest szyfrowany na Windows i przypisany do bieżącego użytkownika. Na innym komputerze wykonaj to połączenie ponownie.

Przyciski rozpoczęcia i zakończenia spotkania wywołują polecenia Zoom Plugin SDK. Uprawnienia gospodarza są wymagane. Szablony wiadomości i harmonogram są konfigurowane w ustawieniach Managera. W trakcie spotkania przycisk świeci na czerwono z napisem **ZAKOŃCZ SPOTKANIE**. Opcja **Odliczanie czasu spotkania** (Ustawienia → Spotkania) pokazuje w panelu napis „Spotkanie uruchomione” i czas od rozpoczęcia spotkania.

**Udostępnij ekran** pokazuje cały monitor prezentacji z jego bieżącą zawartością. Manager nie zmienia kolejności okien. Zoom udostępnia także dźwięk komputera i włącza optymalizację pod kątem wideo. Udostępnianie możesz zakończyć z paska Zoom.

Przy rozpoczęciu spotkania Zoom wyróżnia Twoje wideo dla wszystkich, a przy zakończeniu zdejmuje wyróżnienie. Jeśli Zoom odmówi, checklista pokaże ostrzeżenie, a reszta kroków wykona się normalnie.

**Plansza z odliczaniem** (Ustawienia → Spotkania) działa tylko przy automatycznym starcie z harmonogramu. W chwili startu Manager udostępnia w Zoom planszę 1280×720 z tekstem i odliczaniem do godziny spotkania. Plansza leży pod oknem spotkania Zoom, więc na Twoich ekranach jej nie widać, a drugi monitor pokazuje dalej JW lub Zoom. O czasie spotkania plansza znika, drugie okno Zoom wraca na monitor prezentacji i wykonuje się zwykła checklista: uczestnicy są wyciszani i tracą możliwość włączenia mikrofonu. Tekst planszy zmienisz przyciskiem **Tekst planszy…**; język bierze się z zakładki Wiadomości. W trakcie odliczania przycisk pokazuje **ODLICZANIE m:ss**, a jego kliknięcie pozwala przerwać odliczanie.

Gdy zaznaczysz też **Manualne rozpoczęcie spotkania**, plansza zatrzymuje się na 00:00, a na środku głównego monitora pojawia się pytanie „Czy rozpocząć spotkanie?”. **Tak** rozpoczyna spotkanie jak zwykle. **Nie** zdejmuje planszę bez zmian w spotkaniu, a checklista pokazuje „Zatrzymane przez użytkownika” z przyciskiem **Kontynuuj rozpoczynanie**.

Zakładka **Okna** ustawia rozmieszczenie JW Library i Zoom na głównym ekranie: proporcje szerokości w procentach oraz odstępy między oknami, od góry, dołu, lewej i prawej strony. Niewielki odstęp między oknami sprawia, że okno Zoom nie przesuwa się przy udostępnianiu ekranu. Po zapisaniu zmian przy otwartym spotkaniu okna ustawiają się od razu.

Szybki start wykorzystuje SDK do uruchomienia spotkania gospodarza na podstawie wpisanego numeru. Główny widok, drugi monitor, JW Library i rozmieszczenie paneli są obsługiwane przez Windows i opcje programu Zoom. Hasło spotkania służy uczestnikom do dołączania. Opcja uruchomienia jako gospodarz korzysta z autoryzowanego konta Zoom.

Konfiguracja tej edycji znajduje się obok EXE w pliku `ustawienia-sdk.json`. Skrót na pulpicie ma nazwę **MANAGER SPOTKANIA SDK - Szybki start**. Uruchamiaj jedną edycję Managera naraz, gdy obie mają sterować tą samą konferencją lub tym samym monitorem.
