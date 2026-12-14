# MANAGER SPOTKANIA

Portable aplikacja Windows, która przełącza kolejność dwóch dodatkowych okien: JW Library i Zoom. Główne okna aplikacji pozostają dostępne na pierwszym monitorze. Wybrane dodatkowe okno jest utrzymywane nad wszystkimi widocznymi oknami aplikacji na monitorze prezentacji, również nad innymi oknami „zawsze na wierzchu”. Program sprawdza faktyczną kolejność i ponawia wysunięcie, gdy inne okno je zasłoni.

## Używanie

1. W Zoom włącz funkcję podwójnego okna.
2. Dodatkowe okna Zoom i JW Library umieść na tym samym drugim monitorze i tym samym pulpicie. Pozostaw je widoczne i zmaksymalizowane.
3. Uruchom `PrzelacznikEkranu.exe`. Panel działa jak zwykła aplikacja na pasku zadań.
4. Kliknij **JW Library** albo **Zoom**, aby wybrać okno na wierzchu.
5. Kliknij zębatkę po prawej stronie nagłówka, aby otworzyć ustawienia monitora, własnego skrótu klawiaturowego, języka i czasu przejścia przez czerń.

Po starcie domyślnie wybrane jest JW Library. Ponowne kliknięcie zaznaczonego kafelka wyłącza pilnowanie i przywraca wcześniejsze ustawienia „zawsze na wierzchu”. Zamknięcie programu robi to samo. Samo przełączanie nie przenosi ani nie zmienia rozmiaru okien aplikacji; ich przygotowanie i układanie odbywa się w Szybkim starcie. Skrót jest domyślnie wyłączony; użytkownik ustawia go sam.

Podczas Twojego udostępniania w Zoom kafelek **Zoom** jest zablokowany, a dodatkowe okno **JW Library** automatycznie trafia na wierzch. Żadne okno nie jest minimalizowane. Ochrona włącza się już w oknie wyboru udostępniania; po zakończeniu kafelek Zoom ponownie staje się dostępny, a JW Library pozostaje wybrane do ręcznej zmiany. Wybrane okno może być pilnowane także wtedy, gdy druga aplikacja jest zamknięta. Komunikat „Na wierzchu” pojawia się po potwierdzeniu kolejności okien.

