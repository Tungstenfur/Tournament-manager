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

namespace TournamentManager.Windows
{
    /// <summary>
    /// Logika interakcji dla klasy RegisterFirstUser.xaml
    /// </summary>
    public partial class RegisterFirstUser : CustomDialog
    {
        private readonly ResultDialog _resultDialog;

        public Task<bool> Completion => _resultDialog.Completion;

        public RegisterFirstUser()
        {
            InitializeComponent();
            _resultDialog = new ResultDialog(this);
        }

        private async void registerButton_Click(object sender, RoutedEventArgs e)
        {
            if(passwordBox.Password != repeatPasswordBox.Password)
            {
                await _resultDialog.ShowMessageAsync("Błąd", "Hasła nie są takie same!");
                return;
            }
            if(usernameBox.Text.Length==0)
            {
                await _resultDialog.ShowMessageAsync("Błąd", "Nazwa użytkownika nie może być pusta!");
                return;
            }
            if(passwordBox.Password.Length < 8)
            {
                await _resultDialog.ShowMessageAsync("Błąd", "Hasło musi mieć co najmniej 8 znaków!");
                return;
            }
            try
            {
                if (!Database.DatabaseUsers.CreateUser(usernameBox.Text, passwordBox.Password, "superadmin"))
                {
                    await _resultDialog.ShowMessageAsync("Błąd", "Nie udało się utworzyć użytkownika. Sprawdź, czy nazwa użytkownika jest unikalna.");
                    return;
                }
            }
            catch (Exception ex)
            {
                await _resultDialog.ShowMessageAsync("Błąd", $"Nie udało się utworzyć użytkownika.\n{ex.Message}");
                return;
            }
            await _resultDialog.CompleteAsync(true);
        }

        private async void CancelButton_Click(object sender, RoutedEventArgs e) => await _resultDialog.CompleteAsync(false);
    }
}
