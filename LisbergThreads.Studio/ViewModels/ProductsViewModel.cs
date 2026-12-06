using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LisbergThreads.Contracts.Products;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio.ViewModels;

// ToString is the text shown in the filter picker.
public sealed record ProductFilter(string Label, Func<ProductDto, bool> Matches)
{
    public override string ToString() => Label;
}

public partial class ProductsViewModel : ViewModelBase, IQueryAttributable
{
    // ProductDto holds a list, so record equality would treat every reloaded product as changed.
    private static readonly IEqualityComparer<ProductDto> SameVersion = EqualityComparer<ProductDto>.Create(
        (a, b) => a?.Id == b?.Id && a?.RowVersionBase64 == b?.RowVersionBase64,
        p => p.Id.GetHashCode());

    private readonly StudioApi _api;
    private List<ProductDto>? _products;
    private string? _pendingStatus;

    public ProductsViewModel(StudioApi api)
    {
        _api = api;
        Filters =
        [
            new("Alle produkter", _ => true),
            new("Aktive", p => p.IsActive),
            new("Inaktive", p => !p.IsActive),
            new("Udsolgt", p => p.StockQuantity == 0)
        ];
        SelectedFilter = Filters[0];
        SearchText = string.Empty;
        IsFirstLoad = true;
    }

    public IReadOnlyList<ProductFilter> Filters { get; }

    public ObservableCollection<ProductDto> Products { get; } = [];

    [ObservableProperty]
    public partial ProductFilter SelectedFilter { get; set; }

    [ObservableProperty]
    public partial string SearchText { get; set; }

    [ObservableProperty]
    public partial ProductDto? SelectedProduct { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    [ObservableProperty]
    public partial bool IsEmpty { get; set; }

    // Spinner until the list has been fetched the first time.
    [ObservableProperty]
    public partial bool IsFirstLoad { get; set; }

    // Confirmation from the edit page ("Produktet er gemt."), shown once the list has been refreshed.
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("status", out var value) && value is string status) _pendingStatus = status;
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            _products = await _api.GetProductsAsync();
            ApplyFilter();
        });
        IsRefreshing = false;
        IsFirstLoad = false;
        if (_pendingStatus is { } status)
        {
            _pendingStatus = null;
            await ShowStatusAsync(status);
        }
    }

    [RelayCommand]
    private Task AddAsync() => Shell.Current.GoToAsync("product");

    partial void OnSelectedFilterChanged(ProductFilter value) => ApplyFilter();

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    async partial void OnSelectedProductChanged(ProductDto? value)
    {
        if (value is null) return;
        SelectedProduct = null;
        await Shell.Current.GoToAsync("product", new ShellNavigationQueryParameters { ["productId"] = value.Id });
    }

    private void ApplyFilter()
    {
        if (_products is null) return;
        var search = SearchText?.Trim() ?? string.Empty;
        var filter = SelectedFilter ?? Filters[0];
        var shown = _products
            .Where(p => filter.Matches(p)
                && (search.Length == 0 || p.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)))
            .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        CollectionSync.Sync(Products, shown, SameVersion);
        IsEmpty = Products.Count == 0;
    }
}
