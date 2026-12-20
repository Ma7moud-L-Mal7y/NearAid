namespace NearAid.Services;

public class DialogService : IDialogService
{
    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
    {
        if (Shell.Current is null) return Task.FromResult(true);
        return Shell.Current.DisplayAlertAsync(title, message, accept, cancel);
    }

    public Task AlertAsync(string title, string message, string ok)
    {
        if (Shell.Current is null) return Task.CompletedTask;
        return Shell.Current.DisplayAlertAsync(title, message, ok);
    }
}
