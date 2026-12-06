using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LisbergThreads.Contracts.Products;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio.ViewModels;

// Create or edit a product. Validation happens in the API (ProductValidator); the app only checks
// that price and stock are numbers before sending.
public partial class ProductEditViewModel : ViewModelBase, IQueryAttributable
{
    private const int MaxAdditionalImages = 5;
    private const string TooManyImages = "Et produkt kan have ét hovedbillede og højst 5 ekstra billeder.";

    private readonly StudioApi _api;
    private readonly ProductImageService _images;
    private Guid? _productId;
    private string _rowVersion = string.Empty;
    private bool _loaded;
    private bool _applying;

    public ProductEditViewModel(StudioApi api, ProductImageService images)
    {
        _api = api;
        _images = images;
        _applying = true;
        Name = string.Empty;
        Description = string.Empty;
        Size = string.Empty;
        PriceText = string.Empty;
        StockText = "1";
        IsActive = true;
        _applying = false;
        AdditionalImages.CollectionChanged += (_, _) => MarkDirty();
    }

    public ObservableCollection<string> AdditionalImages { get; } = [];

    [ObservableProperty]
    public partial string Name { get; set; }

    [ObservableProperty]
    public partial string Description { get; set; }

    [ObservableProperty]
    public partial string Size { get; set; }

    [ObservableProperty]
    public partial string PriceText { get; set; }

    [ObservableProperty]
    public partial string StockText { get; set; }

