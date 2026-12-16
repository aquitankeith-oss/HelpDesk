using System.Net.Http.Headers;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HelpDesk.Data;
using HelpDesk.Models;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Services;

public interface IGoogleMailService
{
    string CreateAuthorizationUrl(int userId, string redirectUri);
    Task<ServiceResult> CompleteAuthorizationAsync(int userId, string code, string state, string redirectUri);
    Task<ServiceResult> DisconnectAsync(int userId);
    Task<ServiceResult> SendAsync(int userId, string recipient, string subject, string body);
}

public sealed class GoogleMailService : IGoogleMailService
{
    private const string GmailSendScope = "https://www.googleapis.com/auth/gmail.send";
    private const string UserInfoScope = "https://www.googleapis.com/auth/userinfo.email";
    private readonly ApplicationDbContext _db;
    private readonly IHttpClientFactory _clients;
    private readonly IConfiguration _configuration;
    private readonly IDataProtector _protector;

    public GoogleMailService(ApplicationDbContext db, IHttpClientFactory clients,
        IConfiguration configuration, IDataProtectionProvider protectionProvider)
    {
        _db = db;
        _clients = clients;
        _configuration = configuration;
        _protector = protectionProvider.CreateProtector("HelpDesk.GoogleMail.RefreshToken.v1");
    }

