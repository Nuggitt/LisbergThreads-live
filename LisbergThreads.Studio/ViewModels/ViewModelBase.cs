using CommunityToolkit.Mvvm.ComponentModel;
using LisbergThreads.Studio.Services;

namespace LisbergThreads.Studio.ViewModels;

public abstract partial class ViewModelBase : ObservableObject
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(IsNotBusy))]
    public partial bool IsBusy { get; set; }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasError))]
    public partial string? ErrorMessage { get; set; }

    [ObservableProperty, NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    public partial string? StatusMessage { get; set; }

    public bool IsNotBusy => !IsBusy;
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public bool HasStatusMessage => !string.IsNullOrEmpty(StatusMessage);

    // Runs one server operation at a time and shows a rejected request as a Danish message.
    protected async Task<bool> RunAsync(Func<Task> action)
    {
        if (IsBusy) return false;
        IsBusy = true;
        ErrorMessage = null;
        StatusMessage = null;
        try
        {
            await action();
            return true;
        }
        catch (ApiException exception)
        {
            ErrorMessage = exception.Message;
            return false;
        }
        finally
        {
            IsBusy = false;
        }
    }

    // A short confirmation that disappears by itself, e.g. after saving.
    protected async Task ShowStatusAsync(string message)
    {
        StatusMessage = message;
        await Task.Delay(TimeSpan.FromSeconds(4));
        if (StatusMessage == message) StatusMessage = null;
    }

    protected static Task<bool> ConfirmAsync(string title, string message, string accept) =>
        Shell.Current.DisplayAlertAsync(title, message, accept, "Annuller");
}
