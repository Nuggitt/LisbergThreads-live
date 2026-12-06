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

public partial class ProductsViewModel : ViewModelBase
{
    private readonly StudioApi _api;
    private List<ProductDto>? _products;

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

    [RelayCommand]
    private async Task LoadAsync()
    {
        await RunAsync(async () =>
        {
            _products = await _api.GetProductsAsync();
            ApplyFilter();
        });
        IsRefreshing = false;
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
        Products.Clear();
        if (_products is null) return;
        var search = SearchText?.Trim() ?? string.Empty;
        var filter = SelectedFilter ?? Filters[0];
        foreach (var product in _products
                     .Where(p => filter.Matches(p)
                         && (search.Length == 0 || p.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)))
                     .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase))
            Products.Add(product);
        IsEmpty = Products.Count == 0;
    }
}
