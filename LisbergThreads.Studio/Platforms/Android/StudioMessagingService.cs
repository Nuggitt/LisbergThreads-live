using Android.App;
using Firebase.Messaging;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio;

[Service(Exported = false)]
[IntentFilter(["com.google.firebase.MESSAGING_EVENT"])]
public sealed class StudioMessagingService : FirebaseMessagingService
{
    // The binding marks OnNewToken obsolete but offers no replacement; it is Firebase's documented callback.
#pragma warning disable CS0618, CS0672
    public override void OnNewToken(string token)
    {
        base.OnNewToken(token);
        var push = IPlatformApplication.Current?.Services.GetService<PushRegistration>();
        if (push is not null) _ = push.OnTokenRefreshedAsync(token);
    }
#pragma warning restore CS0618, CS0672

    // Only called while the app is in the foreground; otherwise Android shows the notification itself.
    public override void OnMessageReceived(RemoteMessage message)
    {
        base.OnMessageReceived(message);
        var notification = message.GetNotification();
        message.Data.TryGetValue(OrderNotifications.OrderIdExtra, out var orderId);
        OrderNotifications.Show(this, notification?.Title ?? "Ny ordre", notification?.Body ?? string.Empty, orderId);
    }
}
