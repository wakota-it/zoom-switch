using System.Runtime.InteropServices;
using System.Windows.Automation;
using CT = System.Windows.Automation.ControlType;

namespace Ekran;

internal sealed partial class MeetingControls
{
    static readonly string[] OpenChat = ["Czat", "Czat spotkania", "Chat", "Meeting chat", "Чат", "Чат конференции", "Pokalbis", "Pokalbis susitikime"];
    static readonly string[] SendChat = ["Wyślij", "Wyślij wiadomość", "Send", "Send message", "Отправить", "Отправить сообщение", "Siųsti", "Siųsti žinutę"];
    static readonly string[] PublicChat = ["Czat główny", "Główny czat", "Main chat", "Основной чат", "Общий чат", "Главный чат", "Pagrindinis pokalbis"];
    static readonly string[] Audience = ["Wszyscy", "Do: Wszyscy", "Do wszystkich", "Everyone", "To: Everyone", "Everyone in meeting",
        "Все", "Всем", "Кому: Всем", "Все участники", "Visi", "Visiems", "Kam: Visiems"];
    static readonly string[] PublicEditor = ["Wiadomość do wszystkich", "Wiadomość wszyscy", "Napisz do wszystkich", "Wyślij wiadomość do wszystkich",
        "Message everyone", "Message to everyone", "Send a message to everyone", "Сообщение всем", "Сообщение все", "Написать всем",
        "Отправить сообщение всем", "Žinutė visiems", "Siųsti žinutę visiems"];
    static string ChatName(string s) => s.Replace('\u00a0', ' ').Trim().TrimEnd('.', '…');
    static bool ExactChatName(string actual, string[] choices) => choices.Contains(ChatName(actual), StringComparer.OrdinalIgnoreCase);
    internal static bool SendName(string name) => CommandName(name, SendChat) ||
        new[] { "Отправить сообщение Нажмите ", "Send message Press ", "Wyślij wiadomość Naciśnij ", "Siųsti žinutę Paspauskite " }
            .Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && name.Contains("Enter", StringComparison.OrdinalIgnoreCase));
    internal static string ComposerValue(string value, bool sendEnabled)
    {
        const string suffix = " , Alt+Shift+E";
        if (value.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) value = value[..^suffix.Length];
        if (!sendEnabled && value is "Пропуск" or "Blank" or "Puste" or "Pusty" or "Tuščia") return "";
        return value;
    }
    internal static bool PublicTarget(string name, bool selectedTab, bool recipientControl, bool editor)
        => selectedTab && ExactChatName(name, PublicChat) || recipientControl && ExactChatName(name, Audience)
            || editor && ExactChatName(name, PublicEditor);
    static bool IsPublicControl(AutomationElement e)
    {
        var type = e.Cached.ControlType;
        if ((type == CT.TabItem || type == CT.Button || type == CT.RadioButton) && ExactChatName(Name(e), PublicChat))
            return e.TryGetCurrentPattern(SelectionItemPattern.Pattern, out var selection) &&
                ((SelectionItemPattern)selection).Current.IsSelected;
        return PublicTarget(Name(e), false, type == CT.ComboBox || type == CT.SplitButton ||
            type == CT.Button && Name(e).Contains(':'), type == CT.Edit || type == CT.Document);
    }

    readonly record struct Composer(AutomationElement Editor, AutomationElement Send, AutomationElement Scope);
    // Zoom exposes its public rich-text editor as writable but not keyboard-focusable.
    static bool IsComposerField(AutomationElement e) =>
        (e.Cached.ControlType == CT.Edit || e.Cached.ControlType == CT.Document) &&
        Enabled(e) && !e.Current.IsPassword && (e.Current.IsKeyboardFocusable ||
            IsPublicControl(e) && e.TryGetCurrentPattern(ValuePattern.Pattern, out var value) &&
            !((ValuePattern)value).Current.IsReadOnly);
    static Composer? ChatComposer(AutomationElement scope)
    {
        // Require an explicit public destination in the same pane as a unique
        // composer and Send button. Never infer the recipient from a chat message.
        var items = Items(scope, CT.Button, CT.SplitButton, CT.Edit, CT.Document, CT.ComboBox, CT.TabItem, CT.RadioButton)
            .Where(Visible).ToArray();
        if (!items.Any(IsPublicControl)) return null;
        var sends = items.Where(e => (e.Cached.ControlType == CT.Button || e.Cached.ControlType == CT.SplitButton)
            && SendName(Name(e))).ToArray();
        var fields = items.Where(IsComposerField).ToArray();
        if (sends.Length != 1 || fields.Length != 1) return null;
        if (fields[0].Current.ProcessId != sends[0].Current.ProcessId) return null;
        return new(fields[0], sends[0], scope);
    }

    static InvalidOperationException ChatUnavailable() => new(L.T("Sprawdź czat Zoom i odbiorcę „Wszyscy”."));
    Composer? FindComposer()
    {
        foreach (nint h in Roots().Distinct())
        {
            try
            {
                var root = AutomationElement.FromHandle(h);
                var fields = Items(root, CT.Edit, CT.Document).Where(e => Visible(e) && Enabled(e)).ToList();
                foreach (var field in fields.OrderByDescending(IsPublicControl))
                {
                    if (!IsComposerField(field)) continue;
                    var parent = field;
                    for (int i = 0; i < 18; i++)
                    {
                        parent = TreeWalker.ControlViewWalker.GetParent(parent);
                        if (parent == null || parent.Current.ProcessId != pid || parent.Current.NativeWindowHandle == main ||
                            parent.Current.Name == "ContentLeftPanel") break;
                        if (ChatComposer(parent) is { } composer && Automation.Compare(composer.Editor, field)) return composer;
                        if (Automation.Compare(parent, root)) break;
                    }
                }
            }
            catch (ElementNotAvailableException) { }
            catch (COMException) { }
        }
        return null;
    }

    static string ReadMessage(Composer composer)
    {
        var field = composer.Editor;
        if (field.TryGetCurrentPattern(ValuePattern.Pattern, out var value))
            return ComposerValue(((ValuePattern)value).Current.Value, composer.Send.Current.IsEnabled);
        if (field.TryGetCurrentPattern(TextPattern.Pattern, out var text))
            return ((TextPattern)text).DocumentRange.GetText(-1).TrimEnd('\r', '\n');
        throw ChatUnavailable();
    }
    internal void SendAnnouncement(string message, Action<string> mark)
    {
        if (string.IsNullOrWhiteSpace(message)) throw ChatUnavailable();
        EnsureMainVisible();
        var open = Button(OpenChat, true);
        var composer = open is Found button && IsClosedChat(Name(button.Element)) ? null : FindComposer();
        bool openedHere = false;
        try
        {
            if (composer == null)
            {
                if (open == null || IsOpenChat(Name(open.Value.Element))) throw ChatUnavailable();
                Invoke(open.Value);
                openedHere = true;
                for (int i = 0; i < 5 && composer == null; i++)
                {
                    token.WaitHandle.WaitOne(230);
                    composer = FindComposer();
                }
            }
            SubmitAnnouncement(composer ?? throw ChatUnavailable(), message, mark);
            // Zoom has cleared the composer. Restoring panels is a separate operation.
            mark("@sent");
        }
        finally
        {
            if (openedHere)
            {
                snapshots.Clear();
                if (Button(OpenChat, true) is Found close && IsOpenChat(Name(close.Element)))
                {
                    Invoke(close);
                    token.WaitHandle.WaitOne(320);
                    VerifyDockedPanels();
                }
            }
        }
    }

    internal static string ChatLine(string message) => message.ReplaceLineEndings(" ").Replace('\t', ' ');
    void SubmitAnnouncement(Composer target, string message, Action<string> mark)
    {
        if (ReadMessage(target).Length != 0 || target.Send.Current.IsEnabled)
            throw new InvalidOperationException(L.T("W czacie jest już szkic. Nie zmieniono go."));
        CheckSession();
        if (!target.Editor.TryGetCurrentPattern(ValuePattern.Pattern, out var value) || ((ValuePattern)value).Current.IsReadOnly)
            throw ChatUnavailable();
        bool useKeyboard = !target.Editor.Current.IsKeyboardFocusable && IsPublicControl(target.Editor);
        if (!useKeyboard)
        {
            try { ((ValuePattern)value).SetValue(message); }
            catch (Exception ex) when (ex is InvalidOperationException or COMException) { useKeyboard = true; }
        }
        if (useKeyboard)
        {
            if (!PublicTarget(target.Editor.Current.Name, false, false, true)) throw ChatUnavailable();
            var r = target.Editor.Current.BoundingRectangle;
            if (r.IsEmpty || !Native.FocusChat(main, new Point((int)(r.Left + r.Width / 2), (int)(r.Top + r.Height / 2))))
                throw ChatUnavailable();
            token.WaitHandle.WaitOne(180);
            CheckSession();
            if (!target.Editor.Current.HasKeyboardFocus || target.Editor.Current.ProcessId != pid ||
                !PublicTarget(target.Editor.Current.Name, false, false, true) ||
                ReadMessage(target).Length != 0 || target.Send.Current.IsEnabled) throw ChatUnavailable();
            // Never type Return or Tab into Zoom. Either may send or move focus.
            message = ChatLine(message);
            if (!Native.WriteChatLine(main, message, () => target.Editor.Current.HasKeyboardFocus &&
                PublicTarget(target.Editor.Current.Name, false, false, true))) throw ChatUnavailable();
        }
        for (int attempt = 0; attempt < 12; attempt++)
        {
            token.WaitHandle.WaitOne(120);
            if (target.Send.Current.IsEnabled && ReadMessage(target).ReplaceLineEndings() == message.ReplaceLineEndings()) break;
        }
        var ready = ChatComposer(target.Scope) ?? throw ChatUnavailable();
        if (!Automation.Compare(ready.Editor, target.Editor) || !ready.Send.Current.IsEnabled ||
            ReadMessage(ready).ReplaceLineEndings() != message.ReplaceLineEndings() ||
            !ready.Send.TryGetCurrentPattern(InvokePattern.Pattern, out var send)) throw ChatUnavailable();
        CheckSession();
        mark("@sending");
        ((InvokePattern)send).Invoke();
        for (int i = 0; i < 15; i++)
        {
            token.WaitHandle.WaitOne(120);
            if (!ready.Send.Current.IsEnabled && ReadMessage(ready).Length == 0) return;
        }
        throw ChatUnavailable();
    }
    internal static bool IsClosedChat(string name) => CommandName(name, OpenChat) &&
        new[] { "открыть панель", "otwórz panel", "open panel", "atidaryti skydelį" }
            .Any(action => name.Contains(action, StringComparison.OrdinalIgnoreCase));
    internal static bool IsOpenChat(string name) => CommandName(name, OpenChat) &&
        new[] { "закрыть панель", "zamknij panel", "close panel", "uždaryti skydelį" }
            .Any(action => name.Contains(action, StringComparison.OrdinalIgnoreCase));
}
