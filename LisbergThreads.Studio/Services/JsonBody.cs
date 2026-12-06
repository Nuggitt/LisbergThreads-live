using System.Text;
using System.Text.Json;

namespace LisbergThreads.Studio.Services;

internal static class JsonBody
{
    // JSON with a known Content-Length. PostAsJsonAsync/JsonContent stream the body chunked, which
    // Android sends over HTTP/1.1; Simply's IIS answers such requests with 502 before they reach the API.
    public static StringContent Create(object value) =>
        new(JsonSerializer.Serialize(value, value.GetType(), JsonSerializerOptions.Web), Encoding.UTF8,
            "application/json");
}
