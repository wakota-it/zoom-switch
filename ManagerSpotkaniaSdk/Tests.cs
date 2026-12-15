namespace Ekran;

internal static class Tests
{
    internal static int Run()
    {
        int count = 0;
        void Check(bool test, string name) { if (!test) throw new Exception("FAIL: " + name); count++; }
        try
        {
            Check(Rules.Toggle(Source.Library, Source.Zoom) == Source.Zoom, "manual selection is authoritative");
            Check(Rules.Toggle(Source.Zoom, Source.Library) == Source.Library, "reverse toggle");
            Check(Rules.Toggle(Source.None, Source.Library) == Source.Zoom, "first shortcut follows visible window");
            Check(Rules.Toggle(Source.None, Source.Zoom) == Source.Library, "first shortcut reverses visible Zoom");
            Check(!Rules.NeedsRepair(Source.None, true, false, true), "no changes before first user choice");
            Check(Rules.NeedsRepair(Source.Library, true, true, true), "raise above any covering app even while already topmost");
            Check(Rules.NeedsRepair(Source.Library, true, false, false), "restore a lost topmost flag");
            Check(!Rules.NeedsRepair(Source.Zoom, true, true, false), "stable layers do not produce repeated actions");
            Check(!Rules.NeedsRepair(Source.Library, false, false, true), "never restore hidden or minimized windows");
            var display = new Rectangle(1920, 0, 1360, 768);
            LayerWindow selected = new(2, display, true), other = new(3, display, true);
            Check(Rules.IsCovered(2, display, new[] { other, selected }), "third-party topmost window blocks the selected output");
            Check(!Rules.IsCovered(2, display, new[] { selected, other }), "windows below selected output do not trigger a retry");
            Check(!Rules.IsCovered(2, display, new[] { new LayerWindow(4, new(0, 0, 1920, 1080), true), selected }), "a primary-display window does not trigger a retry");
            Check(Rules.IsCovered(2, display, new[] { new LayerWindow(4, new(1900, 100, 100, 100), true), selected }), "a window spanning the display edge still counts");
            Check(!Rules.IsCovered(2, display, new[] { new LayerWindow(4, display, false), selected }), "hidden, minimized, cloaked or empty-region windows do not count");
            var sharing = new SharingGuard();
            sharing.Update(false, false, 1000); Check(!sharing.Locked, "idle Zoom does not block the tile");
            sharing.Update(true, false, 1100); Check(sharing.Locked, "share picker pre-arms the protection");
            sharing.Update(false, false, 1500); Check(sharing.Locked, "protection remains between picker and toolbar");
            sharing.Update(false, true, 1800); Check(sharing.Locked, "local sharing toolbar keeps Zoom blocked");
            sharing.Update(false, false, 2801); Check(!sharing.Locked, "ending sharing releases the tile after the grace period");
            Check(SharingGuard.IsToolbar("Zoom", "ZPFloatToolbarClass"), "recognize local sharing controls");
            Check(!SharingGuard.IsToolbar("OtherApp", "ZPFloatToolbarClass"), "ignore similarly named windows from other processes");
            Check(!SharingGuard.IsToolbar("Zoom", "ZPContentViewWndClass"), "viewing received content does not block Zoom");
            Check(Rules.DuringSharing(Source.Zoom, true) == Source.Library, "shortcut cannot select Zoom while sharing");
            Check(Rules.DuringSharing(Source.Zoom, false) == Source.Zoom, "Zoom becomes available again after sharing");
            Check(!Rules.IsValidHotkey(0, 65), "bare letters cannot become global hotkeys");
            Check(Rules.IsValidHotkey(3, 32), "user chosen Ctrl Alt Space");
            Check(!Rules.IsValidHotkey(2, 17), "modifier alone rejected");
            Check(!Rules.IsValidHotkey(8, 65), "Windows combinations not captured");
            Check(Math.Abs(Rules.Ease(0)) < 0.00001 && Math.Abs(Rules.Ease(1) - 1) < 0.00001, "fade endpoints");
            double previous = 0;
            for (int i = 0; i <= 100; i++) { double next = Rules.Ease(i / 100.0); Check(next >= previous && next <= 1, "fade monotonic"); previous = next; }
            var defaults = new Settings();
            ScheduleTests.Run(Check);
            Check(MeetingControls.StartSteps[6] == "Wyróżnienie mojego wideo" && MeetingControls.StartSteps[7] == "Potwierdzenie blokady mikrofonów uczestników" && MeetingControls.StartSteps.Length == 8, "spotlight step follows own microphone");
            Check(MeetingControls.StopSteps[3] == "Zdjęcie wyróżnienia" && MeetingControls.StopSteps.Length == 4, "spotlight removed when meeting ends");
            var panel = new Rectangle(884, 1610, 490, 490);
            var checklist = new Size(488, 348);
            var work = new Rectangle(0, 0, 3840, 2100);
            Check(MeetingProgress.Placement(panel, checklist, work, 10) == new Point(885, 1252), "checklist is centered directly above the manager");
            Check(MeetingProgress.Placement(panel with { Y = 5 }, checklist, work, 10).Y == 505, "use space below if the manager is near the top edge");
            var upper = new Rectangle(3388, 178, 446, 413);
            var lower = new Rectangle(3388, 596, 450, 1499);
            var muteAll = new Rectangle(3542, 528, 138, 50);
            var hostClose = new Rectangle(3789, 614, 29, 30);
            var zoomAI = new Rectangle(3448, 1008, 70, 25);
            var split = MeetingControls.PanelDivider(new() { upper, lower, Rectangle.Inflate(lower, -5, -5) }, muteAll, hostClose, zoomAI);
            Check(split.HasValue && split.Value.From.Y > upper.Bottom && split.Value.From.Y < lower.Top &&
                split.Value.To.Y > split.Value.From.Y && zoomAI.Top + split.Value.To.Y - split.Value.From.Y >= lower.Bottom,
                "move the real gap down until extra host commands leave the viewport");
            Check(MeetingControls.PanelDivider(new() { upper, lower }, muteAll, hostClose, default) == null &&
                MeetingControls.PanelDivider(new() { upper, lower with { Y = 610 } }, muteAll, hostClose, zoomAI) == null,
                "skip an unrecognized or detached panel without dragging");
            Check(MeetingControls.PanelDivider(new() { upper, lower with { Height = 400 } }, muteAll, hostClose, zoomAI) == null,
                "do not enlarge a host panel that already clips the extra rows");
            // Accounts without a Zoom AI row: the host pane shrinks until its last row (Apps) just fits.
            var hostRows = new List<Rectangle> { new(3408, 700, 413, 40), new(3408, 1260, 413, 40), new(3100, 2040, 80, 40) };
            var fit = MeetingControls.PanelDivider(new() { upper, lower }, muteAll, hostClose, default, hostRows);
            Check(fit.HasValue && fit.Value.From.Y > upper.Bottom && fit.Value.From.Y < lower.Top && fit.Value.To.Y - fit.Value.From.Y == lower.Bottom - 1300 - 12,
                "without Zoom AI the host pane shrinks to fit its last row, ignoring the toolbar outside the pane");
            Check(MeetingControls.PanelDivider(new() { upper, lower }, muteAll, hostClose, default, [new(3408, 2043, 413, 40)]) == null,
                "a host pane that already fits its rows is left alone");
            var layout = StartupWindows.PrimaryBounds(new Rectangle(0, 0, 3840, 2100), new Size(120, 110));
            Check(layout.Library == new Rectangle(120, 110, 1280, 1990), "primary JW leaves an icon column and row and occupies one third of screen width");
            Check(layout.Zoom.Left == layout.Library.Right && layout.Zoom.Right == 3840 && layout.Zoom.Top == 110 && layout.Zoom.Bottom == 2100, "primary Zoom shares the top icon margin and fills the remaining working area without a gap");
            var leftDisplayLayout = StartupWindows.PrimaryBounds(new Rectangle(-2560, 80, 2560, 1360), new Size(100, 90));
            Check(leftDisplayLayout.Library.Left == -2460 && leftDisplayLayout.Library.Top == 170 && leftDisplayLayout.Zoom.Right == 0 && leftDisplayLayout.Zoom.Bottom == 1440, "layout respects negative screen origins and taskbar offsets");
            Check(StartupWindows.PanelLocation(layout.Library, new Size(488, 464), new Rectangle(0, 0, 3840, 2100)) == new Point(912, 1636), "quick-start panel aligns to the bottom right of the primary JW window");
            Check(StartupWindows.PanelLocation(new Rectangle(-2460, 170, 853, 1270), new Size(1000, 600), new Rectangle(-2560, 80, 2560, 1360)) == new Point(-2560, 840), "panel stays on the primary working area when wider than JW");
            Check(!defaults.QuickStartEnabled && defaults.MeetingId == "" && defaults.ProtectedMeetingPasscode == "", "quick start stays disabled for a new portable copy");
            Check(QuickStart.ValidId("123 4567 8901") && QuickStart.NormalizeId("123-456-789") == "123456789", "normalize formatted meeting IDs");
            Check(!QuickStart.ValidId("12345678") && !QuickStart.ValidId("123456789012") && !QuickStart.ValidId("123456789&x=1"), "reject invalid IDs and injected parameters");
            Check(QuickStart.MeetingIdName("Ident. spotkania / nazwa osobistego linku") && QuickStart.MeetingIdName("Meeting ID or personal link name"), "recognize Zoom 7 ID field despite the extra unnamed edit");
            Check(!QuickStart.MeetingIdName("Wprowadź nazwę") && !QuickStart.MeetingIdName(""), "never put meeting ID into display name or an unidentified extra field");
            Check(QuickStart.MeetingIdValueMatches("123456789 wymagane", "123456789") && QuickStart.MeetingIdValueMatches("123 456 789 required", "123456789"), "verify Zoom 7 input value with required annotation and formatting");
            Check(!QuickStart.MeetingIdValueMatches("1234567890 wymagane", "123456789") && !QuickStart.MeetingIdValueMatches("required", "123456789"), "never accept a different or empty meeting ID");
            foreach (var name in new[] { "Don't connect to audio", "Nie łącz z dźwiękiem", "Не подключать звук" }) Check(QuickStart.AudioOffName(name), "recognize the explicit no-audio choice");
            Check(!QuickStart.AudioOffName("Automatically connect to audio"), "never enable automatic audio connection by mistake");
            foreach (var name in new[] { "Turn off my video", "Wyłącz moje wideo", "Выключить мое видео" }) Check(QuickStart.VideoOffName(name), "recognize the explicit camera-off choice");
            Check(!QuickStart.VideoOffName("Start Video"), "never enable camera instead of disabling it");
            Check(QuickStart.JoinName("Подключиться") && QuickStart.JoinName("Войти в конференцию") &&
                !QuickStart.JoinName("Начать новую конференцию с видео") && !QuickStart.JoinName("Подключиться без видео"),
                "Russian Zoom 7 join button on Home and in the meeting dialog");
            Check(QuickStart.MeetingIdName("Идентификатор конференции или имя персональной ссылки") &&
                QuickStart.AudioOffName("Не подключать звук") && QuickStart.VideoOffName("Выключить мое видео"),
                "Russian Zoom 7 meeting form");
            Check(QuickStart.PasscodeContext("Enter Meeting Passcode") && QuickStart.PasscodeContext("Wpisz kod dostępu do spotkania"), "recognize meeting passcode prompts");
            Check(!QuickStart.PasscodeContext("Sign In Password") && !QuickStart.PasscodeContext("Enter your verification code"), "never treat account sign-in or verification prompts as a meeting passcode");
            Check(MeetingControls.CommandName("Wycisz, Alt+A", "Wycisz") && !MeetingControls.CommandName("Wycisz wszystkich (Alt+M)", "Wycisz"), "self mute cannot match mute-all");
            foreach (var name in new[] { "Rozłącz dźwięk z komputera", "Leave Computer Audio", "Отключить звук компьютера", "Atjungti kompiuterio garsą" }) Check(MeetingControls.LeaveAudioCommand(name), "recognize the localized computer-audio disconnect command");
            Check(MeetingControls.LeaveAudioCommand("Выключить звук компьютера") &&
                !MeetingControls.LeaveAudioCommand("Выключить звук") &&
                !MeetingControls.LeaveAudioCommand("Выключить звук для всех") &&
                !MeetingControls.LeaveAudioCommand("Настройки аудио") &&
                !MeetingControls.LeaveAudioCommand("Завершить конференцию для всех"),
                "Russian disconnect command excludes mute, mute all, audio settings and exit");
            Check(!MeetingControls.LeaveAudioCommand("Leave Meeting") && !MeetingControls.LeaveAudioCommand("End Meeting for All") && !MeetingControls.LeaveAudioCommand("Koniec"), "disconnecting audio never selects a conference exit command");
            Check(MeetingControls.JoinAudioCommand("Подключиться по\u00a0аудио…") &&
                MeetingControls.ComputerAudioCommand("Подключиться с использованием звука компьютера") &&
                !MeetingControls.JoinAudioCommand("Подключиться") && !MeetingControls.LeaveAudioCommand("Выйти из конференции"),
                "Russian audio commands are distinct from joining or leaving a meeting");
            Check(MeetingControls.ParticipantCount("Участники (1)") == 1 && MeetingControls.ParticipantCount("Участники, количество участников: 12, Alt+U") == 12,
                "recognize Russian participant count");
            Check(MeetingControls.ParticipantCount("Участники, закрыть панель, 1 участников, Alt+U") == 1 &&
                MeetingControls.ParticipantCount("Участники, открыть панель, 24 участника, Alt+U") == 24,
                "Zoom 7 puts the Russian count before the noun");
            Check(MeetingControls.UnmutePermissionName("Включить свой звук") &&
                MeetingControls.JoinAudioCommand("Присоединиться по аудио") &&
                MeetingControls.CameraCommand("Включить мое видео, Alt+V", true) &&
                MeetingControls.CameraCommand("Остановить мое видео, Alt+V", false), "Russian toolbar and host permission");
            Check(MeetingControls.ReopenHost(null, 120) && MeetingControls.ReopenHost(700, 120) &&
                !MeetingControls.ReopenHost(250, 520) && !MeetingControls.ReopenHost(250, null), "restore participants above host tools after resizing");
            Check(MeetingControls.ToolbarOffersToOpenPanel("Инструменты организатора, открой панель") &&
                MeetingControls.ToolbarOffersToOpenPanel("Host tools, open panel") &&
                !MeetingControls.ToolbarOffersToOpenPanel("Инструменты организатора, закрыть панель"),
                "use the fast toolbar path only when the host panel explicitly offers to open");
            Check(MeetingControls.IsOpenChat("Чат, закрыть панель, Alt+H") && !MeetingControls.IsOpenChat("Чат, открыть панель, Alt+H") &&
                MeetingControls.PublicTarget("Сообщение все", false, false, true) &&
                MeetingControls.SendName("Отправить сообщение Нажмите Ctrl + Enter для отправки") &&
                !MeetingControls.SendName("Начать новый чат"), "Russian public composer and send action");
            Check(MeetingControls.ComposerValue("Пропуск , Alt+Shift+E", false) == "" &&
                MeetingControls.ComposerValue("Пропуск", false) == "" &&
                MeetingControls.ComposerValue("Пропуск", true) == "Пропуск" &&
                MeetingControls.ComposerValue("Пропуск , Alt+Shift+E", true) == "Пропуск" &&
                MeetingControls.ComposerValue("Привет , Alt+Shift+E", true) == "Привет", "distinguish Zoom shortcut hints from saved drafts");
            Check(MeetingControls.IsClosedChat("Чат, открыть панель, Alt+H") &&
                !MeetingControls.IsClosedChat("Чат, закрыть панель, Alt+H") &&
                !MeetingControls.IsClosedChat("Новый чат, открыть панель"), "open only the closed meeting chat");
            Check(MeetingControls.ChatLine("Сёстры\r\nи братья!\tЧерез 2 минуты") == "Сёстры и братья! Через 2 минуты",
                "typing a multiline announcement must not press Enter or Tab");
            Check(MeetingControls.UnmutePermissionName("Allow participants to unmute themselves") && MeetingControls.UnmutePermissionName("Pozwól uczestnikom na wyłączenie ich wyciszenia"), "recognize the participant permission");
            foreach (var (title, permission, yes, no) in new[] {
                ("Zoom Workplace,Wycisz wszystkich bieżących i nowych uczestników", "Zezwól uczestnikom na samodzielne wyłączanie wyciszenia", "Tak", "Nie"),
                ("Mute all current and new participants?", "Allow participants to unmute themselves", "Yes", "No"),
                ("Zoom Workplace, Выключить звук у всех текущих и новых участников?", "Разрешить участникам включать звук самостоятельно", "Да", "Нет"),
                ("Отключить звук всем текущим и новым участникам", "Разрешить участникам самостоятельно включать свой звук", "Да", "Нет"),
                ("Nutildyti visus esamus ir naujus dalyvius", "Leisti dalyviams patiems įjungti garsą", "Taip", "Ne")
            })
            {
                Check(MeetingControls.MuteAccept(MeetingControls.MuteTitle(title), permission, yes), "recognized mute-all confirmation " + yes);
                Check(!MeetingControls.MuteAccept(true, permission, no) && !MeetingControls.MuteAccept(false, permission, yes) &&
                    !MeetingControls.MuteAccept(true, "Unmute", yes), "never approve an unrelated Yes/No dialog");
            }
            Check(!MeetingControls.MuteTitle("Завершить конференцию для всех?") &&
                !MeetingControls.MuteAccept(false, "Wyłącz własne wyciszenie", "Wycisz wszystkich"), "exclude unrelated dialogs and host toolbar");
            bool allowed = false;
            int toggles = 0;
            void DisablePermission() { allowed = false; toggles++; }
            MeetingControls.RequireMuteLock(() => allowed, DisablePermission);
            Check(!allowed && toggles == 0, "an unchecked self-unmute box stays unchecked");
            allowed = true;
            MeetingControls.RequireMuteLock(() => allowed, DisablePermission);
            Check(!allowed && toggles == 1, "disable self-unmute before accepting");
            bool blocked = false;
            try { MeetingControls.RequireMuteLock(() => true, () => { }); }
            catch (InvalidOperationException) { blocked = true; }
            Check(blocked, "a checkbox which remains checked blocks confirmation");
            var messages = new MeetingMessages();
            Check(!messages.AtStart && !messages.AtEnd && messages.Steps(true).Length == MeetingControls.StartSteps.Length && messages.Steps(false).Length == MeetingControls.StopSteps.Length,
                "existing configurations never send chat by default");
            Check(messages.Steps(true).Last() == "Potwierdzenie blokady mikrofonów uczestników",
                "start checklist presents the final confirmation after muting participants");
            messages.AtStart = true;
            Check(messages.Steps(true).First() == MeetingMessages.StartStep && messages.Steps(false).Length == MeetingControls.StopSteps.Length,
                "greeting is the first step and can be enabled independently");
            messages.AtEnd = true;
            Check(messages.Steps(false).Last() == MeetingMessages.StopStep && messages.Steps(false)[^2] == MeetingControls.StopSteps.Last(),
                "farewell follows restoring unmute permission");
            foreach (var lang in MeetingMessages.Languages)
            {
                messages.Language = lang;
                Check(messages.Render(true, 23).Contains("23 ") && !messages.Render(true, 0).Contains("0") &&
                    !messages.Render(false, 5).Contains('{'), "default messages render for " + lang);
            }
            Check(MeetingMessages.Minutes("pl", 1) == "1 minutę" && MeetingMessages.Minutes("pl", 12) == "12 minut" &&
                MeetingMessages.Minutes("pl", 22) == "22 minuty" && MeetingMessages.Minutes("ru", 21) == "21 минуту" &&
                MeetingMessages.Minutes("ru", 4) == "4 минуты" && MeetingMessages.Minutes("ru", 14) == "14 минут" &&
                MeetingMessages.Minutes("en", 1) == "1 minute" && MeetingMessages.Minutes("lt", 5) == "5 minučių", "minute inflection");
            messages.Language = "ru";
            messages.Update("ru", true, "{min} / {minuty}");
            var savedMessages = System.Text.Json.JsonSerializer.Deserialize<MeetingMessages>(System.Text.Json.JsonSerializer.Serialize(messages))!;
            Check(savedMessages.Render(true, 3) == "3 / 3 минуты" && savedMessages.Template("pl", true) == MeetingMessages.Default("pl", true),
                "message edits survive saving without overwriting other languages");
            Check(MeetingControls.PublicTarget("Основной чат", true, false, false) &&
                MeetingControls.PublicTarget("Do: Wszyscy", false, true, false) &&
                MeetingControls.PublicTarget("Message everyone", false, false, true) &&
                MeetingControls.PublicTarget("Visiems", false, true, false), "public meeting chat evidence");
            Check(!MeetingControls.PublicTarget("Main chat", false, false, false) &&
                !MeetingControls.PublicTarget("Everyone", false, false, false) &&
                !MeetingControls.PublicTarget("Do: Jan", false, true, false) &&
                !MeetingControls.PublicTarget("Everyone (private)", false, true, false) &&
                !MeetingControls.PublicTarget("AI Chat", true, true, true), "reject private, ambiguous and AI chat");
            Check(MeetingControls.UnmutePermissionName("Wyłącz własne wyciszenie") && MeetingControls.UnmutePermissionName("Wyłącz własne wyciszenie, Wł."), "recognize Zoom 7 host-tools permission label and state suffix");
            Check(!MeetingControls.UnmutePermissionName("Wyłącz wyciszenie") && !MeetingControls.UnmutePermissionName("Włącz dźwięk"), "self audio commands cannot be treated as participant permissions");
            Check(!MeetingControls.UnmutePermissionName("Ask all to unmute") && !MeetingControls.UnmutePermissionName("Poproś wszystkich o wyłączenie wyciszenia"), "never request participant microphones to turn on when restoring permission");
            Check(MeetingControls.ParticipantCount("Uczestnicy, otwarty panel, liczba uczestników: 1, Alt+U") == 1, "recognize a meeting with only the host");
            Check(MeetingControls.ParticipantCount("Participants, number of participants: 11, Alt+U") == 11, "do not confuse eleven participants with one");
            Check(MeetingControls.ParticipantCount("Host (Prowadzący, ja, identyfikator uczestnika: 123456)") == null, "participant ID is not a participant count");
            string workerStage = "";
            MeetingWorker.Run("test", text => workerStage = text, CancellationToken.None).GetAwaiter().GetResult();
            Check(workerStage == "worker-test", "worker returns its progress and completes");
            bool timedOut = false;
            try { MeetingWorker.Run("test-timeout", _ => { }, CancellationToken.None, TimeSpan.FromSeconds(1)).GetAwaiter().GetResult(); }
            catch (TimeoutException) { timedOut = true; }
            Check(timedOut, "a stalled worker is stopped within a deadline");
            using (var cancellation = new CancellationTokenSource())
            {
                bool cancelled = false;
                try { MeetingWorker.Run("test-timeout", _ => cancellation.Cancel(), cancellation.Token).GetAwaiter().GetResult(); }
                catch (OperationCanceledException) { cancelled = true; }
                Check(cancelled, "closing the panel cancels its own worker");
            }
            var fresh = System.Text.Json.JsonSerializer.Deserialize<Settings>("{}")!;
            Check(fresh.ZoomAccounts.Count == 0 && fresh.ActiveClientId == "", "a new copy ships without any Zoom account; the user adds their own");
            var accounts = new Settings { ZoomAccounts = [new("Sala A", "abcDEF123_-xyz"), new("Sala B", "QWErty456_-abc")] };
            var saved = System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(new Settings { ZoomAccounts = [new("Sala", "abcDEF123_-xyz")], ZoomAccount = 0 }))!;
            Check(saved.ZoomAccounts.Count == 1 && saved.ZoomAccounts[0].Name == "Sala" && saved.ActiveClientId == "abcDEF123_-xyz", "added, renamed and removed accounts are saved");
            var pollSaved = System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(new Settings { PollEnabled = true, PollMinutes = 12 }))!;
            Check(!new Settings().PollEnabled && new Settings().PollMinutes == 5 && pollSaved.PollEnabled && pollSaved.PollMinutes == 12, "poll is off by default, 5 minutes, and both are saved");
            Check(MeetingControls.CommandName("Опросы/тесты", MeetingControls.Polls) && MeetingControls.CommandName("Polls/Quizzes", MeetingControls.Polls) && MeetingControls.CommandName("Ankiety/quizy", MeetingControls.Polls) && !MeetingControls.CommandName("Дополнительные элементы управления конференциями", MeetingControls.Polls), "Zoom toolbar Polls button is recognised");
            Check(MeetingControls.GridName("Опросы/тесты строка 2, столбец 1 4 из 9 не закреплено", MeetingControls.Polls) && !MeetingControls.GridName("Опросы/тесты", MeetingControls.Polls) && !MeetingControls.GridName("Документы строка 2, столбец 2 5 из 9 не закреплено", MeetingControls.Polls), "Polls tile in Zoom's More grid is recognised");
            Check(new Settings().HostToolsPanel && !System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(new Settings { HostToolsPanel = false }))!.HostToolsPanel, "host tools panel step is on by default and can be switched off");
            Check(new Settings { ZoomAccounts = [new("Sala", "abcDEF123_-xyz")], ZoomAccount = 5 }.ActiveClientId == "abcDEF123_-xyz", "a removed selection falls back to the first account");
            Check(ZoomAccounts.Problem(" ", "abcDEF123_-xyz", [], null) != null && ZoomAccounts.Problem("Sala", "abc def", [], null) != null &&
                ZoomAccounts.Problem("Sala", "ZZZzzz789_-qq", accounts.ZoomAccounts, null) == null &&
                ZoomAccounts.Problem("Inna", "abcDEF123_-xyz", accounts.ZoomAccounts, null) != null &&
                ZoomAccounts.Problem("Sala A", "ZZZzzz789_-qq", accounts.ZoomAccounts, null) != null &&
                ZoomAccounts.Problem("Nowa nazwa", "abcDEF123_-xyz", accounts.ZoomAccounts, 0) == null, "account name and public client ID are checked; renaming keeps its own ID");
            string previousClient = ZoomOAuth.ClientId;
            try
            {
                ZoomOAuth.ClientId = "abcDEF123_-xyz";
                Check(ZoomOAuth.TokenFile.EndsWith(@"\zoom-oauth-abcDEF123_-xyz.dat"), "each Zoom account keeps its own authorization");
                ZoomOAuth.ClientId = "";
                Check(!ZoomOAuth.HasSavedSession, "without an account there is no authorization to use");
            }
            finally { ZoomOAuth.ClientId = previousClient; }
            using (var stream = typeof(Theme).Assembly.GetManifestResourceStream("Ekran.Assets.QuickStart.ico")!)
            using (var expected = new Icon(stream, 32, 32))
            using (var window = Theme.Icon())
            using (var exe = Icon.ExtractAssociatedIcon(Environment.ProcessPath!)!)
            {
                static bool Same(Icon a, Icon b) { using var x = new Icon(a, 32, 32).ToBitmap(); using var y = new Icon(b, 32, 32).ToBitmap(); return x.Size == y.Size && Enumerable.Range(0, 32).All(i => x.GetPixel(i, i) == y.GetPixel(i, i) && x.GetPixel(i, 16) == y.GetPixel(i, 16)); }
                Check(Same(window, expected) && Same(exe, expected), "program file, window and taskbar use the JW + Zoom icon of the quick-start shortcut");
            }
            var protectedCode = QuickStart.Protect("Test-passcode-123");
            Check(protectedCode != "Test-passcode-123" && QuickStart.Unprotect(protectedCode) == "Test-passcode-123", "passcode protection round trip for this Windows user");
            Check(QuickStart.Protect("") == "" && QuickStart.Unprotect("") == "", "optional empty passcode remains empty");
            string shortcutFolder = Path.Combine(Path.GetTempPath(), "ZoomSwitchTest-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(shortcutFolder);
            string shortcutPath = Path.Combine(shortcutFolder, "Test.lnk");
            try
            {
                QuickStartShortcut.Sync(true, shortcutPath);
                Check(File.Exists(shortcutPath), "create shortcut in an isolated test folder");
                object shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
                string previousShortcut = Path.Combine(shortcutFolder, "Przelacznik Zoom - Szybki start.lnk");
                File.Move(shortcutPath, previousShortcut);
                QuickStartShortcut.MigrateShortcut(shell, shortcutPath);
                Check(!File.Exists(previousShortcut) && File.Exists(shortcutPath), "migrate only the application's original desktop shortcut");
                object link = ((dynamic)shell).CreateShortcut(shortcutPath);
                try
                {
                    Check((string)((dynamic)link).Arguments == "--quick-start", "shortcut contains no meeting data or passcode");
                    Check(Path.GetFullPath((string)((dynamic)link).TargetPath).Equals(Path.GetFullPath(Environment.ProcessPath!), StringComparison.OrdinalIgnoreCase), "shortcut targets the portable application");
                    Check((string)((dynamic)link).IconLocation == Path.Combine(shortcutFolder, QuickStartShortcut.IconName) + ",0" && File.Exists(Path.Combine(shortcutFolder, QuickStartShortcut.IconName)), "shortcut uses the bundled two-application icon");
                    ((dynamic)link).Description = "Unrelated user shortcut"; ((dynamic)link).Save();
                }
                finally { System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link); System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell); }
                bool refused = false;
                try { QuickStartShortcut.Sync(false, shortcutPath); } catch (IOException) { refused = true; }
                Check(refused && File.Exists(shortcutPath), "never remove a shortcut owned by someone else");
            }
            finally { if (File.Exists(shortcutPath)) File.Delete(shortcutPath); string iconPath = Path.Combine(shortcutFolder, QuickStartShortcut.IconName); if (File.Exists(iconPath)) File.Delete(iconPath); Directory.Delete(shortcutFolder); }
            Check(defaults.HotkeyKey == 0, "shortcut disabled by default");
            Check(defaults.Fade, "fade enabled by default");
            Check(defaults.Language == "pl", "existing portable settings retain Polish by default");
            Check(Rules.IsSelectionHintClass("ZMonitorNumberIndicator"), "recognize Zoom monitor marker");
            Check(!Rules.IsSelectionHintClass("ConfMultiTabContentWndClass"), "never hide meeting windows");
            Check(!Rules.IsSelectionHintClass("ZPShareEntranceClass"), "never hide share picker");
            Check(!Rules.IsSelectionHintClass("ZPFloatToolbarClass"), "never hide share controls");
            Check(!Rules.IsSelectionHintClass("ZPContentViewWndClass"), "never hide shared content");
            foreach (var language in new[] { "pl", "en", "ru", "lt" })
            {
                L.Set(language);
                Check(L.Language == language, "supported language selected");
                foreach (var item in L.Catalog)
                {
                    var expected = language == "en" ? item.Value.En : language == "ru" ? item.Value.Ru : language == "lt" ? L.Lithuanian[item.Key] : item.Key;
                    Check(!string.IsNullOrWhiteSpace(expected) && L.T(item.Key) == expected, "catalog coverage");
                }
            }
            L.Set("en"); Check(L.T("Настройки") == "Settings", "open panel can change from Russian to English");
            L.Set("ru"); Check(L.T("Settings") == "Настройки", "open panel can change from English to Russian");
            L.Set("lt"); Check(L.T("Settings") == "Nustatymai", "open panel can change to Lithuanian");
            L.Set("en"); Check(L.T("Nustatymai") == "Settings", "open panel can change from Lithuanian");
            L.Set("unsupported"); Check(L.Language == "pl", "invalid language falls back to Polish");
            var oldSettings = System.Text.Json.JsonSerializer.Deserialize<Settings>("{\"HotkeyKey\":65,\"HotkeyModifiers\":3}")!;
            Check(oldSettings.Language == "pl" && oldSettings.HotkeyKey == 65 && !oldSettings.PanelTopmost, "older user settings remain compatible without enabling panel topmost");
            var roundTrip = System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(new Settings { Language = "lt", HotkeyKey = 66, HotkeyModifiers = 2, PanelTopmost = true }))!;
            Check(roundTrip.Language == "lt" && roundTrip.HotkeyKey == 66 && roundTrip.PanelTopmost, "language, shortcut and panel topmost persist together");
            L.Set("pl");
            foreach (var language in new[] { "pl", "en", "ru", "lt" })
            {
                L.Set(language);
                foreach (var caption in new[] { "Dołącz z dźwiękiem z komputera", "Join with Computer Audio", "Войти с использованием звука компьютера", "Prisijungti naudojant kompiuterio garsą" })
                    Check(MeetingControls.ComputerAudioCommand(caption), "recognize the computer-audio command independently of the switcher's UI language");
                Check(!MeetingControls.ComputerAudioCommand("Automatically join audio by computer when joining a meeting") && !MeetingControls.ComputerAudioCommand("Przetestuj głośnik i mikrofon"), "never confuse the persistent auto-connect setting or device test with joining audio");
            }
            L.Set("pl");
            Console.WriteLine($"PASS: {count} checks. No external windows were read or changed."); return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}