Rozpoznawanie lokalnego udostępniania opiera się na oknie wyboru i pasku udostępniania klienta Zoom (`ZPShareEntranceClass`, `ZPFloatToolbarClass`). Dotyczy udostępniania uruchomionego na tym komputerze. Po zniknięciu tych elementów blokada pozostaje jeszcze przez sekundę, aby objąć przejście między nimi. Zmiany lub ukrycie tych elementów w innych wersjach Zoom mogą wymagać dostosowania wykrywania. Oznaczenia klas paska opisano również w [notatce o wykrywaniu udostępniania](https://stackoverflow.com/a/72819944).

Języki interfejsu: **Polski / English / Русский / Lietuvių**. Ustawienia są zapisywane w `ustawienia.json` obok pliku EXE. Folder aplikacji musi umożliwiać zapis. Wersja portable zawiera środowisko .NET i nie wymaga instalacji.

Opcja **Zawsze na wierzchu** w ustawieniach utrzymuje sam panel MANAGER SPOTKANIA nad innymi zwykłymi oknami. Działa od razu po zapisaniu i jest przywracana przy kolejnym uruchomieniu. Domyślnie jest wyłączona.

## Szybki start

W ustawieniach otwórz zakładkę **Start**, zaznacz **Szybki start**, wpisz ID spotkania i opcjonalnie kod dostępu, a następnie zapisz. Program utworzy na pulpicie skrót **MANAGER SPOTKANIA - Szybki start**, wskazujący na plik EXE w aktualnym folderze portable. Uruchomienie skrótu otwiera JW Library, Zoom i panel programu. Po przeniesieniu folderu portable zapisz ponownie ustawienia, aby zaktualizować skrót. Odznaczenie opcji usuwa wyłącznie skrót utworzony przez program.

Panel programu powstaje jako pierwszy albo jest przywracany z paska zadań, jeśli już działa. Osobne okno postępu z animowanym wskaźnikiem pokazuje bieżący etap i zawsze pozostaje na wierzchu. Jego widoczność nie zależy od opcji Zawsze na wierzchu ani od minimalizacji panelu. Po zakończeniu panel jest ponownie przywracany i wysuwany nad JW Library przy jej prawym dolnym rogu. Anulowanie lub błąd nie blokują panelu po zamknięciu komunikatu; błąd zatrzymuje animację.

Panel od pierwszego wyświetlenia znajduje się w docelowym prawym dolnym rogu JW, również gdy JW nie jest jeszcze otwarta. Okno postępu nie ma paska tytułu, a komunikat jest wyśrodkowany w pionie względem animacji. Widoczność postępu jest pilnowana także wobec innych okien „zawsze na wierzchu”, w tym formularza dołączania Zoom. Naprawa kolejności nie aktywuje loadera, więc nie odbiera aktywności wpisywaniu danych spotkania.

Ramka okna postępu ma stałą delikatną poświatę oraz jaśniejsze światło obiegające obwód podczas pracy. Po błędzie animacja zatrzymuje się. Skrót Szybki start używa wspólnej ikony JW.ORG i Zoom, przygotowanej z referencji użytkownika. `SzybkiStart.ico` jest dołączony do paczki i osadzony w EXE; sam EXE może odtworzyć go obok siebie. Przy uruchomieniu panel aktualizuje ikonę swojego skrótu, jeśli Szybki start jest włączony.

Zoom musi być zalogowany na konto gospodarza wskazanego spotkania. Program uruchamia główne okno Zoom i otwiera formularz przyciskiem **Dołącz**. Przed zatwierdzeniem zaznacza oraz sprawdza **bez łączenia z audio** i **wyłączone wideo**. Rozpoznaje pole ID również w interfejsie Zoom 7 z dodatkowym pustym polem. Nie korzysta z nieudokumentowanych parametrów linku dotyczących audio i wideo. Jeśli nie rozpozna tych opcji, zatrzymuje uruchamianie; komunikaty logowania, błędnego kodu lub dostępu wymagają uwagi użytkownika. Jeśli Zoom jest już w konferencji, pozostawia ją bez zmian i nie otwiera drugiej. Szybki start nie wykonuje sekwencji przycisku ZACZNIJ SPOTKANIE i nie zmienia uprawnień uczestników.

Kod dostępu jest zaszyfrowany przez Windows dla bieżącego użytkownika i przechowywany obok EXE w ustawieniach. Po przeniesieniu ustawień na inny komputer lub konto Windows trzeba wpisać go ponownie. Sam skrót nie zawiera ID ani kodu dostępu.

Szybki start najpierw aktywuje JW przez Windows i czeka na jej widok. Następnie przygotowuje okno prezentacji: opuszcza początkowy tryb pełnoekranowy JW, przenosi to samo okno na wybrany monitor i dopiero tam maksymalizuje. Dopiero po przygotowaniu JW otwierany jest Zoom. Jego drugie okno także jest maksymalizowane, a JW Library jest wybierane jako okno na wierzchu. Sekwencja przygotowania JW korzysta ze sposobu opisanego w projekcie [JWMediaFix](https://github.com/vicentegaete5/JWMediaFix); informację o autorze i licencji zawiera `THIRD-PARTY-NOTICES.txt`.

Główne okna są ustawiane w obszarze nad paskiem zadań: pierwsza kolumna i pierwszy rząd ikon pulpitu pozostają odsłonięte. JW zajmuje 1/3 szerokości ekranu od następnej kolumny, a okno konferencji Zoom całą pozostałą część po prawej. Po udanym Szybkim starcie panel programu jest przywracany z paska zadań i wysuwany nad JW Library przy jej prawym dolnym rogu. Dalsze utrzymywanie panelu na wierzchu zależy od opcji Zawsze na wierzchu. Okno startowe Zoom jest chowane po otwarciu konferencji i udostępniane ponownie przy następnym Szybkim starcie.

## Przycisk ZACZNIJ SPOTKANIE

Przy starcie ręcznym i automatycznym nad panelem pojawia się lista sześciu kroków. Podczas kończenia są trzy kroki. Okno pokazuje postęp na podstawie wykonywanych poleceń Zoom. Obracający się znacznik wskazuje bieżący krok, a zielone znaczniki pokazują wykonane zadania. Po sukcesie okno zamyka się automatycznie. Jeśli wystąpi błąd, lista pozostaje widoczna, a główny panel wyświetla przyczynę.

Po pomyślnym wykonaniu przycisk zmienia nazwę na **TRWA SPOTKANIE**. Rozpoznawanie poleceń Zoom jest niezależne od języka programu: obsługiwane są nazwy polskie, angielskie i rosyjskie oraz aliasy litewskie. Sam interfejs programu pozostaje dostępny w czterech językach. Zoom nie wymienia obecnie litewskiego interfejsu na swojej [oficjalnej liście języków](https://support.zoom.com/hc/en/article?id=zm_kb&sysparm_article=KB0062475).

Przed rozmieszczeniem okien Szybki start otwiera **Uczestników** i **Narzędzia prowadzącego**. Po ustawieniu okna Zoom przesuwa granicę między panelami w dół, żeby powiększyć listę uczestników. Docelowo dolny panel kończy się przed wierszem **Zoom AI**. Jeśli Zoom wymaga większej minimalnej wysokości, część kolejnych opcji pozostaje widoczna. Program pomija przeciąganie, gdy panele są odłączone lub granica jest zasłonięta.

Przy dołączaniu do audio program rozpoznaje również **Dołącz z dźwiękiem z komputera** w osobnym oknie Zoom. Wybiera przycisk jednorazowego połączenia, pozostawiając opcję automatycznego łączenia w ustawieniach Zoom bez zmian.

Ręczne i automatyczne rozpoczynanie zostało potwierdzone z bieżącym interfejsem Zoom. Zakończenie również przeszło próbę z wyłączeniem kamery, odłączeniem audio oraz przywróceniem uczestnikom możliwości włączania mikrofonów. Program odnajduje strzałkę zagnieżdżoną w przycisku audio i wykonuje odłączenie przez gotowe okno menu Zoom, po czym sprawdza stan połączenia.

Kliknij **ZACZNIJ SPOTKANIE** i potwierdź **Zaczynamy spotkanie?**. Program blokuje uczestnikom samodzielne wyłączanie wyciszenia, wycisza wszystkich pozostałych uczestników, łączy audio komputera oraz włącza własny mikrofon i kamerę. Zielone podświetlenie oznacza pomyślne wykonanie i potwierdzenie poleceń.

Ponowne kliknięcie wyświetla **Czy to koniec spotkania?**. Po potwierdzeniu program wyłącza własną kamerę, rozłącza dźwięk komputera i przywraca uczestnikom możliwość samodzielnego włączania mikrofonów. Nie włącza ich mikrofonów i nie kończy konferencji Zoom. Przy zwykłym otwarciu programu już trwająca konferencja pozostaje bez zmian. Szybki start otwiera nową konferencję w stanie gotowości.

Sterowanie wymaga uprawnień gospodarza i rozpoznawanych elementów interfejsu Zoom. Jeśli polecenia lub ich stanu nie można potwierdzić, program zgłasza błąd; nie pokazuje aktywnego trybu na zielono.

**Sterowanie spotkaniem** w zakładce **Start** pozwala ukryć przycisk. Odznaczenie tej opcji nie wyłącza harmonogramu ani licznika.

Po wpisaniu obu dni i godzin licznik jest widoczny wyłącznie w dniu spotkania, od północy do zaplanowanej godziny rozpoczęcia. Pokazuje pozostałe minuty i sekundy. Działa niezależnie od wyprzedzenia i od zaznaczenia automatycznego startu.

## Automatyczny start spotkania

W zakładce **Spotkania** wybierz jeden dzień od poniedziałku do piątku oraz sobotę lub niedzielę. Wpisz obie godziny w formacie `HH:mm`, liczbę minut wyprzedzenia i zaznacz **Automatyczny start spotkania**. Godziny dotyczą początku spotkań; działanie przycisku jest uruchamiane wcześniej o podaną liczbę minut.

To automatyczne wykonanie **ZACZNIJ SPOTKANIE**, obejmujące własną kamerę, mikrofon, audio oraz wyciszenie i blokadę samodzielnego włączania mikrofonów uczestników. W tym trybie nie jest pokazywane dodatkowe potwierdzenie. Program i istniejąca konferencja Zoom muszą być otwarte; harmonogram nie uruchamia systemu Windows ani nowej konferencji. Domyślnie jest wyłączony. Zapis aktywnego harmonogramu wymaga dwóch poprawnych godzin.

Sprawdzenie następuje co 10 sekund według lokalnego czasu komputera. Po otwarciu programu w przedziale od terminu wyprzedzenia do minuty po godzinie spotkania niewykonane zdarzenie może rozpocząć się od razu. Późniejsze, przegapione terminy nie są nadrabiane. Jeśli konferencja nie jest otwarta, program czeka w tym przedziale. Wykonanie lub próba wykonania jest zapamiętywana przed zmianami w `harmonogram.json`, aby ponowne otwarcie programu lub błąd nie powodowały powtarzania sekwencji. Uszkodzony lub niezapisywalny plik stanu blokuje automatyczne wykonanie i powoduje komunikat błędu. Zakończenie pozostaje ręczne.

Opcja ukrywania oznaczeń Zoom maskuje numer i obwódkę monitora prezentacji, gdy otwarte jest okno wyboru udostępniania. Nie dotyczy ramki trwającej transmisji. Oznaczenia na głównym ekranie i przyciski sterowania Zoom pozostają dostępne. Maskowanie jest cofane po zamknięciu okna wyboru, wyłączeniu opcji lub zamknięciu aplikacji.

Rozpoznawanie okien sprawdzono lokalnie z Zoom 7.2.5. Zmiany wewnętrznych klas okien Zoom lub JW Library mogą wymagać aktualizacji programu. Przy braku jednoznacznego rozpoznania aplikacja pozostawia okna bez zmian.

Pełna instrukcja: [docs/Instrukcja.txt](docs/Instrukcja.txt).

## Budowanie wersji portable

Wymagania dla programisty: Windows x64, PowerShell oraz [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
.\build.ps1
```

Skrypt przywraca zależności, kompiluje aplikację, uruchamia wbudowane testy bez ingerowania w zewnętrzne okna i tworzy paczkę ZIP w `outputs/releases/`. Testy reguł obejmują warstwy, skróty, tłumaczenia i blokadę udostępniania; osobny test Windows sprawdza rzeczywiste wysuwanie ponad inne okno „zawsze na wierzchu”, korzystając wyłącznie z własnych okien poza ekranem. Paczka zawiera samodzielny EXE, instrukcję, informację o komponentach zewnętrznych oraz źródła. Nie zawiera ustawień użytkownika. Samodzielny EXE może przy pierwszym uruchomieniu rozpakować biblioteki .NET do katalogu tymczasowego użytkownika.

GitHub Actions wykonuje ten sam skrypt po zmianach w `main`, przy pull requestach i po ręcznym uruchomieniu. Paczka portable jest dostępna jako artefakt udanego przebiegu w zakładce **Actions**. Workflow nie tworzy automatycznie wydania GitHub Release.

## Źródła

- `src/ZoomSwitch/` — WinForms, rozpoznawanie okien, sterowanie warstwami, przejście, skrót i tłumaczenia.
- `src/ZoomSwitch/SelectionHints.cs` — maskowanie oznaczeń wyboru monitora przez region okna, stosowane raz dla danego uchwytu, bez pętli ukrywania i pokazywania.
- `src/ZoomSwitch/Tests.cs` — testy reguł przełączania, skrótów, płynności przejścia, tłumaczeń i zgodności ustawień.
- `build.ps1` — lokalne budowanie i pakowanie.

Rozpoznawanie dodatkowego okna Zoom korzysta z informacji projektu Displayed App Switcher. Informacja o autorstwie i licencji znajduje się w [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt). Projekt nie jest oficjalnym produktem Zoom ani JW Library.

## English

Windows x64 portable taskbar app for switching which secondary window stays in front: JW Library or Zoom. Keep both secondary windows maximized on the same display and virtual desktop. Choose a window in the panel; click the selected tile again to release it. Set your own global shortcut using the settings gear. Main application windows remain accessible. The app supports Polish, English, Russian and Lithuanian. Settings are saved beside the EXE.

The selected output is kept above other visible application windows on the presentation display. During local Zoom sharing, JW Library is selected automatically and the Zoom tile is locked; neither window is minimized. Zoom becomes available again after sharing ends.

Run `./build.ps1` on Windows with .NET SDK 10 to build, test and package the portable app. Successful GitHub Actions runs provide the ZIP as an artifact. Window detection depends on the internal window classes used by the applications.

## Русский

Портативное приложение для Windows x64 с кнопкой на панели задач. Оно переключает передний план между дополнительными окнами JW Library и Zoom. Оба окна должны быть развёрнуты на одном мониторе и одном виртуальном рабочем столе. Выберите нужное окно в панели; повторное нажатие отменяет выбор. Своё сочетание клавиш можно задать в настройках. Основные окна приложений остаются доступными. Поддерживаются польский, английский, русский и литовский языки. Настройки сохраняются рядом с EXE.

Выбранное окно удерживается над другими видимыми окнами приложений на экране презентации. Во время вашей демонстрации в Zoom автоматически выбирается JW Library, а плитка Zoom блокируется. Окна не сворачиваются. После завершения демонстрации Zoom снова доступен.

Для сборки, проверки и упаковки запустите `./build.ps1` в Windows с .NET SDK 10. ZIP доступен в артефактах успешного запуска GitHub Actions. Распознавание зависит от внутренних классов окон приложений.

## Lietuvių

Nešiojamoji „Windows x64“ programa, skirta papildomiems „JW Library“ ir „Zoom“ langams perjungti. Abu papildomus langus išdidinkite tame pačiame monitoriuje ir virtualiajame darbalaukyje. Pasirinkite langą skydelyje; dar kartą spustelėję pasirinktą kortelę atšauksite pasirinkimą. Nustatymus atidarykite krumpliaračio mygtuku. Ten galite pasirinkti lietuvių kalbą ir savo klavišų derinį. Nustatymai saugomi šalia EXE failo.

Pasirinktas langas laikomas virš kitų matomų programų langų pristatymo ekrane. Kai bendrinate per „Zoom“, automatiškai pasirenkama „JW Library“, o „Zoom“ kortelė užrakinama. Langai nesumažinami. Baigus bendrinimą „Zoom“ vėl galima pasirinkti.
