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
    public partial class AddUser
    {
        public IEnumerable<string> Roles { get; }
        public bool IsConfirmed { get; private set; }

        public AddUser(Permission executorRole)
        {
            Roles = Enum.GetValues<Permission>()
                .Where(role => User.CanEditUsers(executorRole, role))
                .Select(role => role.ToString())
                .ToArray();
            InitializeComponent();
        }
        private async Task CloseDialogAsync()
        {
            if (Window.GetWindow(this) is MetroWindow metroWindow)
            {
                await metroWindow.HideMetroDialogAsync(this);
            }
        }
        private async void AddUserButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(usernameTextBox.Text) || string.IsNullOrWhiteSpace(passwordTextBox.Password) || roleComboBox.SelectedItem == null)
            {
                MessageBox.Show("Wszystkie pola muszą być wypełnione.", "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            string username = usernameTextBox.Text;
            string password = passwordTextBox.Password;
            string role = roleComboBox.SelectedItem.ToString()!;
            bool success = Database.DatabaseUsers.CreateUser(username, password, role);
            if (success)
            {
                IsConfirmed = true;
                await CloseDialogAsync();
            }
            else
            {
                MessageBox.Show("Nie udało się dodać użytkownika. Sprawdź, czy nazwa użytkownika jest unikalna.", "Błąd", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            IsConfirmed = false;
            await CloseDialogAsync();
        }
    }
}
