using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using GeoMSpoofer.Services;
using GeoMSpoofer.Helpers;
using GeoMSpoofer.Models;

namespace GeoMSpoofer.Views
{
    public partial class SpoofingPage : Page
    {
        private SpoofingService _spoofingService;
        private bool _macSpoofed = false;
        private bool _ipSpoofed = false;
        private bool _hwidSpoofed = false;
        private bool _hostnameSpoofed = false;
        private bool _machineIdSpoofed = false;

        public SpoofingPage()
        {
            InitializeComponent();
            _spoofingService = new SpoofingService();
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCurrentSystemIdentifiers();
            GenerateRandomIdentifiers();
        }

        private async Task LoadCurrentSystemIdentifiers()
        {
            try
            {
                // Load current values
                CurrentMacTextBlock.Text = await Task.Run(() => NetworkHelper.GetMacAddress());
                CurrentIpTextBlock.Text = await Task.Run(() => NetworkHelper.GetIpAddress());
                CurrentHwidTextBlock.Text = await Task.Run(() => SystemIdentifierHelper.GetHardwareId());
                CurrentHostnameTextBlock.Text = await Task.Run(() => Environment.MachineName);
                CurrentMachineIdTextBlock.Text = await Task.Run(() => SystemIdentifierHelper.GetMachineId());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading system identifiers: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GenerateRandomIdentifiers()
        {
            try
            {
                // Generate random identifiers for spoofing
                SpoofedMacTextBox.Text = NetworkHelper.GenerateRandomMacAddress();
                SpoofedIpTextBox.Text = NetworkHelper.GenerateRandomIpAddress();
                SpoofedHwidTextBox.Text = SystemIdentifierHelper.GenerateRandomHardwareId();
                SpoofedHostnameTextBox.Text = SystemIdentifierHelper.GenerateRandomHostname();
                SpoofedMachineIdTextBox.Text = SystemIdentifierHelper.GenerateRandomMachineId();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating random identifiers: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        #region Global Controls
        private async void GlobalActivateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Create a default profile with current values
                var profile = SpoofingProfile.CreateDefaultProfile("QuickSpoof");
                profile.MacAddress = SpoofedMacTextBox.Text;
                profile.IpAddress = SpoofedIpTextBox.Text;
                profile.HardwareId = SpoofedHwidTextBox.Text;
                profile.Hostname = SpoofedHostnameTextBox.Text;
                profile.MachineId = SpoofedMachineIdTextBox.Text;
                profile.UseAdvancedSpoofing = true;
                profile.GradualSpoofing = true; // Use gradual spoofing for better anti-detection
                profile.SpoofingDelayMs = 500;

                // Apply profile with gradual spoofing
                await _spoofingService.ApplyProfileAsync(profile);
                
                // Update UI states
                _macSpoofed = true;
                _ipSpoofed = true;
                _hwidSpoofed = true;
                _hostnameSpoofed = true;
                _machineIdSpoofed = true;
                
                UpdateAllStatusIndicators();
                
                MessageBox.Show("✅ Alle Spoofing-Features wurden aktiviert!\n\n" +
                              "🔒 Deep System Spoofing ist aktiv:\n" +
                              "• Tiefe Registry-Spoofing\n" +
                              "• Event-Log-Bereinigung\n" +
                              "• Browser-Cache-Bereinigung\n" +
                              "• System-Fingerprint-Masking\n\n" +
                              "Das System ist jetzt maximal geschützt!", 
                              "Erfolgreich aktiviert", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error activating all spoofing features: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateAllStatusIndicators()
        {
            // Update MAC status
            MacStatusTextBlock.Text = _macSpoofed ? "Spoofed" : "Not Spoofed";
            MacStatusTextBlock.Foreground = _macSpoofed ? (SolidColorBrush)FindResource("SuccessBrush") : (SolidColorBrush)FindResource("ErrorBrush");
            MacToggleButton.Content = _macSpoofed ? "Deactivate" : "Activate";

            // Update IP status
            IpStatusTextBlock.Text = _ipSpoofed ? "Spoofed" : "Not Spoofed";
            IpStatusTextBlock.Foreground = _ipSpoofed ? (SolidColorBrush)FindResource("SuccessBrush") : (SolidColorBrush)FindResource("ErrorBrush");
            IpToggleButton.Content = _ipSpoofed ? "Deactivate" : "Activate";

            // Update HWID status
            HwidStatusTextBlock.Text = _hwidSpoofed ? "Spoofed" : "Not Spoofed";
            HwidStatusTextBlock.Foreground = _hwidSpoofed ? (SolidColorBrush)FindResource("SuccessBrush") : (SolidColorBrush)FindResource("ErrorBrush");
            HwidToggleButton.Content = _hwidSpoofed ? "Deactivate" : "Activate";

            // Update Hostname status
            HostnameStatusTextBlock.Text = _hostnameSpoofed ? "Spoofed" : "Not Spoofed";
            HostnameStatusTextBlock.Foreground = _hostnameSpoofed ? (SolidColorBrush)FindResource("SuccessBrush") : (SolidColorBrush)FindResource("ErrorBrush");
            HostnameToggleButton.Content = _hostnameSpoofed ? "Deactivate" : "Activate";

            // Update Machine ID status
            MachineIdStatusTextBlock.Text = _machineIdSpoofed ? "Spoofed" : "Not Spoofed";
            MachineIdStatusTextBlock.Foreground = _machineIdSpoofed ? (SolidColorBrush)FindResource("SuccessBrush") : (SolidColorBrush)FindResource("ErrorBrush");
            MachineIdToggleButton.Content = _machineIdSpoofed ? "Deactivate" : "Activate";
        }

        private void GlobalDeactivateButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Deactivate all spoofing features
                RemoveMacSpoofing();
                RemoveIpSpoofing();
                RemoveHwidSpoofing();
                RemoveHostnameSpoofing();
                RemoveMachineIdSpoofing();
                
                MessageBox.Show("All spoofing features have been deactivated.", "Success", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error deactivating all spoofing features: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        #endregion

        #region MAC Address Spoofing
        private void MacToggleButton_Click(object sender, RoutedEventArgs e)
        {
            if (_macSpoofed)
            {
                RemoveMacSpoofing();
            }
            else
            {
                ApplyMacSpoofing();
            }
        }

        private void RandomMacButton_Click(object sender, RoutedEventArgs e)
        {
            SpoofedMacTextBox.Text = NetworkHelper.GenerateRandomMacAddress();
        }

        private void ApplyMacSpoofing()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SpoofedMacTextBox.Text))
                {
                    MessageBox.Show("Please enter a valid MAC address or generate a random one.", "Input Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _spoofingService.SpoofMacAddress(SpoofedMacTextBox.Text);
                _macSpoofed = true;
                
                // Update UI
                MacStatusTextBlock.Text = "Spoofed";
                MacStatusTextBlock.Foreground = (SolidColorBrush)FindResource("SuccessBrush");
                MacToggleButton.Content = "Deactivate";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error spoofing MAC address: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RemoveMacSpoofing()
        {
            try
            {
                _spoofingService.RestoreMacAddress();
                _macSpoofed = false;
                
                // Update UI
                MacStatusTextBlock.Text = "Not Spoofed";
                MacStatusTextBlock.Foreground = (SolidColorBrush)FindResource("ErrorBrush");
                MacToggleButton.Content = "Activate";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error restoring MAC address: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        #endregion

        #region IP Address Spoofing
        private void IpToggleButton_Click(object sender, RoutedEventArgs e)
        {
            if (_ipSpoofed)
            {
                RemoveIpSpoofing();
            }
            else
            {
                ApplyIpSpoofing();
            }
        }

        private void RandomIpButton_Click(object sender, RoutedEventArgs e)
        {
            SpoofedIpTextBox.Text = NetworkHelper.GenerateRandomIpAddress();
        }

        private void ApplyIpSpoofing()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SpoofedIpTextBox.Text))
                {
                    MessageBox.Show("Please enter a valid IP address or generate a random one.", "Input Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _spoofingService.SpoofIpAddress(SpoofedIpTextBox.Text);
                _ipSpoofed = true;
                
                // Update UI
                IpStatusTextBlock.Text = "Spoofed";
                IpStatusTextBlock.Foreground = (SolidColorBrush)FindResource("SuccessBrush");
                IpToggleButton.Content = "Deactivate";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error spoofing IP address: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RemoveIpSpoofing()
        {
            try
            {
                _spoofingService.RestoreIpAddress();
                _ipSpoofed = false;
                
                // Update UI
                IpStatusTextBlock.Text = "Not Spoofed";
                IpStatusTextBlock.Foreground = (SolidColorBrush)FindResource("ErrorBrush");
                IpToggleButton.Content = "Activate";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error restoring IP address: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        #endregion

        #region HWID Spoofing
        private void HwidToggleButton_Click(object sender, RoutedEventArgs e)
        {
            if (_hwidSpoofed)
            {
                RemoveHwidSpoofing();
            }
            else
            {
                ApplyHwidSpoofing();
            }
        }

        private void RandomHwidButton_Click(object sender, RoutedEventArgs e)
        {
            SpoofedHwidTextBox.Text = SystemIdentifierHelper.GenerateRandomHardwareId();
        }

        private void ApplyHwidSpoofing()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SpoofedHwidTextBox.Text))
                {
                    MessageBox.Show("Please enter a valid hardware ID or generate a random one.", "Input Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _spoofingService.SpoofHardwareId(SpoofedHwidTextBox.Text);
                _hwidSpoofed = true;
                
                // Update UI
                HwidStatusTextBlock.Text = "Spoofed";
                HwidStatusTextBlock.Foreground = (SolidColorBrush)FindResource("SuccessBrush");
                HwidToggleButton.Content = "Deactivate";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error spoofing hardware ID: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RemoveHwidSpoofing()
        {
            try
            {
                _spoofingService.RestoreHardwareId();
                _hwidSpoofed = false;
                
                // Update UI
                HwidStatusTextBlock.Text = "Not Spoofed";
                HwidStatusTextBlock.Foreground = (SolidColorBrush)FindResource("ErrorBrush");
                HwidToggleButton.Content = "Activate";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error restoring hardware ID: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        #endregion

        #region Hostname Spoofing
        private void HostnameToggleButton_Click(object sender, RoutedEventArgs e)
        {
            if (_hostnameSpoofed)
            {
                RemoveHostnameSpoofing();
            }
            else
            {
                ApplyHostnameSpoofing();
            }
        }

        private void RandomHostnameButton_Click(object sender, RoutedEventArgs e)
        {
            SpoofedHostnameTextBox.Text = SystemIdentifierHelper.GenerateRandomHostname();
        }

        private void ApplyHostnameSpoofing()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SpoofedHostnameTextBox.Text))
                {
                    MessageBox.Show("Please enter a valid hostname or generate a random one.", "Input Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _spoofingService.SpoofHostname(SpoofedHostnameTextBox.Text);
                _hostnameSpoofed = true;
                
                // Update UI
                HostnameStatusTextBlock.Text = "Spoofed";
                HostnameStatusTextBlock.Foreground = (SolidColorBrush)FindResource("SuccessBrush");
                HostnameToggleButton.Content = "Deactivate";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error spoofing hostname: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RemoveHostnameSpoofing()
        {
            try
            {
                _spoofingService.RestoreHostname();
                _hostnameSpoofed = false;
                
                // Update UI
                HostnameStatusTextBlock.Text = "Not Spoofed";
                HostnameStatusTextBlock.Foreground = (SolidColorBrush)FindResource("ErrorBrush");
                HostnameToggleButton.Content = "Activate";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error restoring hostname: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        #endregion

        #region Machine ID Spoofing
        private void MachineIdToggleButton_Click(object sender, RoutedEventArgs e)
        {
            if (_machineIdSpoofed)
            {
                RemoveMachineIdSpoofing();
            }
            else
            {
                ApplyMachineIdSpoofing();
            }
        }

        private void RandomMachineIdButton_Click(object sender, RoutedEventArgs e)
        {
            SpoofedMachineIdTextBox.Text = SystemIdentifierHelper.GenerateRandomMachineId();
        }

        private void ApplyMachineIdSpoofing()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SpoofedMachineIdTextBox.Text))
                {
                    MessageBox.Show("Please enter a valid machine ID or generate a random one.", "Input Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                _spoofingService.SpoofMachineId(SpoofedMachineIdTextBox.Text);
                _machineIdSpoofed = true;
                
                // Update UI
                MachineIdStatusTextBlock.Text = "Spoofed";
                MachineIdStatusTextBlock.Foreground = (SolidColorBrush)FindResource("SuccessBrush");
                MachineIdToggleButton.Content = "Deactivate";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error spoofing machine ID: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RemoveMachineIdSpoofing()
        {
            try
            {
                _spoofingService.RestoreMachineId();
                _machineIdSpoofed = false;
                
                // Update UI
                MachineIdStatusTextBlock.Text = "Not Spoofed";
                MachineIdStatusTextBlock.Foreground = (SolidColorBrush)FindResource("ErrorBrush");
                MachineIdToggleButton.Content = "Activate";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error restoring machine ID: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        #endregion

        private void SpoofedMacTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {

        }
    }
}