    public string CreateAuthorizationUrl(int userId, string redirectUri)
    {
        var clientId = _configuration["GoogleOAuth:ClientId"];
        if (string.IsNullOrWhiteSpace(clientId))
            throw new InvalidOperationException("Google OAuth ClientId is not configured.");

        var state = _protector.Protect($"{userId}|{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}|{Guid.NewGuid():N}");
        var query = new Dictionary<string, string>
        {
            ["client_id"] = clientId, ["redirect_uri"] = redirectUri,
            ["response_type"] = "code", ["scope"] = $"{GmailSendScope} {UserInfoScope}",
            ["access_type"] = "offline", ["prompt"] = "consent",
            ["include_granted_scopes"] = "true", ["state"] = state
        };
        return "https://accounts.google.com/o/oauth2/v2/auth?" +
            string.Join("&", query.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
    }

    public async Task<ServiceResult> CompleteAuthorizationAsync(int userId, string code, string state, string redirectUri)
    {
        if (!TryValidateState(userId, state))
            return ServiceResult.Fail("The Google connection request expired or could not be verified. Please try again.");

        var clientId = _configuration["GoogleOAuth:ClientId"];
        var clientSecret = _configuration["GoogleOAuth:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            return ServiceResult.Fail("Google OAuth is not configured. Ask the system administrator to configure the Google client credentials.");

        try
        {
            using var token = await ExchangeCodeAsync(code, redirectUri, clientId, clientSecret);
            var accessToken = ReadString(token, "access_token");
            var refreshToken = ReadString(token, "refresh_token");
            if (string.IsNullOrWhiteSpace(accessToken))
                return ServiceResult.Fail("Google did not return an access token. Please reconnect your account.");

            var email = await GetGoogleEmailAsync(accessToken);
            if (string.IsNullOrWhiteSpace(email))
                return ServiceResult.Fail("Google did not provide a verified email address for this account.");

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null)
                return ServiceResult.Fail("The administrator account could not be found.");

            if (!string.IsNullOrWhiteSpace(refreshToken))
            {
                user.GoogleRefreshTokenProtected = _protector.Protect(refreshToken);
            }
            else if (string.IsNullOrWhiteSpace(user.GoogleRefreshTokenProtected) ||
                     !string.Equals(user.GoogleEmail, email, StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult.Fail("Google did not issue a refresh token for this account. Revoke HelpDesk access in your Google Account and connect again.");
            }

            user.GoogleEmail = email;
            user.GoogleConnectedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return ServiceResult.Ok(user.Id);
        }
        catch (HttpRequestException)
        {
            return ServiceResult.Fail("Google could not complete the connection. Check your OAuth configuration and try again.");
        }
        catch (JsonException)
        {
            return ServiceResult.Fail("Google returned an unexpected response. Please try connecting again.");
        }
        catch (CryptographicException)
        {
            return ServiceResult.Fail("The saved Google connection could not be protected. Please contact the system administrator.");
        }
    }

    public async Task<ServiceResult> DisconnectAsync(int userId)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null) return ServiceResult.Fail("The administrator account could not be found.");
        if (!string.IsNullOrWhiteSpace(user.GoogleRefreshTokenProtected))
        {
            try
            {
                var refreshToken = _protector.Unprotect(user.GoogleRefreshTokenProtected);
                var client = _clients.CreateClient();
                using var revokeResponse = await client.PostAsync("https://oauth2.googleapis.com/revoke",
                    new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = refreshToken }));
                // Local disconnect must still complete if Google is temporarily unavailable.
            }
            catch (Exception ex) when (ex is HttpRequestException or CryptographicException or FormatException)
            {
                // Removing the local token prevents HelpDesk from using it again.
            }
        }

        user.GoogleEmail = null;
        user.GoogleRefreshTokenProtected = null;
        user.GoogleConnectedAt = null;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok(userId);
    }

    public async Task<ServiceResult> SendAsync(int userId, string recipient, string subject, string body)
    {
        if (!MailAddress.TryCreate(recipient, out var recipientAddress) ||
            recipientAddress.Address.Contains('\r') || recipientAddress.Address.Contains('\n'))
            return ServiceResult.Fail("The visitor email address is invalid.");

        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (user is null || string.IsNullOrWhiteSpace(user.GoogleEmail) ||
            string.IsNullOrWhiteSpace(user.GoogleRefreshTokenProtected))
            return ServiceResult.Fail("Connect your Gmail account in Account Settings before replying to visitors.");

        try
        {
            var refreshToken = _protector.Unprotect(user.GoogleRefreshTokenProtected);
            var accessToken = await RefreshAccessTokenAsync(refreshToken);
            var encodedSubject = EncodeSubject(subject);
            var mime = new StringBuilder()
                .Append("To: ").Append(recipientAddress.Address).Append("\r\n")
                .Append("From: ").Append(user.GoogleEmail).Append("\r\n")
                .Append("Subject: ").Append(encodedSubject).Append("\r\n")
                .Append("MIME-Version: 1.0\r\n")
                .Append("Content-Type: text/plain; charset=UTF-8\r\n")
                .Append("Content-Transfer-Encoding: base64\r\n\r\n")
                .Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(body), Base64FormattingOptions.InsertLineBreaks)).Append("\r\n").ToString();
            var raw = Convert.ToBase64String(Encoding.UTF8.GetBytes(mime))
                .TrimEnd('=').Replace('+', '-').Replace('/', '_');

            var client = _clients.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post,
                "https://gmail.googleapis.com/gmail/v1/users/me/messages/send");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            request.Content = new StringContent(JsonSerializer.Serialize(new { raw }), Encoding.UTF8, "application/json");
            using var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return ServiceResult.Fail("Gmail could not send the reply. Reconnect your Gmail account and try again.");
            return ServiceResult.Ok();
        }
        catch (HttpRequestException)
        {
            return ServiceResult.Fail("Gmail is temporarily unavailable. Please try again.");
        }
        catch (JsonException)
        {
            return ServiceResult.Fail("Google returned an unexpected response. Please reconnect your account.");
        }
        catch (CryptographicException)
        {
            return ServiceResult.Fail("Your saved Gmail connection cannot be decrypted. Reconnect your Gmail account.");
        }
        catch (FormatException)
        {
            return ServiceResult.Fail("Your saved Gmail connection is invalid. Reconnect your Gmail account.");
        }
    }

    private bool TryValidateState(int userId, string state)
    {
        try
        {
            var parts = _protector.Unprotect(state).Split('|');
            return parts.Length == 3 &&
                int.TryParse(parts[0], out var stateUserId) && stateUserId == userId &&
                long.TryParse(parts[1], out var issuedAt) &&
                DateTimeOffset.UtcNow.ToUnixTimeSeconds() - issuedAt is >= 0 and <= 600;
        }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException)
        {
            return false;
        }
    }

    private async Task<JsonDocument> ExchangeCodeAsync(string code, string redirectUri, string clientId, string clientSecret)
    {
        var client = _clients.CreateClient();
        using var response = await client.PostAsync("https://oauth2.googleapis.com/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = code, ["client_id"] = clientId, ["client_secret"] = clientSecret,
                ["redirect_uri"] = redirectUri, ["grant_type"] = "authorization_code"
            }));
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private async Task<string> GetGoogleEmailAsync(string accessToken)
    {
        var client = _clients.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v2/userinfo");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var verified = document.RootElement.TryGetProperty("verified_email", out var flag) && flag.ValueKind == JsonValueKind.True;
        return verified ? ReadString(document, "email") ?? string.Empty : string.Empty;
    }

    private async Task<string> RefreshAccessTokenAsync(string refreshToken)
    {
        var clientId = _configuration["GoogleOAuth:ClientId"];
        var clientSecret = _configuration["GoogleOAuth:ClientSecret"];
        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret))
            throw new HttpRequestException("Google OAuth client credentials are not configured.");
        var client = _clients.CreateClient();
        using var response = await client.PostAsync("https://oauth2.googleapis.com/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = clientId, ["client_secret"] = clientSecret,
                ["refresh_token"] = refreshToken, ["grant_type"] = "refresh_token"
            }));
        response.EnsureSuccessStatusCode();
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return ReadString(document, "access_token")
            ?? throw new JsonException("Google did not return an access token.");
    }

    private static string EncodeSubject(string subject)
    {
        var encodedWords = new List<string>();
        var chunk = new StringBuilder();
        var byteCount = 0;

        foreach (var rune in subject.EnumerateRunes())
        {
            var value = rune.ToString();
            var runeBytes = Encoding.UTF8.GetByteCount(value);
            if (byteCount + runeBytes > 42 && chunk.Length > 0)
            {
                encodedWords.Add($"=?UTF-8?B?{Convert.ToBase64String(Encoding.UTF8.GetBytes(chunk.ToString()))}?=");
                chunk.Clear();
                byteCount = 0;
            }

            chunk.Append(value);
            byteCount += runeBytes;
        }

        if (chunk.Length > 0)
            encodedWords.Add($"=?UTF-8?B?{Convert.ToBase64String(Encoding.UTF8.GetBytes(chunk.ToString()))}?=");

        return string.Join("\r\n ", encodedWords);
    }

    private static string? ReadString(JsonDocument document, string propertyName) =>
        document.RootElement.TryGetProperty(propertyName, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() : null;
}
