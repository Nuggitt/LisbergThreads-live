using Android.Gms.Extensions;
using Firebase;
using Firebase.Messaging;

namespace LisbergThreads.Studio;

// Firebase on Android. Firebase starts automatically when the build includes google-services.json.
public static class PushPlatform
{
    public static bool IsConfigured =>
        FirebaseApp.GetApps(Microsoft.Maui.ApplicationModel.Platform.AppContext).Count > 0;

    public static async Task<string> GetTokenAsync()
    {
        // The binding marks GetToken obsolete but offers no replacement; it is Firebase's documented API.
#pragma warning disable CS0618
        var token = await FirebaseMessaging.Instance.GetToken().AsAsync<Java.Lang.Object>();
#pragma warning restore CS0618
        return token?.ToString() is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException("Firebase returnerede intet notifikationstoken.");
    }
}
