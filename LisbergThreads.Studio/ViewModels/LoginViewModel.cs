using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio.ViewModels;

public partial class LoginViewModel : ViewModelBase
{
    private readonly SessionService _session;
    private readonly PushRegistration _push;

    private const string LastEmailKey = "last_login_email";

    public LoginViewModel(SessionService session, PushRegistration push)
    {
        _session = session;
        _push = push;
        // The e-mail is remembered so only the password must be typed next time.
        Email = Preferences.Default.Get(LastEmailKey, string.Empty);
        Password = string.Empty;
        ServerUrl = StudioSettings.ApiBaseUrl;
        IsCheckingSession = true;
    }

    [ObservableProperty]
    public partial string Email { get; set; }

    [ObservableProperty]
    public partial string Password { get; set; }

    [ObservableProperty]
    public partial string ServerUrl { get; set; }

    [ObservableProperty]
    public partial bool IsServerVisible { get; set; }

    // True until the stored session has been checked, so the form does not flash on start.
    [ObservableProperty]
    public partial bool IsCheckingSession { get; set; }

    public async Task InitializeAsync()
    {
        if (await _session.HasSessionAsync())
        {
            await ShowMainAsync();
            return;
        }
        ServerUrl = StudioSettings.ApiBaseUrl;
        IsCheckingSession = false;
    }

    [RelayCommand]
    private void ToggleServer() => IsServerVisible = !IsServerVisible;

    [RelayCommand]
    private async Task SignInAsync()
    {
        if (string.IsNullOrWhiteSpace(Email) || string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Udfyld e-mail og adgangskode.";
            return;
        }
        if (!StudioSettings.TrySetApiBaseUrl(ServerUrl, out var serverError))
        {
            ErrorMessage = serverError;
            return;
        }

        if (!await RunAsync(() => _session.SignInAsync(Email, Password))) return;
        Password = string.Empty;
        Preferences.Default.Set(LastEmailKey, Email.Trim());
        await ShowMainAsync();
    }

    private async Task ShowMainAsync()
    {
        await Shell.Current.GoToAsync("//main/orders");
        await _push.RegisterAsync();
    }
}
