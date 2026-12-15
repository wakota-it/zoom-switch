using System.Text.RegularExpressions;

namespace Ekran;

// A development Marketplace app accepts only its own Zoom account, so every account brings its own public client ID.
internal sealed record ZoomAccountEntry(string Name, string ClientId);

internal static class ZoomAccounts
{
    internal const string Help = "Każde konto Zoom potrzebuje własnej aplikacji w Zoom Marketplace. Załóż ją raz, zalogowany w przeglądarce na to konto:\r\n\r\n1. Otwórz Zoom Marketplace (przycisk poniżej), kliknij „+” → General App → User-managed → Create.\r\n2. Basic information: włącz „Use public client OAuth”.\r\n3. W polu „PKCE OAuth Redirect URL” wpisz: http://127.0.0.1:53682/zoom/callback\r\n4. W polu „OAuth redirect URL” wpisz: https://zoom.us\r\n5. Features → Access: włącz „Plugin SDK”.\r\n6. Scopes: sprawdź, czy jest plugin_sdk:read:connection_meta. Jeśli nie, dodaj je przez „Add scopes”.\r\n7. Skopiuj „Public client ID” z Basic information.\r\n8. Tutaj kliknij „+”, wpisz nazwę konta i wklej Public client ID.\r\n9. Zaloguj aplikację Zoom na to konto, wybierz je na liście, kliknij „Połącz z Zoom” i zapisz ustawienia.\r\n\r\nClient Secret nie jest potrzebny. Nie wpisuj go nigdzie.";

    // editing: the index of the account being edited, which may keep its own name and ID.
    internal static string? Problem(string name, string clientId, IReadOnlyList<ZoomAccountEntry> accounts, int? editing)
    {
        if (string.IsNullOrWhiteSpace(name)) return L.T("Wpisz nazwę konta.");
        if (!Regex.IsMatch(clientId.Trim(), "^[A-Za-z0-9_-]{10,64}$")) return L.T("Wklej poprawny Public client ID z Zoom Marketplace.");
        for (int i = 0; i < accounts.Count; i++)
        {
            if (i == editing) continue;
            if (accounts[i].Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)) return L.T("Konto o tej nazwie już jest na liście.");
            if (accounts[i].ClientId == clientId.Trim()) return L.T("To konto Zoom już jest na liście.");
        }
        return null;
    }
}

internal sealed class ZoomAccountDialog : Form
{
    internal ZoomAccountEntry? Result { get; private set; }

    internal ZoomAccountDialog(IReadOnlyList<ZoomAccountEntry> accounts, int? editing)
    {
        Text = L.T(editing is null ? "Dodaj konto Zoom" : "Edytuj konto"); Icon = Theme.Icon(); ClientSize = new(460, 250);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false; StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.Dpi; BackColor = Color.White; ForeColor = Color.FromArgb(27, 38, 57); Font = Theme.Font(10);
        var current = editing is int i ? accounts[i] : null;
        Controls.Add(new Label { Text = L.T("Nazwa konta"), Location = new(20, 18), Size = new(420, 24) });
        var name = new TextBox { Location = new(20, 44), Size = new(420, 30), Text = current?.Name ?? "", MaxLength = 60, AccessibleName = L.T("Nazwa konta") };
        Controls.Add(new Label { Text = "Public client ID", Location = new(20, 84), Size = new(420, 24) });
        var id = new TextBox { Location = new(20, 110), Size = new(420, 30), Text = current?.ClientId ?? "", MaxLength = 64, AccessibleName = "Public client ID" };
        var problem = new Label { Location = new(20, 146), Size = new(420, 44), ForeColor = Color.FromArgb(180, 40, 40), Font = Theme.Font(9) };
        var ok = new Button { Text = "OK", Location = new(230, 200), Size = new(100, 32) };
        var cancel = new Button { Text = L.T("Anuluj"), Location = new(340, 200), Size = new(100, 32), DialogResult = DialogResult.Cancel };
        ok.Click += (_, _) =>
        {
            problem.Text = ZoomAccounts.Problem(name.Text, id.Text, accounts, editing) ?? "";
            if (problem.Text.Length > 0) return;
            Result = new(name.Text.Trim(), id.Text.Trim()); DialogResult = DialogResult.OK;
        };
        Controls.AddRange([name, id, problem, ok, cancel]); AcceptButton = ok; CancelButton = cancel;
    }

    internal static void ShowHelp(IWin32Window owner)
    {
        using var help = new Form
        {
            Text = L.T("Jak dodać konto Zoom"), Icon = Theme.Icon(), ClientSize = new(560, 470), FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, AutoScaleMode = AutoScaleMode.Dpi,
            BackColor = Color.White, ForeColor = Color.FromArgb(27, 38, 57), Font = Theme.Font(10), TopMost = true
        };
        help.Controls.Add(new TextBox
        {
            Location = new(20, 20), Size = new(520, 380), Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
            BackColor = Color.White, BorderStyle = BorderStyle.None, Text = L.T(ZoomAccounts.Help), TabStop = false
        });
        var open = new Button { Text = L.T("Otwórz Zoom Marketplace"), Location = new(20, 420), Size = new(240, 32) };
        open.Click += (_, _) => { using (System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://marketplace.zoom.us/user/build") { UseShellExecute = true })) { } };
        var close = new Button { Text = L.T("Zamknij"), Location = new(420, 420), Size = new(120, 32), DialogResult = DialogResult.Cancel };
        help.Controls.AddRange([open, close]); help.CancelButton = close;
        help.ShowDialog(owner);
    }
}
