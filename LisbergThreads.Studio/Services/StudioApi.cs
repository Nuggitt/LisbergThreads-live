using System.Net.Http.Headers;
using System.Net.Http.Json;
using LisbergThreads.Contracts.Authentication;
using LisbergThreads.Contracts.Customers;
using LisbergThreads.Contracts.Notifications;
using LisbergThreads.Contracts.Orders;
using LisbergThreads.Contracts.Products;

namespace LisbergThreads.Studio.Services;

// The webshop's admin endpoints. All rules (stock, prices, order flow) are enforced by the API;
// rejected requests become an ApiException with the server's Danish message.
public sealed class StudioApi(AuthTokenHandler authTokenHandler)
{
    private readonly HttpClient _http = new(authTokenHandler) { Timeout = TimeSpan.FromSeconds(60) };

    public Task<CurrentUserDto> GetCurrentUserAsync() =>
        GetAsync<CurrentUserDto>("api/auth/me", "Kontoen kunne ikke hentes.");

    public Task<List<AdminOrderSummaryDto>> GetOrdersAsync(Guid? customerId = null) =>
        GetAsync<List<AdminOrderSummaryDto>>(customerId is null ? "api/orders" : $"api/orders?customerId={customerId}",
            "Ordrerne kunne ikke hentes.");

    public Task<OrderDetailsDto> GetOrderAsync(Guid orderId) =>
        GetAsync<OrderDetailsDto>($"api/orders/{orderId}", "Ordren kunne ikke hentes.");

    public Task UpdateOrderStatusAsync(Guid orderId, string status) =>
        SendAsync(HttpMethod.Put, $"api/orders/{orderId}/status", new UpdateOrderStatusDto(status),
            "Ordrestatus kunne ikke ændres.");

    public Task UpdateTrackingAsync(Guid orderId, string? trackingNumber, string? expectedTrackingNumber) =>
        SendAsync(HttpMethod.Put, $"api/orders/{orderId}/tracking",
            new UpdateOrderTrackingDto(trackingNumber, expectedTrackingNumber),
            "Kontrollér trackingnummeret. Det må højst være 100 tegn.");

    public Task<List<ProductDto>> GetProductsAsync() =>
        GetAsync<List<ProductDto>>("api/products/all", "Produkterne kunne ikke hentes.");

    public Task<ProductDto> GetProductAsync(Guid productId) =>
        GetAsync<ProductDto>($"api/products/{productId}", "Produktet kunne ikke hentes.");

    public Task<ProductDto> CreateProductAsync(CreateProductDto product) =>
        SendAsync<ProductDto>(HttpMethod.Post, "api/products", product,
            "Kontrollér navn, pris, lagerantal og billeder.");

    public Task<ProductDto> UpdateProductAsync(Guid productId, UpdateProductDto product) =>
        SendAsync<ProductDto>(HttpMethod.Put, $"api/products/{productId}", product,
            "Kontrollér navn, pris, lagerantal og billeder.");

    public Task DeleteProductPermanentlyAsync(Guid productId) =>
        SendAsync(HttpMethod.Delete, $"api/products/{productId}/permanent", null,
            "Produktet kunne ikke slettes.");

    public async Task<string> UploadProductImageAsync(byte[] jpeg, string fileName)
    {
        using var file = new ByteArrayContent(jpeg);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/jpeg");
        using var content = new MultipartFormDataContent { { file, "file", fileName } };
        using var request = new HttpRequestMessage(HttpMethod.Post, StudioSettings.ApiUri("api/uploads/product-image"))
            { Content = content };
        using var response = await SendAsync(request, "Billedet kunne ikke uploades.");
        return (await ReadAsync<UploadImageResponse>(response)).ImageUrl;
    }

    public Task<List<CustomerSummaryDto>> GetCustomersAsync() =>
        GetAsync<List<CustomerSummaryDto>>("api/customers", "Kunderne kunne ikke hentes.");

    public Task<CustomerDetailsDto> GetCustomerAsync(Guid customerId) =>
        GetAsync<CustomerDetailsDto>($"api/customers/{customerId}", "Kunden kunne ikke hentes.");

    public Task RegisterPushDeviceAsync(string token) =>
        SendAsync(HttpMethod.Put, "api/notifications/devices", new PushDeviceDto(token),
            "Notifikationer kunne ikke aktiveres.");

    public Task UnregisterPushDeviceAsync(string token) =>
        SendAsync(HttpMethod.Delete, "api/notifications/devices", new PushDeviceDto(token),
            "Notifikationer kunne ikke slås fra.");

    private async Task<T> GetAsync<T>(string path, string fallback)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, StudioSettings.ApiUri(path));
        using var response = await SendAsync(request, fallback);
        return await ReadAsync<T>(response);
    }

    private async Task SendAsync(HttpMethod method, string path, object? body, string fallback)
    {
        using var request = CreateRequest(method, path, body);
        using var _ = await SendAsync(request, fallback);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object body, string fallback)
    {
        using var request = CreateRequest(method, path, body);
        using var response = await SendAsync(request, fallback);
        return await ReadAsync<T>(response);
    }

    private static HttpRequestMessage CreateRequest(HttpMethod method, string path, object? body) =>
        new(method, StudioSettings.ApiUri(path)) { Content = body is null ? null : JsonContent.Create(body) };

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, string fallback)
    {
        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request);
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            throw new ApiException(request.Method == HttpMethod.Get ? ApiErrors.Offline : ApiErrors.Unconfirmed);
        }

        if (response.IsSuccessStatusCode) return response;
        using (response) throw await ApiErrors.CreateAsync(response, fallback);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>()
                ?? throw new ApiException("Serveren returnerede et tomt svar.");
        }
        catch (System.Text.Json.JsonException)
        {
            throw new ApiException("Serveren returnerede et ugyldigt svar.");
        }
    }
}
