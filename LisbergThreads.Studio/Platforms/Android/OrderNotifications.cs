using Android.App;
using Android.Content;

namespace LisbergThreads.Studio;

// The Android notification channel for new orders, and notifications shown while the app is open.
public static class OrderNotifications
{
    // Must match the API's FCM android.notification.channel_id and the manifest's default channel.
    public const string ChannelId = "orders";
    public const string OrderIdExtra = "orderId";

    public static void CreateChannel(Context context)
    {
        var channel = new NotificationChannel(ChannelId, "Nye ordrer", NotificationImportance.High)
        {
            Description = "Besked, når en kunde har afgivet en ordre."
        };
        ((NotificationManager)context.GetSystemService(Context.NotificationService)!).CreateNotificationChannel(channel);
    }

    public static void Show(Context context, string title, string body, string? orderId)
    {
        var intent = new Intent(context, typeof(MainActivity));
        intent.AddFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
        if (orderId is not null) intent.PutExtra(OrderIdExtra, orderId);

        var requestCode = orderId?.GetHashCode() ?? 0;
        var pendingIntent = PendingIntent.GetActivity(context, requestCode, intent,
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
        var notification = new Notification.Builder(context, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_notification)
            .SetColor(Android.Graphics.Color.ParseColor("#198754"))
            .SetContentTitle(title)
            .SetContentText(body)
            .SetStyle(new Notification.BigTextStyle().BigText(body))
            .SetAutoCancel(true)
            .SetContentIntent(pendingIntent)
            .Build();
        ((NotificationManager)context.GetSystemService(Context.NotificationService)!).Notify(requestCode, notification);
    }
}
