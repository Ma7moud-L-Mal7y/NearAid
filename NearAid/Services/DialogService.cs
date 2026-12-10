namespace NearAid.Services;

public class DialogService : IDialogService
{
    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
    {
        if (Shell.Current is null) return Task.FromResult(true);
        return Shell.Current.DisplayAlert(title, message, accept, cancel);
    }
}
