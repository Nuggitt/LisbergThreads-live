using LisbergThreads.Studio.ViewModels;

namespace LisbergThreads.Studio.Views;

public partial class CustomerDetailsPage : ContentPage
{
    private readonly CustomerDetailsViewModel _viewModel;

    public CustomerDetailsPage(CustomerDetailsViewModel viewModel)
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
