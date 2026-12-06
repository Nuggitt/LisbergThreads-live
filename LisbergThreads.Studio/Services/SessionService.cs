using System.Net;
using System.Net.Http.Json;
using LisbergThreads.Contracts.Authentication;

namespace LisbergThreads.Studio.Services;

// Ester's sign-in. The access token (1 hour) and refresh token (30 days, replaced at every refresh)
// are kept in Android's encrypted SecureStorage.
public sealed class SessionService
{
    private const string AccessTokenKey = "studio_access_token";
    private const string RefreshTokenKey = "studio_refresh_token";

    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(30) };
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private string? _accessToken;
    private string? _refreshToken;
    private bool _loaded;

    // Raised when the server no longer accepts the session, e.g. after 30 days or a password change.
    public event EventHandler? SessionEnded;

    public async Task<bool> HasSessionAsync()
    {
        await LoadAsync();
        return _refreshToken is not null;
    }

    public async Task<string?> GetAccessTokenAsync()
    {
        await LoadAsync();
        return _accessToken;
    }

    public async Task SignInAsync(string email, string password)
    {
        AppSessionResponse session;
        try
        {
            using var response = await _http.PostAsync(StudioSettings.ApiUri("api/auth/app/login"),
                JsonBody.Create(new LoginRequest(email.Trim(), password)));
            if (!response.IsSuccessStatusCode)
                throw await ApiErrors.CreateAsync(response, "Login mislykkedes. Prøv igen.");
            session = await ReadSessionAsync(response);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException(ApiErrors.Offline);
        }

        await StoreAsync(session);
    }

    // Called after a request was rejected with 401. Concurrent callers share one refresh, because the
    // server ends every app session if a replaced refresh token is used again.
    public async Task<bool> RefreshAsync(string rejectedAccessToken, CancellationToken cancellationToken)
    {
        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            await LoadAsync();
            if (_accessToken != rejectedAccessToken) return _accessToken is not null;
            if (_refreshToken is null) return false;

            using var response = await _http.PostAsync(StudioSettings.ApiUri("api/auth/app/refresh"),
                JsonBody.Create(new RefreshSessionRequest(_refreshToken)), cancellationToken);
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.BadRequest)
            {
                Clear();
                SessionEnded?.Invoke(this, EventArgs.Empty);
                return false;
            }
            if (!response.IsSuccessStatusCode)
                throw await ApiErrors.CreateAsync(response, "Sessionen kunne ikke fornyes. Prøv igen.");

            await StoreAsync(await ReadSessionAsync(response));
            return true;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    // Signs out locally first; revoking the refresh token on the server is best effort.
    public async Task SignOutAsync()
    {
        await LoadAsync();
        var refreshToken = _refreshToken;
        Clear();
        if (refreshToken is null) return;
        try
        {
            using var _ = await _http.PostAsync(StudioSettings.ApiUri("api/auth/app/logout"),
                JsonBody.Create(new RefreshSessionRequest(refreshToken)));
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // The token expires on its own; the phone no longer has it.
        }
    }

    private static async Task<AppSessionResponse> ReadSessionAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<AppSessionResponse>()
        ?? throw new ApiException("Serveren returnerede et ugyldigt svar.");

    private async Task LoadAsync()
    {
        if (_loaded) return;
        try
        {
            _accessToken = await SecureStorage.Default.GetAsync(AccessTokenKey);
            _refreshToken = await SecureStorage.Default.GetAsync(RefreshTokenKey);
        }
        catch (Exception)
        {
            // The Android keystore cannot decrypt values from a reinstall or restore; sign in again.
            SecureStorage.Default.RemoveAll();
            _accessToken = _refreshToken = null;
        }
        _loaded = true;
    }

    private async Task StoreAsync(AppSessionResponse session)
    {
        await SecureStorage.Default.SetAsync(AccessTokenKey, session.Token);
        await SecureStorage.Default.SetAsync(RefreshTokenKey, session.RefreshToken);
        _accessToken = session.Token;
        _refreshToken = session.RefreshToken;
        _loaded = true;
    }

    private void Clear()
    {
        SecureStorage.Default.Remove(AccessTokenKey);
        SecureStorage.Default.Remove(RefreshTokenKey);
        _accessToken = _refreshToken = null;
        _loaded = true;
    }
}
