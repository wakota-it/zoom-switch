# Zoom Switch — Przełącznik Zoom

Portable aplikacja Windows, która przełącza kolejność dwóch dodatkowych okien: JW Library i Zoom. Główne okna aplikacji pozostają dostępne na pierwszym monitorze. Wybrane dodatkowe okno pozostaje na wierzchu na monitorze prezentacji, również po zakończeniu udostępniania w Zoom.

## Używanie

1. W Zoom włącz funkcję podwójnego okna.
2. Dodatkowe okna Zoom i JW Library umieść na tym samym drugim monitorze i tym samym pulpicie. Pozostaw je widoczne i zmaksymalizowane.
3. Uruchom `PrzelacznikEkranu.exe`. Panel działa jak zwykła aplikacja na pasku zadań.
4. Kliknij **JW Library** albo **Zoom**, aby wybrać okno na wierzchu.
5. Kliknij zębatkę po prawej stronie nagłówka, aby otworzyć ustawienia monitora, własnego skrótu klawiaturowego, języka i czasu przejścia przez czerń.

Ponowne kliknięcie zaznaczonego kafelka wyłącza pilnowanie i przywraca wcześniejsze ustawienia „zawsze na wierzchu”. Zamknięcie programu robi to samo. Program nie przenosi ani nie zmienia rozmiaru okien aplikacji. Skrót jest domyślnie wyłączony; użytkownik ustawia go sam.

Języki interfejsu: **Polski / English / Русский / Lietuvių**. Ustawienia są zapisywane w `ustawienia.json` obok pliku EXE. Folder aplikacji musi umożliwiać zapis. Wersja portable zawiera środowisko .NET i nie wymaga instalacji.

Opcja ukrywania oznaczeń Zoom maskuje numer i obwódkę monitora prezentacji, gdy otwarte jest okno wyboru udostępniania. Nie dotyczy ramki trwającej transmisji. Oznaczenia na głównym ekranie i przyciski sterowania Zoom pozostają dostępne. Maskowanie jest cofane po zamknięciu okna wyboru, wyłączeniu opcji lub zamknięciu aplikacji.

Rozpoznawanie okien sprawdzono lokalnie z Zoom 7.2.5. Zmiany wewnętrznych klas okien Zoom lub JW Library mogą wymagać aktualizacji programu. Przy braku jednoznacznego rozpoznania aplikacja pozostawia okna bez zmian.

Pełna instrukcja: [docs/Instrukcja.txt](docs/Instrukcja.txt).

## Budowanie wersji portable

Wymagania dla programisty: Windows x64, PowerShell oraz [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
.\build.ps1
```

Skrypt przywraca zależności, kompiluje aplikację, uruchamia wbudowane testy bez ingerowania w zewnętrzne okna i tworzy paczkę ZIP w `outputs/releases/`. Paczka zawiera samodzielny EXE, instrukcję, informację o komponentach zewnętrznych oraz źródła. Nie zawiera ustawień użytkownika. Samodzielny EXE może przy pierwszym uruchomieniu rozpakować biblioteki .NET do katalogu tymczasowego użytkownika.

GitHub Actions wykonuje ten sam skrypt po zmianach w `main`, przy pull requestach i po ręcznym uruchomieniu. Paczka portable jest dostępna jako artefakt udanego przebiegu w zakładce **Actions**. Workflow nie tworzy automatycznie wydania GitHub Release.

## Źródła

- `src/ZoomSwitch/` — WinForms, rozpoznawanie okien, sterowanie warstwami, przejście, skrót i tłumaczenia.
- `src/ZoomSwitch/SelectionHints.cs` — maskowanie oznaczeń wyboru monitora przez region okna, stosowane raz dla danego uchwytu, bez pętli ukrywania i pokazywania.
- `src/ZoomSwitch/Tests.cs` — testy reguł przełączania, skrótów, płynności przejścia, tłumaczeń i zgodności ustawień.
- `build.ps1` — lokalne budowanie i pakowanie.

Rozpoznawanie dodatkowego okna Zoom korzysta z informacji projektu Displayed App Switcher. Informacja o autorstwie i licencji znajduje się w [THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt). Projekt nie jest oficjalnym produktem Zoom ani JW Library.

## English

Windows x64 portable taskbar app for switching which secondary window stays in front: JW Library or Zoom. Keep both secondary windows maximized on the same display and virtual desktop. Choose a window in the panel; click the selected tile again to release it. Set your own global shortcut using the settings gear. Main application windows remain accessible. The app supports Polish, English, Russian and Lithuanian. Settings are saved beside the EXE.

Run `./build.ps1` on Windows with .NET SDK 10 to build, test and package the portable app. Successful GitHub Actions runs provide the ZIP as an artifact. Window detection depends on the internal window classes used by the applications.

## Русский

Портативное приложение для Windows x64 с кнопкой на панели задач. Оно переключает передний план между дополнительными окнами JW Library и Zoom. Оба окна должны быть развёрнуты на одном мониторе и одном виртуальном рабочем столе. Выберите нужное окно в панели; повторное нажатие отменяет выбор. Своё сочетание клавиш можно задать в настройках. Основные окна приложений остаются доступными. Поддерживаются польский, английский, русский и литовский языки. Настройки сохраняются рядом с EXE.

Для сборки, проверки и упаковки запустите `./build.ps1` в Windows с .NET SDK 10. ZIP доступен в артефактах успешного запуска GitHub Actions. Распознавание зависит от внутренних классов окон приложений.

## Lietuvių

Nešiojamoji „Windows x64“ programa, skirta papildomiems „JW Library“ ir „Zoom“ langams perjungti. Abu papildomus langus išdidinkite tame pačiame monitoriuje ir virtualiajame darbalaukyje. Pasirinkite langą skydelyje; dar kartą spustelėję pasirinktą kortelę atšauksite pasirinkimą. Nustatymus atidarykite krumpliaračio mygtuku. Ten galite pasirinkti lietuvių kalbą ir savo klavišų derinį. Nustatymai saugomi šalia EXE failo.
