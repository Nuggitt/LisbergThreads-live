using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LisbergThreads.Contracts.Orders;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio.ViewModels;

// ToString is the text shown in the filter picker.
public sealed record StatusFilter(string Label, string? Status)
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
            new("Alle ordrer", null),
            .. OrderStatuses.All.Select(status => new StatusFilter(StatusText.Order(status), status))
        ];
        SelectedFilter = Filters[0];
    }

    public IReadOnlyList<StatusFilter> Filters { get; }

    public ObservableCollection<AdminOrderSummaryDto> Orders { get; } = [];

    [ObservableProperty]
    public partial StatusFilter SelectedFilter { get; set; }

    [ObservableProperty]
    public partial AdminOrderSummaryDto? SelectedOrder { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            _orders = await _api.GetOrdersAsync();
            ApplyFilter();
        });
        IsRefreshing = false;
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
        Orders.Clear();
        if (_orders is null) return;
        var status = SelectedFilter?.Status;
        foreach (var order in _orders.Where(o => status is null || o.Status == status))
            Orders.Add(order);
        IsEmpty = Orders.Count == 0;
    }
}
