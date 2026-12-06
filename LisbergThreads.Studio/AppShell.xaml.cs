using LisbergThreads.Studio.Services;
using LisbergThreads.Studio.Views;

namespace LisbergThreads.Studio;

public partial class AppShell : Shell
{
    public AppShell(SessionService session)
    {
        InitializeComponent();
        Routing.RegisterRoute("order", typeof(OrderDetailsPage));
        Routing.RegisterRoute("product", typeof(ProductEditPage));
        Routing.RegisterRoute("customer", typeof(CustomerDetailsPage));

        session.SessionEnded += (_, _) => Dispatcher.Dispatch(async () =>
        {
            await GoToAsync("//login");
            await DisplayAlertAsync("Log ind igen", "Din session er udløbet. Log ind igen for at fortsætte.", "OK");
        });
        NotificationRouter.OrderRequested += (_, _) => Dispatcher.Dispatch(OpenPendingOrder);
    }

    protected override void OnNavigated(ShellNavigatedEventArgs args)
    {
        base.OnNavigated(args);
        if (CurrentItem == MainTabs) Dispatcher.Dispatch(OpenPendingOrder);
    }

    // A tapped notification opens its order once Ester is signed in.
    private async void OpenPendingOrder()
    {
        if (CurrentItem != MainTabs || NotificationRouter.TakePendingOrder() is not { } orderId) return;
        await GoToAsync("//main/orders/order", new ShellNavigationQueryParameters { ["orderId"] = orderId });
    }
}
