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
            Check(oldSettings.Language == "pl" && oldSettings.HotkeyKey == 65, "older user settings remain compatible");
            var roundTrip = System.Text.Json.JsonSerializer.Deserialize<Settings>(System.Text.Json.JsonSerializer.Serialize(new Settings { Language = "lt", HotkeyKey = 66, HotkeyModifiers = 2 }))!;
            Check(roundTrip.Language == "lt" && roundTrip.HotkeyKey == 66, "language and user shortcut persist together");
            L.Set("pl");
            Console.WriteLine($"PASS: {count} checks. No external windows were read or changed."); return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}