    [ObservableProperty]
    public partial bool IsActive { get; set; }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasMainImage))]
    public partial string? MainImageUrl { get; set; }

    [ObservableProperty]
    public partial string? SelectedImage { get; set; }

    // Shown next to the spinner while photos are uploaded.
    [ObservableProperty]
    public partial string? BusyText { get; set; }

    // The server only deletes products that are inactive in the database.
    [ObservableProperty]
    public partial bool CanDeletePermanently { get; set; }

    // Unsaved changes; leaving the page asks before discarding them.
    public bool IsDirty { get; private set; }

    public bool IsEditing => _productId is not null;
    public string Title => IsEditing ? "Ret produkt" : "Nyt produkt";
    public bool HasMainImage => MainImageUrl is not null;
    private int FreeImageSlots => (MainImageUrl is null ? 1 : 0) + MaxAdditionalImages - AdditionalImages.Count;

    partial void OnNameChanged(string value) => MarkDirty();
    partial void OnDescriptionChanged(string value) => MarkDirty();
    partial void OnSizeChanged(string value) => MarkDirty();
    partial void OnPriceTextChanged(string value) => MarkDirty();
    partial void OnStockTextChanged(string value) => MarkDirty();
    partial void OnIsActiveChanged(bool value) => MarkDirty();
    partial void OnMainImageUrlChanged(string? value) => MarkDirty();

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        _productId = query.TryGetValue("productId", out var value) && value is Guid id ? id : null;
        OnPropertyChanged(nameof(IsEditing));
        OnPropertyChanged(nameof(Title));
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        if (_loaded || _productId is not { } id) return;
        if (!await RunAsync(async () => Apply(await _api.GetProductAsync(id)))) return;
        _loaded = true;
    }

    [RelayCommand]
    private async Task PickImagesAsync()
    {
        if (FreeImageSlots <= 0)
        {
            ErrorMessage = TooManyImages;
            return;
        }
        BusyText = "Uploader billeder …";
        await RunAsync(async () =>
        {
            var urls = await _images.PickAndUploadAsync(FreeImageSlots,
                (current, total) => BusyText = total == 1 ? "Uploader billede …" : $"Uploader billede {current} af {total} …");
            foreach (var url in urls) AddImage(url);
        });
        BusyText = null;
    }

    [RelayCommand]
    private async Task TakePhotoAsync()
    {
        if (FreeImageSlots <= 0)
        {
            ErrorMessage = TooManyImages;
            return;
        }
        BusyText = "Uploader billede …";
        await RunAsync(async () =>
        {
            if (await _images.CaptureAndUploadAsync() is { } url) AddImage(url);
        });
        BusyText = null;
    }

    [RelayCommand]
    private async Task MainImageTappedAsync()
    {
        if (MainImageUrl is null) return;
        if (await Shell.Current.DisplayActionSheetAsync("Hovedbillede", "Annuller", "Fjern billede") != "Fjern billede")
            return;
        MainImageUrl = null;
        if (AdditionalImages.Count > 0)
        {
            MainImageUrl = AdditionalImages[0];
            AdditionalImages.RemoveAt(0);
        }
    }

    async partial void OnSelectedImageChanged(string? value)
    {
        if (value is null) return;
        SelectedImage = null;
        const string makeMain = "Brug som hovedbillede";
        var choice = await Shell.Current.DisplayActionSheetAsync("Ekstra billede", "Annuller", "Fjern billede", makeMain);
        var index = AdditionalImages.IndexOf(value);
        if (index < 0) return;
        if (choice == "Fjern billede")
            AdditionalImages.RemoveAt(index);
        else if (choice == makeMain)
        {
            AdditionalImages.RemoveAt(index);
            if (MainImageUrl is not null) AdditionalImages.Insert(index, MainImageUrl);
            MainImageUrl = value;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Name))
        {
            ErrorMessage = "Produktet skal have et navn.";
            return;
        }
        if (!Formatting.TryParsePrice(PriceText, out var price))
        {
            ErrorMessage = "Angiv prisen som et tal, fx 249,95.";
            return;
        }
        if (!int.TryParse(StockText?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var stock))
        {
            ErrorMessage = "Lagerantal skal være et helt tal på mindst 0.";
            return;
        }

        var description = string.IsNullOrWhiteSpace(Description) ? null : Description.Trim();
        var size = string.IsNullOrWhiteSpace(Size) ? null : Size.Trim();
        var images = AdditionalImages.ToList();
        var saved = await RunAsync(async () =>
        {
            if (_productId is { } id)
                await _api.UpdateProductAsync(id, new UpdateProductDto(Name.Trim(), description, size, price, stock,
                    MainImageUrl, IsActive, _rowVersion, images));
            else
                await _api.CreateProductAsync(new CreateProductDto(Name.Trim(), description, size, price, stock,
                    MainImageUrl, IsActive, images));
        });
        if (saved) await LeaveAsync(IsEditing ? "Produktet er gemt." : "Produktet er oprettet.");
    }

    [RelayCommand]
    private async Task DeletePermanentlyAsync()
    {
        if (_productId is not { } id) return;
        if (!await ConfirmAsync("Slet produkt permanent",
                $"\"{Name}\" slettes permanent. Produkter, der indgår i en ordre eller kurv, kan ikke slettes.",
                "Slet"))
            return;
        if (await RunAsync(() => _api.DeleteProductPermanentlyAsync(id))) await LeaveAsync("Produktet er slettet.");
    }

    // Back arrow and Android's back gesture: unsaved changes are only discarded after confirmation.
    [RelayCommand]
    private async Task CloseAsync()
    {
        if (IsDirty && !await ConfirmAsync("Kassér ændringer?", "Dine ændringer til produktet er ikke gemt.", "Kassér"))
            return;
        IsDirty = false;
        await Shell.Current.GoToAsync("..");
    }

    private async Task LeaveAsync(string confirmation)
    {
        IsDirty = false;
        await Shell.Current.GoToAsync("..", new ShellNavigationQueryParameters { ["status"] = confirmation });
    }

    private void MarkDirty()
    {
        if (!_applying) IsDirty = true;
    }

    private void AddImage(string url)
    {
        if (MainImageUrl is null) MainImageUrl = url;
        else AdditionalImages.Add(url);
    }

    private void Apply(ProductDto product)
    {
        _applying = true;
        Name = product.Name;
        Description = product.Description ?? string.Empty;
        Size = product.Size ?? string.Empty;
        PriceText = Formatting.PriceInput(product.Price);
        StockText = product.StockQuantity.ToString(CultureInfo.InvariantCulture);
        IsActive = product.IsActive;
        MainImageUrl = product.ImageUrl;
        AdditionalImages.Clear();
        foreach (var url in product.AdditionalImageUrls ?? []) AdditionalImages.Add(url);
        CanDeletePermanently = !product.IsActive;
        _rowVersion = product.RowVersionBase64;
        _applying = false;
        IsDirty = false;
    }
}
