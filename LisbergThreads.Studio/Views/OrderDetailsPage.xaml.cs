using System.ComponentModel;
using LisbergThreads.Studio.ViewModels;

namespace LisbergThreads.Studio.Views;

public partial class OrderDetailsPage : ContentPage
{
    private readonly OrderDetailsViewModel _viewModel;

    public OrderDetailsPage(OrderDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCommand.Execute(null);
    }

    // Errors are shown at the top; scroll up so they are seen. Confirmations are not scrolled to, so
    // copying the address further down does not move the page.
    private async void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(OrderDetailsViewModel.ErrorMessage) && _viewModel.HasError)
            await Scroller.ScrollToAsync(0, 0, true);
    }
}
