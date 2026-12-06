using System.Net;
using System.Net.Http.Headers;

namespace LisbergThreads.Studio.Services;

// Adds the access token to API requests. On 401 it renews the session once and repeats the request.
public sealed class AuthTokenHandler(SessionService session) : DelegatingHandler(new HttpClientHandler())
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var accessToken = await session.GetAccessTokenAsync();
        Authorize(request, accessToken);
        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized || accessToken is null) return response;
        if (!await session.RefreshAsync(accessToken, cancellationToken)) return response;

        response.Dispose();
        // Request content (JSON or byte arrays) can be sent again; the message itself cannot.
        var retry = new HttpRequestMessage(request.Method, request.RequestUri)
        {
            Content = request.Content,
            Version = request.Version
        };
        foreach (var header in request.Headers.Where(h => h.Key != "Authorization"))
            retry.Headers.TryAddWithoutValidation(header.Key, header.Value);
        Authorize(retry, await session.GetAccessTokenAsync());
        return await base.SendAsync(retry, cancellationToken);
    }

    private static void Authorize(HttpRequestMessage request, string? accessToken) =>
        request.Headers.Authorization = accessToken is null ? null : new AuthenticationHeaderValue("Bearer", accessToken);
}
