using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LisbergThreads.Contracts.Orders;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio.ViewModels;

// ToString is the text shown in the filter picker. Statuses null shows every order.
public sealed record StatusFilter(string Label, IReadOnlyCollection<string>? Statuses, string EmptyText)
{
    public override string ToString() => Label;
}

public partial class OrdersViewModel : ViewModelBase
{
    private readonly StudioApi _api;
    private List<AdminOrderSummaryDto>? _orders;

    public OrdersViewModel(StudioApi api)
    {
        _api = api;
        Filters =
        [
            // Default: what still needs work, so finished orders do not hide new ones.
            new("Skal behandles", [OrderStatuses.Placed, OrderStatuses.Confirmed, OrderStatuses.Shipped],
                "Ingen ordrer skal behandles lige nu."),
            new("Alle ordrer", null, "Der er ingen ordrer endnu."),
            .. OrderStatuses.All.Select(status => new StatusFilter(StatusText.Order(status), [status],
                $"Ingen ordrer med status \"{StatusText.Order(status)}\"."))
        ];
        SelectedFilter = Filters[0];
        IsFirstLoad = true;
    }

    public IReadOnlyList<StatusFilter> Filters { get; }

    public ObservableCollection<AdminOrderSummaryDto> Orders { get; } = [];

    [ObservableProperty, NotifyPropertyChangedFor(nameof(EmptyText))]
    public partial StatusFilter SelectedFilter { get; set; }

    [ObservableProperty]
    public partial AdminOrderSummaryDto? SelectedOrder { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    // Spinner until the list has been fetched the first time.
    [ObservableProperty]
    public partial bool IsFirstLoad { get; set; }

    public string EmptyText => SelectedFilter?.EmptyText ?? string.Empty;

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            _orders = await _api.GetOrdersAsync();
            ApplyFilter();
        });
        IsRefreshing = false;
        IsFirstLoad = false;
    }

    partial void OnSelectedFilterChanged(StatusFilter value) => ApplyFilter();

    async partial void OnSelectedOrderChanged(AdminOrderSummaryDto? value)
    {
        if (value is null) return;
        SelectedOrder = null;
        await Shell.Current.GoToAsync("order", new ShellNavigationQueryParameters { ["orderId"] = value.OrderId });
    }

    private void ApplyFilter()
    {
        if (_orders is null) return;
        var statuses = SelectedFilter?.Statuses;
        CollectionSync.Sync(Orders, _orders.Where(o => statuses is null || statuses.Contains(o.Status)).ToList());
        IsEmpty = Orders.Count == 0;
    }
}
