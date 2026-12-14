using System.Windows;
using MahApps.Metro.Controls.Dialogs;
using System.Windows.Controls;
using TournamentManager.Enums;

namespace TournamentManager;

public partial class MainWindow
{
    private readonly Dictionary<DataGridColumn, string> _playerColumnResources = new();

    public MainWindow()
    {
        InitializeComponent();
        Localization.LanguageChanged += LocalizationOnLanguageChanged;
    }

    private void LocalizationOnLanguageChanged(object? sender, EventArgs e)
    {
        foreach (var column in _playerColumnResources)
        {
            column.Key.Header = Localization.Get(column.Value);
        }

        SetColumnHeaders(TournamentsDataGrid, "Tournament_Name", "Tournament_Date", "Tournament_Players",
            "Common_Winner", "Tournament_Matches", "Nav_Players");
        SetColumnHeaders(MatchesDataGrid, "Match_Tournament", "Match_Player1", "Match_Player2", "Common_Winner",
            "Match_Round");
        SetColumnHeaders(UsersDataGrid, "Users_Id", "Users_Username", "Common_Role", "Common_Actions");
    }

    private void PlayersDataGrid_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
    {
        var resourceKey = GetPlayerHeaderResourceKey(e.PropertyName);

        if (resourceKey is null) return;

        e.Column.Header = Localization.Get(resourceKey);
        _playerColumnResources[e.Column] = resourceKey;
    }

    private static void SetColumnHeaders(DataGrid dataGrid, params string[] resourceKeys)
    {
        for (var index = 0; index < dataGrid.Columns.Count && index < resourceKeys.Length; index++)
            dataGrid.Columns[index].Header = Localization.Get(resourceKeys[index]);
    }

    private static string? GetPlayerHeaderResourceKey(string propertyName) => propertyName switch
    {
        nameof(Player.Name) => "Player_Name",
        nameof(Player.LastName) => "Player_LastName",
        nameof(Player.BirthDate) => "Player_BirthDate",
        nameof(Player.Matches) => "Player_Matches",
        nameof(Player.Wins) => "Player_Wins",
        nameof(Player.Losses) => "Player_Losses",
        nameof(Player.Points) => "Player_Points",
        _ => null
    };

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
                        Localization.Get("Common_Error"),
                        Localization.Get("Error_RegistrationCancelled"),
                        MessageDialogStyle.Affirmative,
                        Localization.CreateDialogSettings());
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
            await this.ShowMessageAsync(Localization.Get("Common_Error"), Localization.Get("Error_DatabaseConnection"),
                MessageDialogStyle.Affirmative, Localization.CreateDialogSettings());
            Application.Current.Shutdown();
        }
    }
}
