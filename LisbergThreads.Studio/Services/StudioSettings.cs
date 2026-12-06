namespace LisbergThreads.Studio.Services;

// The webshop server the app talks to. Production by default; a development server can be chosen at login.
public static class StudioSettings
{
    public const string ProductionUrl = "https://lisbergthreads.dk/";
    private const string ApiBaseUrlKey = "api_base_url";

    public static string ApiBaseUrl => Preferences.Default.Get(ApiBaseUrlKey, ProductionUrl);

    public static Uri ApiBaseUri => new(ApiBaseUrl);

    public static Uri ApiUri(string relativePath) => new(ApiBaseUri, relativePath);

    public static bool TrySetApiBaseUrl(string? value, out string? error)
    {
        var text = value?.Trim() ?? string.Empty;
        if (!text.EndsWith('/')) text += "/";
        var valid = Uri.TryCreate(text, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps
#if DEBUG
                // Development servers on the local network run without HTTPS.
                || uri.Scheme == Uri.UriSchemeHttp
#endif
            ) && string.IsNullOrEmpty(uri.Query);
        if (!valid)
        {
            error = "Angiv en gyldig serveradresse, fx https://lisbergthreads.dk/";
            return false;
        }

        Preferences.Default.Set(ApiBaseUrlKey, uri!.ToString());
        error = null;
        return true;
    }

    // Product images are stored as "/uploads/products/..." on the server.
    public static Uri? ResolveImageUri(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (url.StartsWith('/')) return new Uri(ApiBaseUri, url.TrimStart('/'));
        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? uri
            : null;
    }
}
