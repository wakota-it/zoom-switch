using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ekran;

internal static class ZoomOAuth
{
    // The public client ID of the Zoom account picked in the settings; each one keeps its own saved authorization.
    internal static string ClientId { get; set; } = "";
    const string Scope = "plugin_sdk:read:connection_meta";
    const int CallbackPort = 53682;
    const string CallbackPath = "/zoom/callback";
    const string Redirect = "http://127.0.0.1:53682/zoom/callback";
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
    internal static string TokenFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ManagerSpotkaniaSdk", $"zoom-oauth-{ClientId}.dat");
    static readonly SemaphoreSlim Gate = new(1, 1);
    internal static bool HasSavedSession => ClientId != "" && File.Exists(TokenFile);

    sealed record Tokens(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("refresh_token")] string RefreshToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn,
        [property: JsonPropertyName("scope")] string? Scope,
        DateTimeOffset ExpiresAt);

    static string Base64Url(byte[] value) => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    static string Query(IEnumerable<KeyValuePair<string, string>> fields) =>
        string.Join("&", fields.Select(field => Uri.EscapeDataString(field.Key) + "=" + Uri.EscapeDataString(field.Value)));

    internal static async Task SignIn(CancellationToken cancellation)
    {
        await Gate.WaitAsync(cancellation).ConfigureAwait(false);
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(TimeSpan.FromMinutes(4));
        var listener = new TcpListener(IPAddress.Loopback, CallbackPort);
        try
        {
            string verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
            string challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
            string state = Base64Url(RandomNumberGenerator.GetBytes(32));
            var authorization = new Dictionary<string, string>
            {
                ["client_id"] = ClientId, ["response_type"] = "code", ["redirect_uri"] = Redirect,
                ["state"] = state, ["code_challenge"] = challenge, ["code_challenge_method"] = "S256"
            };
            listener.Start();
            using (Process.Start(new ProcessStartInfo("https://zoom.us/oauth/authorize?" + Query(authorization))
                { UseShellExecute = true })) { }
            string code = await ReadAuthorizationCode(listener, state, limit.Token).ConfigureAwait(false);
            var tokens = await Exchange(new()
            {
                ["grant_type"] = "authorization_code", ["client_id"] = ClientId, ["code"] = code,
                ["redirect_uri"] = Redirect, ["code_verifier"] = verifier
            }, requireScope: true, limit.Token).ConfigureAwait(false);
            Save(tokens);
        }
        finally
        {
            listener.Stop();
            Gate.Release();
        }
    }

    static async Task<string> ReadAuthorizationCode(TcpListener listener, string state, CancellationToken cancellation)
    {
        while (true)
        {
            using var client = await listener.AcceptTcpClientAsync(cancellation).ConfigureAwait(false);
            using var requestLimit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
            requestLimit.CancelAfter(TimeSpan.FromSeconds(3));
            try
            {
                using var stream = client.GetStream();
                using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
                var line = await reader.ReadLineAsync(requestLimit.Token).ConfigureAwait(false);
                if (line is null || line.Length > 8192) continue;
                string[] request = line.Split(' ');
                var baseUri = new Uri(Redirect);
                bool callback = request.Length == 3 && request[0] == "GET" &&
                    request[1].StartsWith(CallbackPath + "?", StringComparison.Ordinal) &&
                    Uri.TryCreate(baseUri, request[1], out _);
                var query = callback ? System.Web.HttpUtility.ParseQueryString(new Uri(baseUri, request[1]).Query) : null;
                bool verified = query?["state"] == state;
                string? code = verified ? query?["code"] : null;
                string body = code is not null ? "Odebrano zgode Zoom. Wroc do Managera Spotkania SDK." :
                    verified ? "Autoryzacja Zoom nie zostala udzielona." : "To nie jest odpowiedz dla biezacego logowania Zoom.";
                var bytes = Encoding.ASCII.GetBytes(body);
                var headers = Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nCache-Control: no-store\r\nReferrer-Policy: no-referrer\r\nContent-Type: text/plain; charset=utf-8\r\nContent-Length: {bytes.Length}\r\nConnection: close\r\n\r\n");
                await stream.WriteAsync(headers, requestLimit.Token).ConfigureAwait(false);
                await stream.WriteAsync(bytes, requestLimit.Token).ConfigureAwait(false);
                if (code is not null) return code;
                if (verified) throw new InvalidOperationException("Zoom nie udzielił zgody na połączenie.");
            }
            catch (OperationCanceledException) when (!cancellation.IsCancellationRequested) { }
            catch (IOException) when (!cancellation.IsCancellationRequested) { }
        }
    }

    internal static async Task<string> AccessToken(CancellationToken cancellation)
    {
        await Gate.WaitAsync(cancellation).ConfigureAwait(false);
        try
        {
            var tokens = Load() ?? throw new InvalidOperationException(L.T("Połącz konto Zoom w Ustawieniach → Start."));
            if (tokens.ExpiresAt > DateTimeOffset.UtcNow.AddMinutes(2)) return tokens.AccessToken;
            try
            {
                var updated = await Exchange(new()
                {
                    ["grant_type"] = "refresh_token", ["client_id"] = ClientId, ["refresh_token"] = tokens.RefreshToken
                }, requireScope: false, cancellation).ConfigureAwait(false);
                Save(updated);
                return updated.AccessToken;
            }
            catch (InvalidOperationException)
            {
                // Another Manager process may have used the same refresh token a moment earlier.
                await Task.Delay(1500, cancellation).ConfigureAwait(false);
                var saved = Load();
                if (RefreshedElsewhere(tokens.RefreshToken, saved?.RefreshToken, saved?.ExpiresAt, DateTimeOffset.UtcNow)) return saved!.AccessToken;
                throw;
            }
        }
        finally { Gate.Release(); }
    }

    internal static bool RefreshedElsewhere(string used, string? savedRefresh, DateTimeOffset? savedExpiry, DateTimeOffset now) =>
        savedRefresh is not null && savedRefresh != used && savedExpiry > now.AddMinutes(2);

    static Tokens? Load()
    {
        try { return File.Exists(TokenFile) ? JsonSerializer.Deserialize<Tokens>(QuickStart.Unprotect(File.ReadAllText(TokenFile))) : null; }
        catch (Exception e) when (e is IOException or CryptographicException or JsonException or FormatException)
        {
            throw new InvalidOperationException("Na tym koncie Windows połącz Managera z Zoom ponownie.");
        }
    }

    static async Task<Tokens> Exchange(Dictionary<string, string> fields, bool requireScope, CancellationToken cancellation)
    {
        using var form = new FormUrlEncodedContent(fields);
        using var response = await Http.PostAsync("https://zoom.us/oauth/token", form, cancellation).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Zoom odrzucił autoryzację (HTTP {(int)response.StatusCode}). " +
                L.T("Połącz konto Zoom w Ustawieniach → Start."));
        await using var stream = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false);
        var tokens = await JsonSerializer.DeserializeAsync<Tokens>(stream, cancellationToken: cancellation).ConfigureAwait(false);
        if (tokens is null || string.IsNullOrEmpty(tokens.AccessToken) || string.IsNullOrEmpty(tokens.RefreshToken) ||
            tokens.ExpiresIn <= 0 ||
            ((requireScope || tokens.Scope is not null) &&
                !(tokens.Scope ?? "").Split(' ').Contains(Scope, StringComparer.Ordinal)))
            throw new InvalidOperationException("Zoom nie zwrócił pełnej autoryzacji Plugin SDK.");
        return tokens with { ExpiresAt = DateTimeOffset.UtcNow.AddSeconds(tokens.ExpiresIn) };
    }

    static void Save(Tokens tokens)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(TokenFile)!);
        string temporary = TokenFile + ".tmp";
        File.WriteAllText(temporary, QuickStart.Protect(JsonSerializer.Serialize(tokens)));
        File.Move(temporary, TokenFile, overwrite: true);
    }
}
