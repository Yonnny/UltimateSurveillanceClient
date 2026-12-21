using ApiInterface.ApiInterface;
using Model;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using ApiInterface;

namespace UltimateSurveillanceClient
{
    /// <summary>
    /// Interaction logic for LogInPage.xaml
    /// </summary>
    public partial class LogInPage : Page
    {
        public LogInPage()
        {
            InitializeComponent();
        }

        private async void SignInButton_Click(object sender, RoutedEventArgs e) // might need to remove async
        {
            ApiService apiService = new ApiService();
            string identityNumber = IdentityNumberTextBox.Text;
            string password = PasswordBox.Password;

            IdentityNumberTextBox.Clear();
            PasswordBox.Clear();

            Citizen a = await apiService.LoginAttempt(identityNumber, password);
            if (a.IdentityNumber == identityNumber)
            {
                MessageBox.Show(a.ToString());
            }
            else
            {
                MessageBox.Show(
                        "Invalid arguments!",
                        "Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                                );
            }


        }
    }
}
