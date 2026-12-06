using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LisbergThreads.Contracts.Customers;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio.ViewModels;

public partial class CustomersViewModel : ViewModelBase
{
    private readonly StudioApi _api;
    private List<CustomerSummaryDto>? _customers;

    public CustomersViewModel(StudioApi api)
    {
        _api = api;
        SearchText = string.Empty;
        IsFirstLoad = true;
    }

    public ObservableCollection<CustomerSummaryDto> Customers { get; } = [];

    [ObservableProperty]
    public partial string SearchText { get; set; }

    [ObservableProperty]
    public partial CustomerSummaryDto? SelectedCustomer { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    // Spinner until the list has been fetched the first time.
    [ObservableProperty]
    public partial bool IsFirstLoad { get; set; }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            _customers = await _api.GetCustomersAsync();
            ApplyFilter();
        });
        IsRefreshing = false;
        IsFirstLoad = false;
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    async partial void OnSelectedCustomerChanged(CustomerSummaryDto? value)
    {
        if (value is null) return;
        SelectedCustomer = null;
        await Shell.Current.GoToAsync("customer", new ShellNavigationQueryParameters { ["customerId"] = value.Id });
    }

    private void ApplyFilter()
    {
        if (_customers is null) return;
        var search = SearchText?.Trim() ?? string.Empty;
        CollectionSync.Sync(Customers, _customers.Where(c => search.Length == 0
                || $"{c.FirstName} {c.LastName}".Contains(search, StringComparison.CurrentCultureIgnoreCase)
                || c.Email.Contains(search, StringComparison.CurrentCultureIgnoreCase))
            .ToList());
        IsEmpty = Customers.Count == 0;
    }
}
