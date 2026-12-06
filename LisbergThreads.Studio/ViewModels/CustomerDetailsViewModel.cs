using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LisbergThreads.Contracts.Customers;
using LisbergThreads.Contracts.Orders;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio.ViewModels;

public partial class CustomerDetailsViewModel : ViewModelBase, IQueryAttributable
{
    private readonly StudioApi _api;
    private Guid _customerId;

    public CustomerDetailsViewModel(StudioApi api) => _api = api;

    public ObservableCollection<AdminOrderSummaryDto> Orders { get; } = [];

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasCustomer), nameof(FullName), nameof(AccountText))]
    public partial CustomerDetailsDto? Customer { get; set; }

    [ObservableProperty]
    public partial AdminOrderSummaryDto? SelectedOrder { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial bool HasNoOrders { get; set; }

    public bool HasCustomer => Customer is not null;
    public string FullName => Customer is null ? string.Empty : $"{Customer.FirstName} {Customer.LastName}";

    public string AccountText => Customer is null
        ? string.Empty
        : $"{(Customer.IsActive ? "Aktiv konto" : "Deaktiveret konto")} · oprettet {Formatting.Date(Customer.CreatedAt)}";

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("customerId", out var value) && value is Guid customerId) _customerId = customerId;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            var customer = await _api.GetCustomerAsync(_customerId);
            var orders = await _api.GetOrdersAsync(_customerId);
            Customer = customer;
            Orders.Clear();
            foreach (var order in orders) Orders.Add(order);
            HasNoOrders = Orders.Count == 0;
        });
        IsRefreshing = false;
    }

    [RelayCommand]
    private void Call()
    {
        if (string.IsNullOrWhiteSpace(Customer?.PhoneNumber) || !PhoneDialer.Default.IsSupported) return;
        PhoneDialer.Default.Open(Customer.PhoneNumber);
    }

    [RelayCommand]
    private async Task SendEmailAsync()
    {
        if (string.IsNullOrWhiteSpace(Customer?.Email) || !Email.Default.IsComposeSupported) return;
        await Email.Default.ComposeAsync(new EmailMessage { To = [Customer.Email] });
    }

    async partial void OnSelectedOrderChanged(AdminOrderSummaryDto? value)
    {
        if (value is null) return;
        SelectedOrder = null;
        await Shell.Current.GoToAsync("order", new ShellNavigationQueryParameters { ["orderId"] = value.OrderId });
    }
}
