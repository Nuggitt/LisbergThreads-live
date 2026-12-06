using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        OpenOrderFromNotification(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        OpenOrderFromNotification(intent);
    }

    // Tapped notifications carry the order id, both our own and those Android shows in the background.
    private static void OpenOrderFromNotification(Intent? intent)
    {
        if (!Guid.TryParse(intent?.GetStringExtra(OrderNotifications.OrderIdExtra), out var orderId)) return;
        intent!.RemoveExtra(OrderNotifications.OrderIdExtra);
        NotificationRouter.RequestOrder(orderId);
    }
}
