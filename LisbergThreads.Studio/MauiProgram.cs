using System.Globalization;
using LisbergThreads.Studio.Services;
using LisbergThreads.Studio.ViewModels;
using LisbergThreads.Studio.Views;
using Microsoft.Extensions.Logging;

namespace LisbergThreads.Studio;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		// Prices, dates and number input follow Danish conventions regardless of the phone's language.
		var danish = CultureInfo.GetCultureInfo("da-DK");
		CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = danish;
		CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = danish;

		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddSingleton<SessionService>();
		builder.Services.AddSingleton<AuthTokenHandler>();
		builder.Services.AddSingleton<StudioApi>();
		builder.Services.AddSingleton<PushRegistration>();
		builder.Services.AddSingleton<ProductImageService>();
		builder.Services.AddSingleton<AppShell>();

		builder.Services.AddTransient<LoginPage>().AddTransient<LoginViewModel>();
		builder.Services.AddTransient<OrdersPage>().AddTransient<OrdersViewModel>();
		builder.Services.AddTransient<OrderDetailsPage>().AddTransient<OrderDetailsViewModel>();
		builder.Services.AddTransient<ProductsPage>().AddTransient<ProductsViewModel>();
		builder.Services.AddTransient<ProductEditPage>().AddTransient<ProductEditViewModel>();
		builder.Services.AddTransient<CustomersPage>().AddTransient<CustomersViewModel>();
		builder.Services.AddTransient<CustomerDetailsPage>().AddTransient<CustomerDetailsViewModel>();
		builder.Services.AddTransient<SettingsPage>().AddTransient<SettingsViewModel>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
