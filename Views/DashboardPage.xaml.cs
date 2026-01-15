using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading.Tasks;
using GeoMSpoofer.Services;
using GeoMSpoofer.Helpers;
using System.Diagnostics;
using System.Collections.Generic;
using System.Net.Http;


namespace GeoMSpoofer.Views
{
    public partial class DashboardPage : Page
    {
        private SpoofingService _spoofingService;
        private bool _globalSpoofingActive = false;
        private Dictionary<string, bool> _spoofStatus = new Dictionary<string, bool>();

        public DashboardPage()
        {
            InitializeComponent();
            _spoofingService = new SpoofingService();
           
        }

        private async void Page_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadSystemInformation();
            await RefreshLicenseInfo();
            InitializeSpoofingStatus();
        }

        private async Task LoadSystemInformation()
        {
            try
            {
                // Hardware Information
                CpuInfoTextBlock.Text = await Task.Run(() => SystemIdentifierHelper.GetCpuInfo());
                RamInfoTextBlock.Text = await Task.Run(() => SystemIdentifierHelper.GetRamInfo());
                HwidTextBlock.Text = await Task.Run(() => SystemIdentifierHelper.GetHardwareId());
                MacAddressTextBlock.Text = await Task.Run(() => NetworkHelper.GetMacAddress());
                MachineIdTextBlock.Text = await Task.Run(() => SystemIdentifierHelper.GetMachineId());

                // Network Information
                IpAddressTextBlock.Text = await Task.Run(() => NetworkHelper.GetIpAddress());
                HostnameTextBlock.Text = await Task.Run(() => Environment.MachineName);
                NetworkNameTextBlock.Text = await Task.Run(() => NetworkHelper.GetNetworkName());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading system information: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }



        private async Task RefreshLicenseInfo()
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
                MessageBox.Show($"Error refreshing license: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void InitializeSpoofingStatus()
        {
            // Initialize spoof status with spoofable items
            _spoofStatus.Clear();
            _spoofStatus.Add("MAC Address", false);
            _spoofStatus.Add("IP Address", false);
            _spoofStatus.Add("Hostname", false);
            _spoofStatus.Add("HWID", false);
            _spoofStatus.Add("Machine ID", false);
            
            // Update UI
            UpdateSpoofingStatusUI();
        }

        private void UpdateSpoofingStatusUI()
        {
            // Clear existing items
            SpoofStatusPanel.Children.Clear();
            
            // Add status items for each spoofable element
            foreach (var item in _spoofStatus)
            {
                // Create container for the status item
                Border statusBorder = new Border
                {
                    Background = (SolidColorBrush)FindResource("BackgroundBrush"),
                    BorderBrush = (SolidColorBrush)FindResource("BorderBrush"),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(10),
                    Margin = new Thickness(0, 0, 0, 8)
                };
                
                Grid statusGrid = new Grid();
                statusGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                statusGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                
                // Status information
                StackPanel infoPanel = new StackPanel();
                
                TextBlock nameBlock = new TextBlock
                {
                    Text = item.Key,
                    Foreground = (SolidColorBrush)FindResource("TextBrush"),
                    FontWeight = FontWeights.SemiBold
                };
                
                TextBlock statusBlock = new TextBlock
                {
                    Text = item.Value ? "Spoofed" : "Not Spoofed",
                    Foreground = item.Value ? 
                        (SolidColorBrush)FindResource("SuccessBrush") : 
                        (SolidColorBrush)FindResource("ErrorBrush"),
                    Margin = new Thickness(0, 3, 0, 0)
                };
                
                infoPanel.Children.Add(nameBlock);
                infoPanel.Children.Add(statusBlock);
                
                Grid.SetColumn(infoPanel, 0);
                statusGrid.Children.Add(infoPanel);
                
                // Status toggle button
                Button toggleButton = new Button
                {
                    Content = item.Value ? "Deactivate" : "Activate",
                    Style = (Style)FindResource("ActionButtonStyle"),
                    Width = 100,
                    Tag = item.Key // Store the key for identification
                };
                
                toggleButton.Click += SpoofToggleButton_Click;
                
                Grid.SetColumn(toggleButton, 1);
                statusGrid.Children.Add(toggleButton);
                
                statusBorder.Child = statusGrid;
                SpoofStatusPanel.Children.Add(statusBorder);
            }
            
            // Update global status
            _globalSpoofingActive = _spoofStatus.ContainsValue(true);
            GlobalStatusTextBlock.Text = _globalSpoofingActive ? "Active" : "Not active";
            GlobalStatusTextBlock.Foreground = _globalSpoofingActive ? 
                (SolidColorBrush)FindResource("SuccessBrush") : 
                (SolidColorBrush)FindResource("ErrorBrush");
            
            GlobalToggleButton.Content = _globalSpoofingActive ? "Deactivate All" : "Activate All";
        }

        private void SpoofToggleButton_Click(object sender, RoutedEventArgs e)
        {
            Button button = sender as Button;
            string key = button.Tag.ToString();
            
            // Toggle the status
            _spoofStatus[key] = !_spoofStatus[key];
            
            // Apply the spoofing
            if (_spoofStatus[key])
            {
                ApplySpoofing(key);
            }
            else
            {
                RemoveSpoofing(key);
            }
            
            // Update UI
            UpdateSpoofingStatusUI();
        }

        private void GlobalToggleButton_Click(object sender, RoutedEventArgs e)
        {
            _globalSpoofingActive = !_globalSpoofingActive;
            
            // Toggle all spoofing
            foreach (var key in _spoofStatus.Keys)
            {
                _spoofStatus[key] = _globalSpoofingActive;
                
                if (_globalSpoofingActive)
                {
                    ApplySpoofing(key);
                }
                else
                {
                    RemoveSpoofing(key);
                }
            }
            
            // Update UI
            UpdateSpoofingStatusUI();
        }

        private void ApplySpoofing(string identifier)
        {
            try
            {
                switch (identifier)
                {
                    case "MAC Address":
                        _spoofingService.SpoofMacAddress();
                        break;
                    case "IP Address":
                        _spoofingService.SpoofIpAddress();
                        break;
                    case "Hostname":
                        _spoofingService.SpoofHostname();
                        break;
                    case "HWID":
                        _spoofingService.SpoofHardwareId();
                        break;
                    case "Machine ID":
                        _spoofingService.SpoofMachineId();
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error applying spoofing for {identifier}: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
                // Revert status on error
                _spoofStatus[identifier] = false;
                UpdateSpoofingStatusUI();
            }
        }

        private void RemoveSpoofing(string identifier)
        {
            try
            {
                switch (identifier)
                {
                    case "MAC Address":
                        _spoofingService.RestoreMacAddress();
                        break;
                    case "IP Address":
                        _spoofingService.RestoreIpAddress();
                        break;
                    case "Hostname":
                        _spoofingService.RestoreHostname();
                        break;
                    case "HWID":
                        _spoofingService.RestoreHardwareId();
                        break;
                    case "Machine ID":
                        _spoofingService.RestoreMachineId();
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error removing spoofing for {identifier}: {ex.Message}", "Spoofing Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void RefreshLicenseButton_Click(object sender, RoutedEventArgs e)
        {
            await RefreshLicenseInfo();
        }

        private void GoToSpoofingButton_Click(object sender, RoutedEventArgs e)
        {
            // Find the parent window and navigate to the spoofing page
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                // Find the spoofing button by name and trigger a click
                if (mainWindow.FindName("SpoofingButton") is Button spoofingButton)
                {
                    spoofingButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                }
            }
        }
    }
}