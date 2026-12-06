using Android.App;
using Android.Runtime;

namespace LisbergThreads.Studio;

#if DEBUG
// Development servers on the local network run without HTTPS; release builds require HTTPS.
[Application(UsesCleartextTraffic = true)]
#else
[Application]
#endif
public class MainApplication : MauiApplication
{
	public MainApplication(IntPtr handle, JniHandleOwnership ownership)
		: base(handle, ownership)
	{
	}

	public override void OnCreate()
	{
		base.OnCreate();
		OrderNotifications.CreateChannel(this);
	}

	protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();
}
