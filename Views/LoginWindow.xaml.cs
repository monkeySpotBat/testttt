using System;
using System.Windows;
using GeoMSpoofer.Models;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace GeoMSpoofer.Views
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            LoadFromRegistry();

            // Pre-fill the license key from the command line if provided
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1 && !string.IsNullOrEmpty(args[1]))
            {
                LicenseKeyTextBox.Text = args[1];
            }
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                LoginButton.IsEnabled = false;
                StatusMessageTextBlock.Text = "Signing in...";
                string email = EmailTextBox.Text.Trim();
                string password = PasswordBox.Password;

                if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
                {
                    StatusMessageTextBlock.Text = "Please enter your email and password.";
                    LoginButton.IsEnabled = true;
                    return;
                }

                

                var user = await App.AuthService.SignInWithEmailAndPassword(email, password);

                if (user != null)
                {
                    App.CurrentUser = user;
                   

                    bool hasValidLicense = await CheckUserLicense(user.UserId);

                    if (hasValidLicense)
                    {
                        StatusMessageTextBlock.Text = "Access granted. Opening application...";
                        // *** NEU: Speichere in Registry wenn Remember Me aktiviert ist ***
                        if (RememberMeCheckBox.IsChecked == true)
                        {
                            SaveToRegistry(email, password);
                        }

                        var mainWindow = new MainWindow();
                        mainWindow.Show();
                        this.Close();
                    }
                    else
                    {
                        StatusMessageTextBlock.Text = "No valid license found for your account.";
                        LoginButton.IsEnabled = true;
                    }
                }
                else
                {
                    StatusMessageTextBlock.Text = "Authentication failed. Please check your credentials and try again.";
                    LoginButton.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Login error: {ex.Message}", "Login Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusMessageTextBlock.Text = $"Login error: {ex.Message}";
                LoginButton.IsEnabled = true;
            }
        }


        private void SaveLoginCredentials(string email, string password)
        {
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\GeoMSpoofer"))
                {
                    if (key != null)
                    {
                        key.SetValue("Email", email);
                        key.SetValue("Password", Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(password)));
                        key.SetValue("AutoLogin", true);

                        System.Diagnostics.Debug.WriteLine("Credentials saved to registry");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error saving credentials: {ex.Message}");
            }
        }



        // Lade gespeicherte Anmeldedaten
        private void LoadSavedCredentials()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\GeoMSpoofer"))
                {
                    if (key != null)
                    {
                        var autoLogin = key.GetValue("AutoLogin");
                        if (autoLogin != null && (bool)autoLogin)
                        {
                            var email = key.GetValue("Email")?.ToString();
                            var passwordBase64 = key.GetValue("Password")?.ToString();

                            if (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(passwordBase64))
                            {
                                System.Diagnostics.Debug.WriteLine($"Loading credentials from registry: {email}");

                                EmailTextBox.Text = email;
                                PasswordBox.Password = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(passwordBase64));
                                RememberMeCheckBox.IsChecked = true;

                                // Automatisch einloggen nach kurzer Verzögerung
                                this.Dispatcher.BeginInvoke(new Action(() =>
                                {
                                    System.Diagnostics.Debug.WriteLine("Auto-login triggered");
                                    LoginButton_Click(null, null);
                                }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading credentials: {ex.Message}");
            }
        }



        // Lösche gespeicherte Anmeldedaten
        private void ClearSavedCredentials()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\GeoMSpoofer", true))
                {
                    if (key != null)
                    {
                        key.DeleteValue("Email", false);
                        key.DeleteValue("Password", false);
                        key.DeleteValue("AutoLogin", false);

                        System.Diagnostics.Debug.WriteLine("Credentials cleared from registry");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error clearing credentials: {ex.Message}");
            }
        }

        private void SaveToRegistry(string email, string password)
        {
            try
            {
                RegistryKey key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\GeoMSpoofer");
                key.SetValue("SavedEmail", email);
                key.SetValue("SavedPassword", password);
                key.SetValue("RememberMe", true);
                key.Close();
            }
            catch
            {
                // Fehler ignorieren
            }
        }
        // Lade aus Registry
        private void LoadFromRegistry()
        {
            try
            {
                RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\GeoMSpoofer");
                if (key != null)
                {
                    bool rememberMe = Convert.ToBoolean(key.GetValue("RememberMe", false));
                    if (rememberMe)
                    {
                        EmailTextBox.Text = key.GetValue("SavedEmail", "").ToString();
                        PasswordBox.Password = key.GetValue("SavedPassword", "").ToString();
                        RememberMeCheckBox.IsChecked = true;

                        // *** NEU: Automatischer Login nach kurzer Verzögerung ***
                        this.Dispatcher.BeginInvoke(new Action(() =>
                        {
                            LoginButton_Click(null, null);
                        }), System.Windows.Threading.DispatcherPriority.ApplicationIdle);
                    }
                    key.Close();
                }
            }
            catch
            {
                // Fehler ignorieren
            }
        }

        private void RememberMeCheckBox_Unchecked(object sender, RoutedEventArgs e)
        {
            // Wenn Remember Me deaktiviert wird, lösche gespeicherte Daten
            ClearSavedCredentials();
        }

        private async void ValidateLicenseButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ValidateLicenseButton.IsEnabled = false;
                StatusMessageTextBlock.Text = "Validating license...";
                
                string licenseKey = LicenseKeyTextBox.Text.Trim();
                
                if (string.IsNullOrEmpty(licenseKey))
                {
                    StatusMessageTextBlock.Text = "Please enter a license key.";
                    ValidateLicenseButton.IsEnabled = true;
                    return;
                }
                
                // Check if user is authenticated
                if (App.CurrentUser == null)
                {
                    StatusMessageTextBlock.Text = "Please login first before validating a license.";
                    ValidateLicenseButton.IsEnabled = true;
                    return;
                }
                
                // Validate the license
                var license = await App.FirestoreService.VerifyLicense(App.CurrentUser.UserId, licenseKey);
                
                if (license != null)
                {
                    App.UserLicense = license;
                    
                    // Open the main window
                    var mainWindow = new MainWindow();
                    mainWindow.Show();
                    
                    // Close this window
                    this.Close();
                }
                else
                {
                    StatusMessageTextBlock.Text = "Invalid license key or license already in use. Please try another key.";
                    ValidateLicenseButton.IsEnabled = true;
                }
            }
            catch (Exception ex)
            {
                StatusMessageTextBlock.Text = $"License validation error: {ex.Message}";
                ValidateLicenseButton.IsEnabled = true;
            }
        }

        private async Task<bool> CheckUserLicense(string userId)
        {
            try
            {
                StatusMessageTextBlock.Text = "Checking license...";

                var license = await App.FirestoreService.GetUserLicense(userId);

                if (license != null)
                {
                    // ENTFERNE DIESE DEBUG-MESSAGEBOX:
                    // MessageBox.Show($"License found:\nLicense ID: {license.LicenseId}\nIs Used: {license.IsUsed}\nIs Valid: {license.IsValid}\nExpiry: {license.ExpirationDate}\nStatus: {license.Status}\nUsedBy: {license.UsedBy}\nIs Expired: {license.IsExpired}", 
                    //     "License Debug", MessageBoxButton.OK, MessageBoxImage.Information);

                    if (license.IsValid && license.IsUsed && !license.IsExpired)
                    {
                        App.UserLicense = license;
                        StatusMessageTextBlock.Text = "License validated successfully.";
                        return true;
                    }
                    else
                    {
                        string errorMessage = "";
                        if (!license.IsValid) errorMessage += "License is not valid. ";
                        if (!license.IsUsed) errorMessage += "License is not used/activated. ";
                        if (license.IsExpired) errorMessage += $"License expired on {license.ExpirationDate}. ";

                        StatusMessageTextBlock.Text = "License validation failed.";
                        MessageBox.Show($"License validation failed:\n{errorMessage}",
                            "License Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return false;
                    }
                }
                else
                {
                    StatusMessageTextBlock.Text = "No license found.";
                    MessageBox.Show("No license found for your account. Please contact support.",
                        "License Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }
            }
            catch (Exception ex)
            {
                StatusMessageTextBlock.Text = $"License check failed: {ex.Message}";
                MessageBox.Show($"Failed to validate license: {ex.Message}",
                    "License Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private void EmailTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {

        }
    }
}