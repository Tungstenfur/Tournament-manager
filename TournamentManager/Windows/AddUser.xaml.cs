using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using MahApps.Metro.Controls;
using MahApps.Metro.Controls.Dialogs;
using TournamentManager.Enums;

namespace TournamentManager.Windows
{
    /// <summary>
    /// Logika interakcji dla klasy AddUser.xaml
    /// </summary>
    public partial class AddUser : CustomDialog
    {
        private readonly ResultDialog _resultDialog;
        public IEnumerable<RoleOption> Roles { get; }
        public Task<bool> Completion => _resultDialog.Completion;

        public AddUser(Permission executorRole)
        {
            Roles = Enum.GetValues<Permission>()
                .Where(role => User.CanEditUsers(executorRole, role))
                .Select(role => new RoleOption(role))
                .ToArray();
            InitializeComponent();
            _resultDialog = new ResultDialog(this);
        }
        private async void AddUserButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(usernameTextBox.Text) || string.IsNullOrWhiteSpace(passwordTextBox.Password) || roleComboBox.SelectedItem == null)
            {
                await _resultDialog.ShowMessageAsync(Localization.Get("Common_Error"), Localization.Get("Error_RequiredFields"));
                return;
            }
            string username = usernameTextBox.Text;
            string password = passwordTextBox.Password;
            string role = ((RoleOption)roleComboBox.SelectedItem).Value.ToString();
            try
            {
                bool success = Database.DatabaseUsers.CreateUser(username, password, role);
                if (success)
                {
                    await _resultDialog.CompleteAsync(true);
                }
                else
                {
                    await _resultDialog.ShowMessageAsync(Localization.Get("Common_Error"), Localization.Get("Error_AddUserFailed"));
                }
            }
            catch (Exception ex)
            {
                await _resultDialog.ShowMessageAsync(Localization.Get("Common_Error"), $"{Localization.Get("Error_AddUserFailed")}\n{ex.Message}");
            }
        }

        private async void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            await _resultDialog.CompleteAsync(false);
        }
    }
}
