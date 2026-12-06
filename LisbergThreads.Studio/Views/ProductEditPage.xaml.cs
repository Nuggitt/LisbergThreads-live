using LisbergThreads.Studio.ViewModels;

namespace LisbergThreads.Studio.Views;

public partial class ProductEditPage : ContentPage
{
    private readonly ProductEditViewModel _viewModel;

    public ProductEditPage(ProductEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    // Loads once; returning from the camera or gallery must not discard unsaved changes.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCommand.Execute(null);
    }
}
