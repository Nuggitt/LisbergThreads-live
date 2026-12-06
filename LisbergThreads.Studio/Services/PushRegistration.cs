namespace LisbergThreads.Studio.Services;

public enum PushStatus
{
    Unknown,
    NotConfigured,
    PermissionDenied,
    Registered,
    Failed
}

// Registers this phone with the API so Ester is notified about new orders. Never throws:
// notifications are a convenience and must not block signing in or using the app.
public sealed class PushRegistration(StudioApi api, SessionService session)
{
    private const string RegisteredTokenKey = "push_registered_token";

    public PushStatus Status { get; private set; }

    public async Task<PushStatus> RegisterAsync()
    {
        if (!PushPlatform.IsConfigured) return Status = PushStatus.NotConfigured;
        try
        {
            var permission = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.PostNotifications>);
            if (permission != PermissionStatus.Granted) return Status = PushStatus.PermissionDenied;

            await RegisterTokenAsync(await PushPlatform.GetTokenAsync());
            return Status = PushStatus.Registered;
        }
        catch (Exception exception)
        {
            // Firebase and Google Play services report problems with various platform exceptions.
            System.Diagnostics.Debug.WriteLine($"Push-registrering fejlede: {exception}");
            return Status = PushStatus.Failed;
        }
    }

    // Firebase may replace the token at any time; the new one is sent when Ester is signed in.
    public async Task OnTokenRefreshedAsync(string token)
    {
        try
        {
            if (await session.HasSessionAsync()) await RegisterTokenAsync(token);
        }
        catch (ApiException exception)
        {
            System.Diagnostics.Debug.WriteLine($"Nyt push-token kunne ikke registreres: {exception.Message}");
        }
    }

    // Called before signing out, while the access token is still valid.
    public async Task UnregisterAsync()
    {
        var token = Preferences.Default.Get<string?>(RegisteredTokenKey, null);
        Status = PushStatus.Unknown;
        if (token is null) return;
        try
        {
            await api.UnregisterPushDeviceAsync(token);
        }
        catch (ApiException exception)
        {
            System.Diagnostics.Debug.WriteLine($"Push-token kunne ikke afmeldes: {exception.Message}");
        }
        Preferences.Default.Remove(RegisteredTokenKey);
    }

    private async Task RegisterTokenAsync(string token)
    {
        await api.RegisterPushDeviceAsync(token);
        Preferences.Default.Set(RegisteredTokenKey, token);
    }
}
