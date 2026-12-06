using System.ComponentModel;
using LisbergThreads.Studio.ViewModels;

namespace LisbergThreads.Studio.Views;

public partial class ProductEditPage : ContentPage
{
    private readonly ProductEditViewModel _viewModel;

    public ProductEditPage(ProductEditViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        // The back arrow asks before discarding unsaved changes.
        Shell.SetBackButtonBehavior(this, new BackButtonBehavior { Command = viewModel.CloseCommand });
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    // Loads once; returning from the camera or gallery must not discard unsaved changes.
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCommand.Execute(null);
    }

    // Android's back button and back gesture.
    protected override bool OnBackButtonPressed()
    {
        if (!_viewModel.IsDirty) return base.OnBackButtonPressed();
        _viewModel.CloseCommand.Execute(null);
        return true;
    }

    // The message is at the top while the save button is at the bottom; scroll up so it is seen.
    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProductEditViewModel.ErrorMessage) && _viewModel.HasError)
            await Scroller.ScrollToAsync(0, 0, true);
    }
}
