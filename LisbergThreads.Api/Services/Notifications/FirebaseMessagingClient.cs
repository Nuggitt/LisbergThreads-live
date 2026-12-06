using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace LisbergThreads.Api.Services.Notifications;

public enum PushResult
{
    Sent,
    InvalidToken,
    Failed
}

// Sends notifications through the Firebase Cloud Messaging HTTP v1 API. Signs in with the service
// account (OAuth 2.0 JWT bearer grant) and reuses the access token until shortly before it expires.
public sealed class FirebaseMessagingClient(HttpClient http, IOptions<FirebaseOptions> options,
    ILogger<FirebaseMessagingClient> logger)
{
    private const string TokenEndpoint = "https://oauth2.googleapis.com/token";
    private const string MessagingScope = "https://www.googleapis.com/auth/firebase.messaging";

    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private SigningCredentials? _credentials;
    private string? _accessToken;
    private DateTime _accessTokenExpiresAt;

    public bool IsConfigured => options.Value.IsConfigured;

    public async Task<PushResult> SendAsync(string deviceToken, string title, string body,
        IReadOnlyDictionary<string, string> data, CancellationToken cancellationToken)
    {
        var accessToken = await GetAccessTokenAsync(cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://fcm.googleapis.com/v1/projects/{Uri.EscapeDataString(options.Value.ProjectId)}/messages:send");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = JsonContent.Create(new
        {
            message = new
            {
                token = deviceToken,
                notification = new { title, body },
                data,
                android = new { priority = "HIGH", notification = new { channel_id = "orders" } }
            }
        });

        using var response = await http.SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode) return PushResult.Sent;

        // UNREGISTERED: the app was uninstalled or the token was replaced.
        if (response.StatusCode == HttpStatusCode.NotFound) return PushResult.InvalidToken;
        var error = await response.Content.ReadAsStringAsync(cancellationToken);
        if (response.StatusCode == HttpStatusCode.BadRequest
            && error.Contains("registration token", StringComparison.OrdinalIgnoreCase))
            return PushResult.InvalidToken;

        logger.LogWarning("Firebase afviste en notifikation med status {StatusCode}.", (int)response.StatusCode);
        return PushResult.Failed;
    }

    private async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        await _tokenLock.WaitAsync(cancellationToken);
        try
        {
            if (_accessToken is not null && DateTime.UtcNow < _accessTokenExpiresAt) return _accessToken;

            var now = DateTime.UtcNow;
            var assertion = new JwtSecurityToken(
                issuer: options.Value.ClientEmail,
                audience: TokenEndpoint,
                claims:
                [
                    new Claim("scope", MessagingScope),
                    new Claim(JwtRegisteredClaimNames.Iat, EpochTime.GetIntDate(now).ToString(),
                        ClaimValueTypes.Integer64)
                ],
                notBefore: null,
                expires: now.AddHours(1),
                signingCredentials: GetCredentials());
            using var response = await http.PostAsync(TokenEndpoint, new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["grant_type"] = "urn:ietf:params:oauth:grant-type:jwt-bearer",
                    ["assertion"] = new JwtSecurityTokenHandler().WriteToken(assertion)
                }), cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new InvalidOperationException(
                    $"Firebase-login fejlede med status {(int)response.StatusCode}. Kontrollér Firebase-opsætningen.");

            var token = await response.Content.ReadFromJsonAsync<GoogleAccessToken>(cancellationToken)
                ?? throw new InvalidOperationException("Firebase-login returnerede intet adgangstoken.");
            _accessToken = token.AccessToken;
            _accessTokenExpiresAt = now.AddSeconds(Math.Max(0, token.ExpiresIn - 300));
            return _accessToken;
        }
        finally
        {
            _tokenLock.Release();
        }
    }

    // The RSA key lives as long as this singleton; signature providers cache it between tokens.
    private SigningCredentials GetCredentials()
    {
        if (_credentials is not null) return _credentials;
        var rsa = RSA.Create();
        rsa.ImportFromPem(options.Value.PrivateKey.Replace("\\n", "\n"));
        var key = new RsaSecurityKey(rsa);
        if (!string.IsNullOrWhiteSpace(options.Value.PrivateKeyId)) key.KeyId = options.Value.PrivateKeyId;
        return _credentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);
    }

    private sealed record GoogleAccessToken(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}
