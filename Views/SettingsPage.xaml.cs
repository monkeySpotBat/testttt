using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;

namespace GeoMSpoofer.Views
{
    public partial class SettingsPage : Page
    {
        private const string AppName = "GeoM Spoofer";
        private const string RegistryStartupKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string SettingsFileName = "settings.json";
        private readonly string _settingsFilePath;

        private bool _isLoadingSettings = false;

        public SettingsPage()
        {
            InitializeComponent();
            _settingsFilePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "GeoMSpoofer", 
                SettingsFileName);
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            LoadUserInfo();
            await LoadLicenseInfo();
            LoadApplicationSettings();
        }

        private void LoadUserInfo()
        {
            if (App.CurrentUser != null)
            {
                EmailTextBlock.Text = App.CurrentUser.Email;
            }
        }

        private async Task LoadLicenseInfo()
        {
            try
            {
                var license = await App.FirestoreService.GetUserLicense(App.CurrentUser.UserId);
                
                if (license != null)
                {
                    App.UserLicense = license;
                    TimeSpan timeLeft = license.ExpirationDate - DateTime.Now;
                    
                    if (timeLeft.TotalDays > 0)
                    {
                        LicenseStatusTextBlock.Text = "Active";
                        LicenseStatusTextBlock.Foreground = (SolidColorBrush)FindResource("SuccessBrush");
                        LicenseExpirationTextBlock.Text = $"{Math.Ceiling(timeLeft.TotalDays)} days remaining";
                    }
                    else
                    {
                        LicenseStatusTextBlock.Text = "Expired";
                        LicenseStatusTextBlock.Foreground = (SolidColorBrush)FindResource("ErrorBrush");
                        LicenseExpirationTextBlock.Text = "License has expired";
                        LicenseExpirationTextBlock.Foreground = (SolidColorBrush)FindResource("ErrorBrush");
                    }
                }
                else
                {
                    LicenseStatusTextBlock.Text = "Invalid";
                    LicenseStatusTextBlock.Foreground = (SolidColorBrush)FindResource("ErrorBrush");
                    LicenseExpirationTextBlock.Text = "No valid license found";
                    LicenseExpirationTextBlock.Foreground = (SolidColorBrush)FindResource("ErrorBrush");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading license information: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadApplicationSettings()
        {
            _isLoadingSettings = true;
            
            try
            {
                // Check if app is set to run at startup
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryStartupKey, false))
                {
                    StartupCheckBox.IsChecked = key?.GetValue(AppName) != null;
                }
                
                // Load other settings from file
                if (File.Exists(_settingsFilePath))
                {
                    string json = File.ReadAllText(_settingsFilePath);
                    dynamic settings = Newtonsoft.Json.JsonConvert.DeserializeObject(json);
                    
                    if (settings != null)
                    {
                        MinimizeToTrayCheckBox.IsChecked = settings.MinimizeToTray;
                        AutoSpoofOnStartupCheckBox.IsChecked = settings.AutoSpoofOnStartup;
                        StayLoggedInCheckBox.IsChecked = settings.StayLoggedIn;
                    }
                }
                else
                {
                    // Default settings
                    MinimizeToTrayCheckBox.IsChecked = false;
                    AutoSpoofOnStartupCheckBox.IsChecked = false;
                    StayLoggedInCheckBox.IsChecked = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading application settings: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _isLoadingSettings = false;
            }
        }

        private void SaveApplicationSettings()
        {
            try
            {
                // Save startup setting to registry
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryStartupKey, true))
                {
                    if (StartupCheckBox.IsChecked == true)
                    {
                        string appPath = Process.GetCurrentProcess().MainModule.FileName;
                        key?.SetValue(AppName, appPath);
                    }
                    else
                    {
                        key?.DeleteValue(AppName, false);
                    }
                }
                
                // Save other settings to file
                var settings = new
                {
                    MinimizeToTray = MinimizeToTrayCheckBox.IsChecked,
                    AutoSpoofOnStartup = AutoSpoofOnStartupCheckBox.IsChecked,
                    StayLoggedIn = StayLoggedInCheckBox.IsChecked
                };
                
                // Ensure directory exists
                Directory.CreateDirectory(Path.GetDirectoryName(_settingsFilePath));
                
                // Save settings to file
                string json = Newtonsoft.Json.JsonConvert.SerializeObject(settings, Newtonsoft.Json.Formatting.Indented);
                File.WriteAllText(_settingsFilePath, json);
                
                // Update stay logged in setting
                if (StayLoggedInCheckBox.IsChecked == true)
                {
                    // Save credentials if they are not already saved
                    if (App.CurrentUser != null)
                    {
                        // Credentials are managed in App.xaml.cs during login
                    }
                }
                else
                {
                    // Clear saved credentials
                    App.ClearCredentials();
                }
                
                MessageBox.Show("Settings saved successfully.", "Settings", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving application settings: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ChangePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            // Password change functionality would typically be handled by Firebase Auth
            // Here we'll display a dialog to guide the user through the process
            MessageBox.Show("Please check your email for a password reset link.", "Password Reset", MessageBoxButton.OK, MessageBoxImage.Information);
            
            // Attempt to send a password reset email
            try
            {
                App.AuthService.SendPasswordResetEmail(App.CurrentUser.Email);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error sending password reset email: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateLicenseButton_Click(object sender, RoutedEventArgs e)
        {
            // Create a simple dialog to enter a new license key
            var dialog = new Window
            {
                Title = "Update License",
                Width = 400,
                Height = 200,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = Window.GetWindow(this),
                ResizeMode = ResizeMode.NoResize,
                Background = (SolidColorBrush)FindResource("BackgroundBrush"),
                WindowStyle = WindowStyle.ToolWindow
            };
            
            var grid = new Grid { Margin = new Thickness(20) };
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            
            var label = new TextBlock
            {
                Text = "Enter your new license key:",
                Foreground = (SolidColorBrush)FindResource("TextBrush"),
                Margin = new Thickness(0, 0, 0, 10)
            };
            
            var textBox = new TextBox
            {
                Style = (Style)FindResource("TextBoxStyle"),
                Margin = new Thickness(0, 0, 0, 20)
            };
            
            var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            
            var cancelButton = new Button
            {
                Content = "Cancel",
                Style = (Style)FindResource("ActionButtonStyle"),
                Width = 100,
                Margin = new Thickness(0, 0, 10, 0)
            };
            
            var updateButton = new Button
            {
                Content = "Update",
                Style = (Style)FindResource("ActionButtonStyle"),
                Width = 100
            };
            
            cancelButton.Click += (s, args) => dialog.Close();
            
            updateButton.Click += async (s, args) =>
            {
                if (string.IsNullOrWhiteSpace(textBox.Text))
                {
                    MessageBox.Show("Please enter a valid license key.", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                
                try
                {
                    // Verify the new license key
                    var license = await App.FirestoreService.VerifyLicense(App.CurrentUser.UserId, textBox.Text);
                    
                    if (license != null)
                    {
                        App.UserLicense = license;
                        await LoadLicenseInfo(); // Refresh the license display
                        dialog.Close();
                        MessageBox.Show("License updated successfully.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Invalid license key. Please check your key and try again.", "Invalid License", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error updating license: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };
            
            buttonPanel.Children.Add(cancelButton);
            buttonPanel.Children.Add(updateButton);
            
            Grid.SetRow(label, 0);
            Grid.SetRow(textBox, 1);
            Grid.SetRow(buttonPanel, 2);
            
            grid.Children.Add(label);
            grid.Children.Add(textBox);
            grid.Children.Add(buttonPanel);
            
            dialog.Content = grid;
            dialog.ShowDialog();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            // Ask for confirmation
            MessageBoxResult result = MessageBox.Show(
                "Are you sure you want to log out?", 
                "Confirm Logout", 
                MessageBoxButton.YesNo, 
                MessageBoxImage.Question);
                
            if (result == MessageBoxResult.Yes)
            {
                // Perform logout actions
                App.AuthService.SignOut();
                App.CurrentUser = null;
                App.UserLicense = null;
                
                if (StayLoggedInCheckBox.IsChecked != true)
                {
                    App.ClearCredentials();
                }
                
                // Open login window and close main window
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                
                Window.GetWindow(this).Close();
            }
        }

        private void StartupCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!_isLoadingSettings)
            {
                // Changes will be saved when the Save button is clicked
            }
        }

        private void MinimizeToTrayCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!_isLoadingSettings)
            {
                // Changes will be saved when the Save button is clicked
            }
        }

        private void AutoSpoofOnStartupCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!_isLoadingSettings)
            {
                // Changes will be saved when the Save button is clicked
            }
        }

        private void StayLoggedInCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (!_isLoadingSettings)
            {
                // Changes will be saved when the Save button is clicked
            }
        }

        private void SaveSettingsButton_Click(object sender, RoutedEventArgs e)
        {
            SaveApplicationSettings();
        }

        private void WebsiteButton_Click(object sender, RoutedEventArgs e)
        {
            // Open the website in the default browser
            Process.Start(new ProcessStartInfo
            {
                FileName = "https://spoof-dashboard.vercel.app",
                UseShellExecute = true
            });
        }

        private void SupportButton_Click(object sender, RoutedEventArgs e)
        {
            // Open the support email in the default mail client
            Process.Start(new ProcessStartInfo
            {
                FileName = "mailto:support@geom-t.com",
                UseShellExecute = true
            });
        }
    }
}