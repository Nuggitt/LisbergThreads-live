using LisbergThreads.Studio.ViewModels;

namespace LisbergThreads.Studio.Views;

public partial class OrderDetailsPage : ContentPage
{
    private readonly OrderDetailsViewModel _viewModel;

    public OrderDetailsPage(OrderDetailsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadCommand.Execute(null);
    }
}
