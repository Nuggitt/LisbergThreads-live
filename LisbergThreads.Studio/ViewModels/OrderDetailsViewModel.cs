using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LisbergThreads.Contracts.Orders;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio.ViewModels;

public partial class OrderDetailsViewModel : ViewModelBase, IQueryAttributable
{
    private readonly StudioApi _api;
    private Guid _orderId;

    public OrderDetailsViewModel(StudioApi api)
    {
        _api = api;
        TrackingNumber = string.Empty;
    }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasOrder), nameof(CustomerName), nameof(CreatedText),
         nameof(StatusLabel), nameof(StatusColor), nameof(PaymentText), nameof(TotalText), nameof(AddressText),
         nameof(ShippingText), nameof(ServicePointText), nameof(HasServicePoint), nameof(NextStepText),
         nameof(CanAdvance))]
    public partial OrderDetailsDto? Order { get; set; }

    [ObservableProperty]
    public partial string TrackingNumber { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    public bool HasOrder => Order is not null;
    public string CustomerName => Order is null ? string.Empty : $"{Order.FirstName} {Order.LastName}";
    public string CreatedText => Order is null ? string.Empty : $"Bestilt {Formatting.Date(Order.CreatedAt)}";
    public string StatusLabel => StatusText.Order(Order?.Status);
    public Color StatusColor => StatusText.OrderColor(Order?.Status);

    public string PaymentText => Order is null
        ? string.Empty
        : $"{StatusText.Payment(Order.PaymentStatus)} · {Order.PaymentMethod}";

    public string TotalText => Order is null ? string.Empty : $"I alt {Formatting.Price(Order.Total)}";
    public string AddressText => Order is null ? string.Empty : $"{Order.Address}\n{Order.PostalCode} {Order.City}";

    public string ShippingText => Order?.Shipping is { } shipping
        ? $"{shipping.MethodName} ({shipping.Carrier}) · {Formatting.Price(shipping.Price)}"
        : "Ingen leveringsoplysninger på ordren.";

    public bool HasServicePoint => Order?.Shipping?.ServicePoint is not null;

    public string ServicePointText => Order?.Shipping?.ServicePoint is { } point
        ? string.Join("\n", new[] { point.Name, point.Address, point.Address2, $"{point.PostalCode} {point.City}" }
            .Where(line => !string.IsNullOrWhiteSpace(line)))
        : string.Empty;

    public string NextStepText => StatusText.NextStepAction(Order?.Status);
    public bool CanAdvance => StatusText.NextStatus(Order?.Status) is not null;

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("orderId", out var value) && value is Guid orderId) _orderId = orderId;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(LoadOrderAsync);
        IsRefreshing = false;
    }

    [RelayCommand]
    private async Task AdvanceStatusAsync()
    {
        if (Order is null || StatusText.NextStatus(Order.Status) is not { } next) return;

        var message = $"Ordren for {CustomerName} ændres til \"{StatusText.Order(next)}\".";
        if (next == OrderStatuses.Shipped && Order.PaymentMethod == PaymentMethods.MobilePay)
            message += "\n\nDet reserverede MobilePay-beløb hæves, når ordren markeres som afsendt.";
        if (next == OrderStatuses.Shipped && string.IsNullOrWhiteSpace(Order.TrackingNumber))
            message += "\n\nDer er ikke gemt et trackingnummer endnu.";
        if (!await ConfirmAsync(NextStepText, message, "Ja, fortsæt")) return;

        var order = Order;
        if (await RunAsync(async () =>
            {
                await _api.UpdateOrderStatusAsync(order.OrderId, next);
                await LoadOrderAsync();
            }))
            StatusMessage = $"Ordren er nu {StatusText.Order(next).ToLower(CultureInfo.CurrentCulture)}.";
    }

    [RelayCommand]
    private async Task SaveTrackingAsync()
    {
        if (Order is null) return;
        var order = Order;
        if (await RunAsync(async () =>
            {
                await _api.UpdateTrackingAsync(order.OrderId, TrackingNumber, order.TrackingNumber);
                await LoadOrderAsync();
            }))
            StatusMessage = "Trackingnummeret blev gemt.";
    }

    [RelayCommand]
    private void CallCustomer()
    {
        if (string.IsNullOrWhiteSpace(Order?.Phone) || !PhoneDialer.Default.IsSupported) return;
        PhoneDialer.Default.Open(Order.Phone);
    }

    [RelayCommand]
    private async Task EmailCustomerAsync()
    {
        if (string.IsNullOrWhiteSpace(Order?.Email) || !Email.Default.IsComposeSupported) return;
        await Email.Default.ComposeAsync(new EmailMessage
        {
            To = [Order.Email],
            Subject = $"Din ordre hos Lisberg Threads ({Formatting.Date(Order.CreatedAt)})"
        });
    }

    private async Task LoadOrderAsync()
    {
        var order = await _api.GetOrderAsync(_orderId);
        Order = order;
        TrackingNumber = order.TrackingNumber ?? string.Empty;
    }
}
