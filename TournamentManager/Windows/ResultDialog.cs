using System.Threading.Tasks;
using System.Windows;
using MahApps.Metro.Controls;
using MahApps.Metro.Controls.Dialogs;

namespace TournamentManager.Windows;

public sealed class ResultDialog
{
    private readonly CustomDialog _dialog;
    private readonly TaskCompletionSource<bool> _completionSource = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _isCompleting;

    public ResultDialog(CustomDialog dialog) => _dialog = dialog;

    public Task<bool> Completion => _completionSource.Task;

    public async Task CompleteAsync(bool result)
    {
        if (Interlocked.Exchange(ref _isCompleting, 1) != 0) return;

        if (Window.GetWindow(_dialog) is MetroWindow metroWindow)
            await metroWindow.HideMetroDialogAsync(_dialog);

        _completionSource.TrySetResult(result);
    }

    public Task<MessageDialogResult> ShowMessageAsync(string title, string message) =>
        Window.GetWindow(_dialog) is MetroWindow metroWindow
            ? metroWindow.ShowMessageAsync(title, message, MessageDialogStyle.Affirmative, Localization.CreateDialogSettings())
            : Task.FromResult(MessageDialogResult.Negative);
}