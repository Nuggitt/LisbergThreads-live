using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly StudioApi _api;
    private readonly SessionService _session;
    private readonly PushRegistration _push;

    public SettingsViewModel(StudioApi api, SessionService session, PushRegistration push)
    {
        _api = api;
        _session = session;
        _push = push;
        AccountText = string.Empty;
        PushText = string.Empty;
    }

    [ObservableProperty]
    public partial string AccountText { get; set; }

    [ObservableProperty]
    public partial string PushText { get; set; }

    [ObservableProperty]
    public partial bool CanEnablePush { get; set; }

    public string ServerText => StudioSettings.ApiBaseUrl;
    public string VersionText => $"Lisberg Studio {AppInfo.Current.VersionString} ({AppInfo.Current.BuildString})";

    [RelayCommand]
    private async Task LoadAsync()
    {
        OnPropertyChanged(nameof(ServerText));
        ShowPushStatus(_push.Status);
        await RunAsync(async () =>
        {
            var user = await _api.GetCurrentUserAsync();
            AccountText = $"{user.FirstName} {user.LastName}\n{user.Email}";
        });
    }

    [RelayCommand]
    private async Task EnablePushAsync()
    {
        var status = await _push.RegisterAsync();
        ShowPushStatus(status);
        if (status == PushStatus.PermissionDenied
            && await ConfirmAsync("Notifikationer er slået fra",
                "Tillad notifikationer for Lisberg Studio i telefonens indstillinger.", "Åbn indstillinger"))
            AppInfo.Current.ShowSettingsUI();
    }

    [RelayCommand]
    private async Task SignOutAsync()
    {
        if (!await ConfirmAsync("Log ud", "Du modtager ikke længere notifikationer om nye ordrer på denne telefon.",
                "Log ud"))
            return;
        await _push.UnregisterAsync();
        await _session.SignOutAsync();
        await Shell.Current.GoToAsync("//login");
    }

    private void ShowPushStatus(PushStatus status)
    {
        PushText = status switch
        {
            PushStatus.Registered => "Du får besked, når der kommer en ny ordre.",
            PushStatus.PermissionDenied => "Notifikationer er ikke tilladt på telefonen.",
            PushStatus.NotConfigured => "Notifikationer er ikke sat op i denne version af appen (Firebase mangler).",
            PushStatus.Failed => "Notifikationer kunne ikke aktiveres. Prøv igen senere.",
            _ => "Notifikationer er ikke aktiveret endnu."
        };
        CanEnablePush = status is not (PushStatus.Registered or PushStatus.NotConfigured);
    }
}
