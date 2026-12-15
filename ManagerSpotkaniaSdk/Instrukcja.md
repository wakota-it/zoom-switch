# MANAGER SPOTKANIA SDK

Rozpakuj cały katalog i uruchom `ManagerSpotkaniaSdk.exe`. Katalog `ZoomSdk` musi znajdować się obok pliku EXE. Potrzebujesz Windows x64, zgodnego Zoom Workplace i JW Library, jeśli korzystasz z monitora prezentacji.

Każde konto Zoom potrzebuje własnej aplikacji w Zoom Marketplace. W **Ustawienia → Start** kliknij **ⓘ**, żeby zobaczyć, jak ją założyć, a potem **+**, żeby dodać konto z jego Public client ID. Zaloguj się do Zoom Workplace. W Managerze wybierz konto i kliknij **Połącz z Zoom** i zatwierdź zgodę w przeglądarce na tym samym koncie Zoom. Manager automatycznie odnawia token. Zapis autoryzacji jest szyfrowany na Windows i przypisany do bieżącego użytkownika. Na innym komputerze wykonaj to połączenie ponownie.

Przyciski rozpoczęcia i zakończenia spotkania wywołują polecenia Zoom Plugin SDK. Uprawnienia gospodarza są wymagane. Szablony wiadomości i harmonogram są konfigurowane w ustawieniach Managera.

**Udostępnij ekran** pokazuje cały monitor prezentacji z jego bieżącą zawartością. Manager nie zmienia kolejności okien. Zoom udostępnia także dźwięk komputera i włącza optymalizację pod kątem wideo. Udostępnianie możesz zakończyć z paska Zoom.

Przy rozpoczęciu spotkania Zoom wyróżnia Twoje wideo dla wszystkich, a przy zakończeniu zdejmuje wyróżnienie. Jeśli Zoom odmówi, checklista pokaże ostrzeżenie, a reszta kroków wykona się normalnie.

**Plansza z odliczaniem** (Ustawienia → Spotkania) działa tylko przy automatycznym starcie z harmonogramu. W chwili startu Manager udostępnia w Zoom planszę 1280×720 z tekstem i odliczaniem do godziny spotkania. Plansza leży pod oknem spotkania Zoom, więc na Twoich ekranach jej nie widać, a drugi monitor pokazuje dalej JW lub Zoom. O czasie spotkania plansza znika, drugie okno Zoom wraca na monitor prezentacji i wykonuje się zwykła checklista: uczestnicy są wyciszani i tracą możliwość włączenia mikrofonu. Tekst planszy zmienisz przyciskiem **Tekst planszy…**; język bierze się z zakładki Wiadomości. W trakcie odliczania przycisk pokazuje **ODLICZANIE m:ss**, a jego kliknięcie pozwala przerwać odliczanie.

Szybki start wykorzystuje SDK do uruchomienia spotkania gospodarza na podstawie wpisanego numeru. Główny widok, drugi monitor, JW Library i rozmieszczenie paneli są obsługiwane przez Windows i opcje programu Zoom. Hasło spotkania służy uczestnikom do dołączania. Opcja uruchomienia jako gospodarz korzysta z autoryzowanego konta Zoom.

Konfiguracja tej edycji znajduje się obok EXE w pliku `ustawienia-sdk.json`. Skrót na pulpicie ma nazwę **MANAGER SPOTKANIA SDK - Szybki start**. Uruchamiaj jedną edycję Managera naraz, gdy obie mają sterować tą samą konferencją lub tym samym monitorem.
