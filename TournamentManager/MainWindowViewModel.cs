using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using TournamentManager.Enums;
using System.Collections.Specialized;
using System.IO;
using Microsoft.Win32;
using TournamentManager.Database;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MahApps.Metro.Controls.Dialogs;

namespace TournamentManager;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IDialogCoordinator _dialogCoordinator;
    
    private Permission _permission;
    private Tournament? _selectedTournament;
    private int? _authenticatedUserId;
    private string? _savedLanguagePreference;

    [ObservableProperty]
    private string currentView = "Tournaments";

    [ObservableProperty]
    private string selectedLanguage = "system";

    [ObservableProperty]
    private string playersSearchText = string.Empty;

    public ObservableCollection<Player> Players { get; } = new(Database.DatabasePlayer.GetPlayers());
    public ICollectionView PlayersView { get; }
    public ObservableCollection<Tournament> Tournaments { get; } = new(Database.DatabaseTournament.GetTournaments());
    public ObservableCollection<Match> Matches { get; } = new(Database.DatabaseMatch.GetMatches());
    public ObservableCollection<User> Users { get; } = new();

    partial void OnCurrentViewChanged(string value)
    {
        OnPropertyChanged(nameof(IsPlayersVisible));
        OnPropertyChanged(nameof(IsTournamentsVisible));
        OnPropertyChanged(nameof(IsMatchesVisible));
        OnPropertyChanged(nameof(IsUsersVisible));
        OnPropertyChanged(nameof(IsAdministrationVisible));
        OnPropertyChanged(nameof(PlayersVisibility));
        OnPropertyChanged(nameof(TournamentsVisibility));
        OnPropertyChanged(nameof(MatchesVisibility));
        OnPropertyChanged(nameof(UsersVisibility));
        OnPropertyChanged(nameof(AdministrationVisibility));
    }

    partial void OnPlayersSearchTextChanged(string value) => PlayersView.Refresh();

    private void OnLanguageChanged(object? sender, EventArgs e)
    {
        foreach (var user in Users) user.RefreshLocalizedProperties();
    }

    public bool IsPlayersVisible => CurrentView == "Players";
    public bool IsTournamentsVisible => CurrentView == "Tournaments";
    public bool IsMatchesVisible => CurrentView == "Matches";
    public bool IsUsersVisible => CurrentView == "Users";
    public bool IsAdministrationVisible => CurrentView == "Administration";
    public Visibility PlayersVisibility => IsPlayersVisible ? Visibility.Visible : Visibility.Collapsed;
    public Visibility TournamentsVisibility => IsTournamentsVisible ? Visibility.Visible : Visibility.Collapsed;
    public Visibility MatchesVisibility => IsMatchesVisible ? Visibility.Visible : Visibility.Collapsed;
    public Visibility UsersVisibility => IsUsersVisible ? Visibility.Visible : Visibility.Collapsed;
    public Visibility AdministrationVisibility => IsAdministrationVisible ? Visibility.Visible : Visibility.Collapsed;
    public bool CanViewUsers => User.CanViewUsers(_permission);
    public bool CanModifyMatches => User.CanModifyMatches(_permission);
    public bool CanAssignPlayers => User.CanAssignPlayers(_permission);
    public bool CanAddTournaments => User.CanAddTournaments(_permission);
    public bool CanEditTournaments => CanAddTournaments;
    public bool CanEditPlayers => _permission >= Permission.Employee;
    public bool CanEditMatchesGrid => CanModifyMatches;
    public bool IsAdmin => _permission >= Permission.Admin;
    public bool TournamentsReadOnly => !CanEditTournaments;
    public bool MatchesReadOnly => !CanEditMatchesGrid;

    public MainWindowViewModel(Permission permission)
    {
        _dialogCoordinator = DialogCoordinator.Instance;
        Localization.LanguageChanged += OnLanguageChanged;
        _permission = permission;
        PlayersView = CollectionViewSource.GetDefaultView(Players);
        PlayersView.Filter = FilterPlayer;
        if (CanViewUsers)
        {
            foreach (var user in Database.DatabaseUsers.GetUsers())
                Users.Add(user);
        }
        foreach (var player in Players) player.PropertyChanged += PlayerChanged;
        foreach (var tournament in Tournaments) tournament.PropertyChanged += TournamentChanged;
        foreach (var match in Matches) match.PropertyChanged += MatchChanged;
        Players.CollectionChanged += PlayersChanged;
        Tournaments.CollectionChanged += TournamentsChanged;
        Matches.CollectionChanged += MatchesChanged;

        foreach (var match in Matches) NormalizeMatchReferences(match);
    }

    private bool FilterPlayer(object item)
    {
        if (item is not Player player) return false;
        if (string.IsNullOrWhiteSpace(PlayersSearchText)) return true;

        return player.Name.Contains(PlayersSearchText, StringComparison.OrdinalIgnoreCase)
            || player.LastName.Contains(PlayersSearchText, StringComparison.OrdinalIgnoreCase)
            || player.DisplayName.Contains(PlayersSearchText, StringComparison.OrdinalIgnoreCase);
    }

    [RelayCommand(CanExecute = nameof(CanAssignTournamentPlayers))]
    private async Task AssignTournamentPlayers(object? parameter)
    {
        if (parameter is not Tournament tournament) return;
        var dialog = new Windows.AssignTournamentPlayers(tournament, Players);
        await _dialogCoordinator.ShowMetroDialogAsync(this, dialog);
        if (await dialog.Completion)
            tournament.SetPlayersCount(Database.DatabaseTournamentPlayer.GetAssignedPlayersCount(tournament.Id));
    }

    private bool CanAssignTournamentPlayers() => CanAssignPlayers;

    [RelayCommand(CanExecute = nameof(CanViewUsersCommand))]
    private async Task AddUser()
    {
        var dialog = new Windows.AddUser(_permission);
        await _dialogCoordinator.ShowMetroDialogAsync(this, dialog);
        if (await dialog.Completion) RefreshUsers();
    }

    [RelayCommand(CanExecute = nameof(CanEditUser))]
    private async Task EditUser(object? parameter)
    {
        if (parameter is not User user) return;
        if (!User.CanEditUsers(_permission, user.Role)) return;
        var dialog = new Windows.AlterUser(_permission, user.Role)
        {
            UserId = user.Id
        };
        dialog.UsernameTextBox.Text = user.Username;
        dialog.RoleComboBox.SelectedItem = dialog.Roles.Single(role => role.Value == user.Role);
        await _dialogCoordinator.ShowMetroDialogAsync(this, dialog);
        if (await dialog.Completion) RefreshUsers();
    }

    private bool CanEditUser(object? parameter) =>
        parameter is User user && User.CanEditUsers(_permission, user.Role);

    [RelayCommand(CanExecute = nameof(CanDeleteUser))]
    private async Task DeleteUser(object? parameter)
    {
        if (parameter is not User user) return;
        if (!User.CanDeleteUsers(_permission, user.Role)) return;
        var result = await _dialogCoordinator.ShowMessageAsync(this, Localization.Get("Common_Confirm"),
            Localization.Format("Error_DeleteUserConfirmation", user.Username), MessageDialogStyle.AffirmativeAndNegative,
            Localization.CreateDialogSettings());
        if (result != MessageDialogResult.Affirmative) return;
        Database.DatabaseUsers.DeleteUser(user.Id);
        RefreshUsers();
    }

    private bool CanDeleteUser(object? parameter) =>
        parameter is User user && User.CanDeleteUsers(_permission, user.Role);

    private void RefreshUsers()
    {
        Users.Clear();
        foreach (var user in Database.DatabaseUsers.GetUsers()) Users.Add(user);
    }

    [RelayCommand]
    private async Task Logout() => await LoginAsync();

    [RelayCommand]
    private async Task ApplyLanguage()
    {
        if (_authenticatedUserId is null) return;

        var language = SelectedLanguage == "system"
            ? null
            : Localization.NormalizePreference(SelectedLanguage);
        if (SelectedLanguage != "system" && language is null) return;

        try
        {
            DatabaseUsers.UpdateLanguagePreference(_authenticatedUserId.Value, language);
            _savedLanguagePreference = language;
            Localization.SetLanguage(language);
        }
        catch (Exception)
        {
            SelectedLanguage = _savedLanguagePreference ?? "system";
            await _dialogCoordinator.ShowMessageAsync(this, Localization.Get("Common_Error"),
                Localization.Get("Error_LanguageSaveFailed"), MessageDialogStyle.Affirmative,
                Localization.CreateDialogSettings());
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifyMatchesCommand))]
    private async Task GenerateRandomMatches()
    {
        if (_selectedTournament is null)
        {
            await ShowMessageAsync(Localization.Get("Common_Error"), Localization.Get("Error_NoTournament"));
            return;
        }
        var ids = Database.DatabaseTournamentPlayer.GetAssignedPlayerIds(_selectedTournament.Id).ToHashSet();
        var players = Players.Where(p => ids.Contains(p.Id)).GroupBy(p => p.Id).Select(g => g.First()).ToList();
        if (players.Count < 2)
        {
            await ShowMessageAsync(Localization.Get("Common_Error"), Localization.Get("Error_TooFewPlayers"));
            return;
        }
        var round = LatestRound(_selectedTournament.Id) + 1;
        if (Matches.Any(m => m.Tournament?.Id == _selectedTournament.Id && m.Round == round))
        {
            await ShowMessageAsync(Localization.Get("Common_Error"), Localization.Format("Error_RoundExists", round));
            return;
        }
        for (var i = players.Count - 1; i > 0; i--)
        {
            var j = Random.Shared.Next(i + 1);
            (players[i], players[j]) = (players[j], players[i]);
        }
        for (var i = 0; i + 1 < players.Count; i += 2)
        {
            var match = new Match(0, round, _selectedTournament, players[i], players[i + 1], null);
            match.Id = Database.DatabaseMatch.InsertMatch(match);
            Matches.Add(match);
        }
    }

    [RelayCommand(CanExecute = nameof(CanModifyMatchesCommand))]
    private async Task GenerateNextRound()
    {
        if (_selectedTournament is null) return;
        var round = LatestRound(_selectedTournament.Id);
        var winners = Matches.Where(m => m.Tournament?.Id == _selectedTournament.Id && m.Round == round && m.Winner is not null)
            .Select(m => m.Winner!).ToList();
        if (winners.Count < 2 || winners.Count % 2 != 0)
        {
            await ShowMessageAsync(Localization.Get("Common_Error"), Localization.Get("Error_InvalidWinners"));
            return;
        }
        var nextRound = round + 1;
        for (var i = 0; i < winners.Count; i += 2)
        {
            var match = new Match(0, nextRound, _selectedTournament, winners[i], winners[i + 1], null);
            match.Id = Database.DatabaseMatch.InsertMatch(match);
            Matches.Add(match);
        }
    }

    [RelayCommand(CanExecute = nameof(CanEditPlayersCommand))]
    private void ShowPlayers() => CurrentView = "Players";

    [RelayCommand]
    private void ShowTournaments() => CurrentView = "Tournaments";

    [RelayCommand]
    private void ShowMatches()
    {
        _selectedTournament = null;
        CurrentView = "Matches";
    }

    [RelayCommand(CanExecute = nameof(CanViewUsersCommand))]
    private void ShowUsers() => CurrentView = "Users";

    [RelayCommand(CanExecute = nameof(CanShowAdministrationCommand))]
    private void ShowAdministration() => CurrentView = "Administration";

    [RelayCommand]
    private void ShowTournamentMatches(object? parameter)
    {
        if (parameter is not Tournament tournament) return;
        _selectedTournament = tournament;
        CurrentView = "Matches";
    }

    [RelayCommand]
    private void ExportPlayers() => SaveToFile(DatabaseDump.DumpPlayers());

    [RelayCommand]
    private void ExportTournaments() => SaveToFile(DatabaseDump.DumpTournaments());

    [RelayCommand]
    private void ExportMatches() => SaveToFile(DatabaseDump.DumpMatches());

    [RelayCommand]
    private void ExportUsers() => SaveToFile(DatabaseDump.DumpUsers());

    private bool CanViewUsersCommand() => CanViewUsers;
    private bool CanModifyMatchesCommand() => CanModifyMatches;
    private bool CanEditPlayersCommand() => CanEditPlayers;
    private bool CanShowAdministrationCommand() => IsAdmin;

    private Task<MessageDialogResult> ShowMessageAsync(string title, string message) =>
        _dialogCoordinator.ShowMessageAsync(this, title, message, MessageDialogStyle.Affirmative,
            Localization.CreateDialogSettings());

    private int LatestRound(int tournamentId) => Matches.Where(m => m.Tournament?.Id == tournamentId).Select(m => m.Round).DefaultIfEmpty(0).Max();
    private void NormalizeMatchReferences(Match match)
    {
        match.Tournament = Tournaments.FirstOrDefault(t => t.Id == match.Tournament?.Id) ?? match.Tournament;
        match.Player1 = Players.FirstOrDefault(p => p.Id == match.Player1?.Id) ?? match.Player1;
        match.Player2 = Players.FirstOrDefault(p => p.Id == match.Player2?.Id) ?? match.Player2;
        match.Winner = Players.FirstOrDefault(p => p.Id == match.Winner?.Id) ?? match.Winner;
    }
    private void PlayerChanged(object? sender, PropertyChangedEventArgs e) { if (sender is Player p && p.Id != 0) Database.DatabasePlayer.UpdatePlayer(p); }
    private void TournamentChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (CanEditTournaments && sender is Tournament t && t.Id != 0)
            Database.DatabaseTournament.UpdateTournament(t);
    }
    private async void MatchChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (!CanModifyMatches) return;
        if (sender is not Match match) return;
        if (match.Player1?.Id > 0 && match.Player1.Id == match.Player2?.Id)
        {
            await ShowMessageAsync(Localization.Get("Common_Error"), Localization.Get("Error_SelfMatch"));
            return;
        }
        if (match.Id == 0 && match.Tournament?.Id > 0 && match.Player1?.Id > 0 && match.Player2?.Id > 0)
        {
            match.Round = Math.Max(1, match.Round);
            match.Id = Database.DatabaseMatch.InsertMatch(match);
        }
        else if (match.Id != 0)
        {
            Database.DatabaseMatch.UpdateMatch(match);
        }
    }
    private void PlayersChanged(object? sender, NotifyCollectionChangedEventArgs e) { if (e.NewItems is not null) foreach (Player p in e.NewItems) { p.Id = Database.DatabasePlayer.InsertPlayer(p); p.PropertyChanged += PlayerChanged; } }
    private void TournamentsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is null) return;
        if (!CanAddTournaments)
        {
            foreach (Tournament tournament in e.NewItems) Tournaments.Remove(tournament);
            return;
        }
        foreach (Tournament t in e.NewItems)
        {
            t.Id = Database.DatabaseTournament.InsertTournament(t);
            t.PropertyChanged += TournamentChanged;
        }
    }
    private void MatchesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is null) return;
        if (!CanModifyMatches)
        {
            foreach (Match match in e.NewItems) Matches.Remove(match);
            return;
        }
        foreach (Match m in e.NewItems) m.PropertyChanged += MatchChanged;
    }
    private void SaveToFile(string content)
    {
        SaveFileDialog saveFileDialog = new();
        saveFileDialog.Filter = Localization.Get("Export_JsonFilter");
        if (saveFileDialog.ShowDialog()==true)
        {
            File.WriteAllText(saveFileDialog.FileName, content);
        }
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        _authenticatedUserId = null;
        _savedLanguagePreference = null;

        var settings = new LoginDialogSettings
        {
            AffirmativeButtonText = Localization.Get("Login_Button"),
            AnimateHide = false,
            AnimateShow = false,
            ColorScheme = MetroDialogColorScheme.Theme,
            NegativeButtonVisibility = Visibility.Visible,
            PasswordWatermark = Localization.Get("Login_Password"),
            UsernameWatermark = Localization.Get("Login_Username"),
            NegativeButtonText = Localization.Get("Common_Cancel"),
        };
        var result = await _dialogCoordinator.ShowLoginAsync(this, Localization.Get("Login_Title"),
            Localization.Get("Login_Message"), settings);
        if (result == null) Application.Current.Shutdown();
        else
        {
            var user = DatabaseUsers.Login(result.Username, result.Password);
            if (user is not null)
            {
                _authenticatedUserId = user.UserId;
                _savedLanguagePreference = Localization.NormalizePreference(user.UiLanguage);
                SelectedLanguage = _savedLanguagePreference ?? "system";
                Localization.SetLanguage(_savedLanguagePreference);
                _permission = user.Role;
                OnPropertyChanged(nameof(CanViewUsers));
                OnPropertyChanged(nameof(CanModifyMatches));
                OnPropertyChanged(nameof(CanAssignPlayers));
                OnPropertyChanged(nameof(CanAddTournaments));
                OnPropertyChanged(nameof(CanEditTournaments));
                OnPropertyChanged(nameof(CanEditPlayers));
                OnPropertyChanged(nameof(CanEditMatchesGrid));
                OnPropertyChanged(nameof(IsAdmin));
                OnPropertyChanged(nameof(TournamentsReadOnly));
                OnPropertyChanged(nameof(MatchesReadOnly));

                AssignTournamentPlayersCommand.NotifyCanExecuteChanged();
                AddUserCommand.NotifyCanExecuteChanged();
                EditUserCommand.NotifyCanExecuteChanged();
                DeleteUserCommand.NotifyCanExecuteChanged();
                GenerateRandomMatchesCommand.NotifyCanExecuteChanged();
                GenerateNextRoundCommand.NotifyCanExecuteChanged();
                ShowPlayersCommand.NotifyCanExecuteChanged();
                ShowUsersCommand.NotifyCanExecuteChanged();
                ShowAdministrationCommand.NotifyCanExecuteChanged();

                if (CanViewUsers) RefreshUsers();
                else Users.Clear();

                if ((!CanEditPlayers && CurrentView == "Players")
                    || (!CanViewUsers && CurrentView == "Users")
                    || (!IsAdmin && CurrentView == "Administration"))
                {
                    CurrentView = "Tournaments";
                }
                return;
            }
            await LoginAsync();
        }
        
    }
    
}
