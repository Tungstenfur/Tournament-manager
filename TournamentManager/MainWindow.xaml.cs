using System.Windows;
using MahApps.Metro.Controls.Dialogs;
using TournamentManager.Enums;

namespace TournamentManager;

public partial class MainWindow
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!Database.Database.CreateDatabase())
            {
                var registrationDialog = new Windows.RegisterFirstUser();
                await this.ShowMetroDialogAsync(registrationDialog);
                if (!await registrationDialog.Completion)
                {
                    await this.ShowMessageAsync(
                        "Błąd",
                        "Nie można kontynuować bez utworzenia pierwszego użytkownika. Aplikacja zostanie zamknięta.",
                        MessageDialogStyle.Affirmative);
                    Application.Current.Shutdown();
                    return;
                }
            }

            var viewModel = new MainWindowViewModel(Permission.Guest);
            DataContext = viewModel;
            DialogParticipation.SetRegister(this, viewModel);
            await viewModel.LoginCommand.ExecuteAsync(null);
        }
        catch (MySqlConnector.MySqlException)
        {
            await this.ShowMessageAsync("Błąd!", "Nie można połączyć się z bazą danych.", MessageDialogStyle.Affirmative);
            Application.Current.Shutdown();
        }
    }
}
