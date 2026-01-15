using System;
using System.Windows;
using GeoMSpoofer.Services;
using GeoMSpoofer.Models;
using System.IO;

namespace GeoMSpoofer
{
    public partial class App : Application
    {
        public static FirebaseAuthService AuthService { get; private set; }
        public static FirestoreService FirestoreService { get; private set; }
        public static User CurrentUser { get; set; }
        public static License UserLicense { get; set; }
        public static string AppVersion => "1.0.0";

        public static string SavedEmail { get; set; }
        public static string SavedPassword { get; set; }
        public static bool AutoLoginEnabled { get; set; }

        private readonly string _credentialsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GeoMSpoofer", "credentials.json");

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            
            AuthService = new FirebaseAuthService();
            FirestoreService = new FirestoreService();
            
            // Initialize Firebase and ensure directory exists for user data
            Directory.CreateDirectory(Path.GetDirectoryName(_credentialsPath));
            
            // Check for stored credentials for auto-login
            CheckStoredCredentials();
        }

        private void CheckStoredCredentials()
        {
            try
            {
                if (File.Exists(_credentialsPath))
                {
                    var credentials = File.ReadAllText(_credentialsPath);
                    var parts = credentials.Split('|');
                    if (parts.Length == 2)
                    {
                        string email = parts[0];
                        string password = parts[1];
                        
                        // Auto login will be handled in the LoginWindow
                        // We just pass the info to the LoginWindow
                        App.Current.Properties["AutoLoginEmail"] = email;
                        App.Current.Properties["AutoLoginPassword"] = password;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error reading stored credentials: {ex.Message}", "Auto-login Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public static void SaveCredentials(string email, string password)
        {
            try
            {
                string credentialsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GeoMSpoofer", "credentials.json");
                File.WriteAllText(credentialsPath, $"{email}|{password}");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save credentials: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public static void ClearCredentials()
        {
            try
            {
                string credentialsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "GeoMSpoofer", "credentials.json");
                if (File.Exists(credentialsPath))
                {
                    File.Delete(credentialsPath);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to clear credentials: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}