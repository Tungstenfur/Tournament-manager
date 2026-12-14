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
using MahApps.Metro.Controls.Dialogs;
using TournamentManager.Enums;

namespace TournamentManager.Windows
{
    /// <summary>
    /// Logika interakcji dla klasy AlterUser.xaml
    /// </summary>
    public partial class AlterUser : CustomDialog
    {
        private readonly ResultDialog _resultDialog;
        public IEnumerable<RoleOption> Roles { get; }
        public int UserId { get; set; }
        public Task<bool> Completion => _resultDialog.Completion;
        public AlterUser(Permission executorRole, Permission targetRole)
        {
            Roles = Enum.GetValues<Enums.Permission>()
                .Where(role => User.CanEditUsers(executorRole, role) || role == targetRole)
                .Select(role => new RoleOption(role))
                .ToArray();
            InitializeComponent();
            _resultDialog = new ResultDialog(this);
        }

        private async void Button_Click(object sender, RoutedEventArgs e)
        {
            if(string.IsNullOrWhiteSpace(UsernameTextBox.Text))
            {
                await _resultDialog.ShowMessageAsync(Localization.Get("Common_Error"), Localization.Get("Error_UsernameCannotBeEmpty"));
                return;
            }
            if(ChangePasswordCheckBox.IsChecked == true && string.IsNullOrWhiteSpace(PasswordTextBox.Password))
            {
                await _resultDialog.ShowMessageAsync(Localization.Get("Common_Error"), Localization.Get("Error_PasswordCannotBeEmpty"));
                return;
            }
            if(RoleComboBox.SelectedItem == null)
            {
                await _resultDialog.ShowMessageAsync(Localization.Get("Common_Error"), Localization.Get("Error_RoleCannotBeEmpty"));
                return;
            }
            try
            {
                if (ChangePasswordCheckBox.IsChecked == true)
                    Database.DatabaseUsers.UpdateUser(UserId, UsernameTextBox.Text, PasswordTextBox.Password, ((RoleOption)RoleComboBox.SelectedItem).Value.ToString());
                else
                    Database.DatabaseUsers.UpdateUserWithoutPassword(UserId, UsernameTextBox.Text, ((RoleOption)RoleComboBox.SelectedItem).Value.ToString());
            }
            catch (Exception ex)
            {
                await _resultDialog.ShowMessageAsync(Localization.Get("Common_Error"), $"{Localization.Get("Error_UpdateUserFailed")}\n{ex.Message}");
                return;
            }
            await _resultDialog.CompleteAsync(true);
        }

        private async void CancelButton_Click(object sender, RoutedEventArgs e) => await _resultDialog.CompleteAsync(false);
    }
}
