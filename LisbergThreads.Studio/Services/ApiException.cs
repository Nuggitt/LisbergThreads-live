using System.Net;
using System.Text.Json;

namespace LisbergThreads.Studio.Services;

// A request the server rejected or that could not be completed. Message is Danish and shown to the user.
public sealed class ApiException(string message, HttpStatusCode? statusCode = null) : Exception(message)
{
    public HttpStatusCode? StatusCode { get; } = statusCode;
}

internal static class ApiErrors
{
    public const string Offline = "Ingen forbindelse til serveren. Kontrollér internetforbindelsen, og prøv igen.";

    public const string Unconfirmed =
        "Ændringen kunne ikke bekræftes. Hent data igen, og kontrollér om den blev gemt, før du prøver igen.";

    // The API returns business rule messages as plain Danish text and validation errors as problem details.
    public static async Task<ApiException> CreateAsync(HttpResponseMessage response, string fallback)
    {
        var message = await ReadMessageAsync(response) ?? response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Din session er udløbet. Log ind igen.",
            HttpStatusCode.Forbidden => "Du har ikke adgang til denne handling.",
            HttpStatusCode.NotFound => "Det blev ikke fundet. Det kan være slettet.",
            HttpStatusCode.Conflict => "Data er ændret i mellemtiden. Hent igen, og prøv igen.",
            HttpStatusCode.RequestEntityTooLarge => "Filen er for stor.",
            HttpStatusCode.TooManyRequests => "For mange forsøg. Vent et øjeblik, og prøv igen.",
            >= HttpStatusCode.InternalServerError => "Serveren svarede med en fejl. Prøv igen senere.",
            _ => fallback
        };
        return new ApiException(message, response.StatusCode);
    }

    private static async Task<string?> ReadMessageAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(body)) return null;
        var mediaType = response.Content.Headers.ContentType?.MediaType;
        if (mediaType == "text/plain") return body.Trim();
        if (mediaType is not ("application/json" or "application/problem+json")) return null;

        try
        {
            using var json = JsonDocument.Parse(body);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (root.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
            {
                foreach (var field in errors.EnumerateObject())
                {
                    if (field.Value.ValueKind != JsonValueKind.Array) continue;
                    foreach (var error in field.Value.EnumerateArray())
                        if (error.ValueKind == JsonValueKind.String && error.GetString() is { Length: > 0 } text)
                            return text;
                }
            }

            return root.TryGetProperty("message", out var message) && message.ValueKind == JsonValueKind.String
                ? message.GetString()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
