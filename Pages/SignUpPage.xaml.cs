using ApiInterface.ApiInterface;
using System;
using System.Collections.Generic;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using Model;
using ApiInterface;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace UltimateSurveillanceClient
{
    /// <summary>
    /// Interaction logic for SignUpPage.xaml
    /// </summary>
    public partial class SignUpPage : Page
    {
        private readonly ApiService _apiService = new ApiService();

        public SignUpPage()
        {
            InitializeComponent();
            LoadCities();
        }


        private async Task LoadCities()
        {
            try
            {
                List<City>? cities = await _apiService.GetAllCities();
                CityComboBox.ItemsSource = cities;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load cities: {ex.Message}", "Error",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void SignUpButton_Click(object sender, RoutedEventArgs e)
        {
            string identityNumber = IdentityNumberTextBox.Text.Trim();
            string firstName = FirstNameTextBox.Text.Trim();
            string lastName = LastNameTextBox.Text.Trim();
            string phoneNumber = PhoneNumberTextBox.Text.Trim();
            string email = EmailTextBox.Text.Trim();
            DateTime? birthDate = BirthDatePicker.SelectedDate;
            string? city = CityComboBox.SelectedItem as string;
            string? district = DistrictComboBox.SelectedItem as string;

            if (string.IsNullOrWhiteSpace(identityNumber) ||
                string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(city) ||
                string.IsNullOrWhiteSpace(district))
            {
                MessageBox.Show("Please complete all required fields, including city and district.",
                    "Missing Information", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // TODO: Save user or navigate to the next page
            MessageBox.Show($"Account details captured for {firstName} {lastName} ({city} - {district}).");
        }

        private void CityComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
