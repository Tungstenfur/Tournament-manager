using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using CommunityToolkit.Mvvm.ComponentModel;
using MahApps.Metro.Controls.Dialogs;

namespace TournamentManager.Windows;

public partial class AssignTournamentPlayers : CustomDialog
{
    private readonly ResultDialog _resultDialog;
    private readonly Tournament _tournament;
    private readonly ObservableCollection<PlayerAssignmentItem> _items;
    private readonly ICollectionView _itemsView;
    public Task<bool> Completion => _resultDialog.Completion;

    public AssignTournamentPlayers(Tournament tournament, IEnumerable<Player> allPlayers)
    {
        InitializeComponent();
        _resultDialog = new ResultDialog(this);
        _tournament = tournament;

        var assignedIds = Database.DatabaseTournamentPlayer.GetAssignedPlayerIds(tournament.Id)
            .ToHashSet();

        _items = new ObservableCollection<PlayerAssignmentItem>(
            allPlayers
                .OrderBy(player => player.LastName)
                .ThenBy(player => player.Name)
                .Select(player => new PlayerAssignmentItem(player, assignedIds.Contains(player.Id))));

        _itemsView = CollectionViewSource.GetDefaultView(_items);
        _itemsView.Filter = FilterPlayer;
        PlayersAssignmentDataGrid.ItemsSource = _itemsView;
        TournamentLabel.Text = Localization.Format("Assign_TournamentLabel", _tournament.Name);
    }

    private bool FilterPlayer(object item)
    {
        if (item is not PlayerAssignmentItem assignment) return false;
        var searchText = SearchTextBox.Text.Trim();
        if (searchText.Length == 0) return true;

        return assignment.Player.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || assignment.Player.LastName.Contains(searchText, StringComparison.OrdinalIgnoreCase)
            || assignment.Player.DisplayName.Contains(searchText, StringComparison.OrdinalIgnoreCase);
    }

    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _itemsView.Refresh();
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            var selectedPlayerIds = _items
                .Where(item => item.IsAssigned)
                .Select(item => item.Player.Id)
                .ToArray();

            Database.DatabaseTournamentPlayer.ReplaceAssignments(_tournament.Id, selectedPlayerIds);
            await _resultDialog.CompleteAsync(true);
        }
        catch (Exception ex)
        {
            await _resultDialog.ShowMessageAsync(Localization.Get("Common_Error"),
                $"{Localization.Get("Error_AssignmentSaveFailed")}\n{ex.Message}");
        }
    }

    private async void CancelButton_Click(object sender, RoutedEventArgs e) => await _resultDialog.CompleteAsync(false);

    private sealed class PlayerAssignmentItem : ObservableObject
    {
        public PlayerAssignmentItem(Player player, bool isAssigned)
        {
            Player = player;
            _isAssigned = isAssigned;
        }

        public Player Player { get; }

        public bool IsAssigned
        {
            get => _isAssigned;
            set => SetProperty(ref _isAssigned, value);
        }

        private bool _isAssigned;
    }
}
