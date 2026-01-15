using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using Microsoft.Win32;
using GeoMSpoofer.Helpers;

namespace GeoMSpoofer.Services
{
    public class SpoofingService
    {
        // Store original values for restoration
        private Dictionary<string, string> _originalValues = new Dictionary<string, string>();
        private const string BackupFolderPath = "BackupValues";
        private ProfileService _profileService;
        private DeepSystemSpoofingService _deepSpoofingService;

        public SpoofingService()
        {
            // Ensure backup folder exists
            Directory.CreateDirectory(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeoMSpoofer",
                BackupFolderPath));
            
            // Load backup values if they exist
            LoadBackupValues();
            
            // Initialize profile service
            _profileService = new ProfileService();
            
            // Initialize deep spoofing service
            _deepSpoofingService = new DeepSystemSpoofingService();
            
            // Clean old logs on startup
            LoggingHelper.CleanOldLogs(7);
            LoggingHelper.LogInfo("SpoofingService initialized", "SERVICE");
        }

        #region MAC Address Spoofing
        public void SpoofMacAddress(string newMacAddress = null)
        {
            LoggingHelper.LogSpoofing("Starting", "MAC Address", NetworkHelper.GetMacAddress());
            
            // Backup original MAC address if not already backed up
            if (!_originalValues.ContainsKey("MacAddress"))
            {
                _originalValues["MacAddress"] = NetworkHelper.GetMacAddress();
                SaveBackupValue("MacAddress", _originalValues["MacAddress"]);
            }

            // If no MAC address is provided, generate a realistic one with real OUI
            if (string.IsNullOrEmpty(newMacAddress))
            {
                newMacAddress = NetworkHelper.GenerateRandomMacAddress();
                LoggingHelper.LogInfo($"Generated realistic MAC address: {newMacAddress}", "MAC");
            }

            // Get network adapters
            using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapter WHERE PhysicalAdapter=True"))
            {
                foreach (var adapter in searcher.Get())
                {
                    string adapterName = adapter["Name"].ToString();
                    string deviceId = adapter["DeviceID"].ToString();

                    // Find registry key for this adapter
                    string registryPath = $@"SYSTEM\CurrentControlSet\Control\Class\{{4D36E972-E325-11CE-BFC1-08002BE10318}}\{deviceId:D4}";
                    
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath, true))
                    {
                        if (key != null)
                        {
                            // Save original value if it exists
                            object originalValue = key.GetValue("NetworkAddress");
                            if (originalValue != null && !_originalValues.ContainsKey($"MacAddress_{deviceId}"))
                            {
                                _originalValues[$"MacAddress_{deviceId}"] = originalValue.ToString();
                                SaveBackupValue($"MacAddress_{deviceId}", originalValue.ToString());
                            }

                            // Set new MAC address
                            key.SetValue("NetworkAddress", newMacAddress.Replace(":", "").Replace("-", ""), RegistryValueKind.String);
                            
                            // Disable and re-enable the adapter to apply changes
                            DisableEnableNetworkAdapter(adapterName);
                        }
                    }
                }
            }
        }

        public void RestoreMacAddress()
        {
            // Get network adapters
            using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_NetworkAdapter WHERE PhysicalAdapter=True"))
            {
                foreach (var adapter in searcher.Get())
                {
                    string adapterName = adapter["Name"].ToString();
                    string deviceId = adapter["DeviceID"].ToString();

                    // Find registry key for this adapter
                    string registryPath = $@"SYSTEM\CurrentControlSet\Control\Class\{{4D36E972-E325-11CE-BFC1-08002BE10318}}\{deviceId:D4}";
                    
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath, true))
                    {
                        if (key != null)
                        {
                            // Restore original value if it exists
                            if (_originalValues.TryGetValue($"MacAddress_{deviceId}", out string originalMac))
                            {
                                // Remove NetworkAddress key to restore default MAC
                                key.DeleteValue("NetworkAddress", false);
                            }
                            else
                            {
                                // No original value found, just delete the key
                                key.DeleteValue("NetworkAddress", false);
                            }
                            
                            // Disable and re-enable the adapter to apply changes
                            DisableEnableNetworkAdapter(adapterName);
                        }
                    }
                }
            }
        }

        private void DisableEnableNetworkAdapter(string adapterName)
        {
            try
            {
                // Use netsh to disable and enable the adapter
                ProcessStartInfo psiDisable = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = $"interface set interface \"{adapterName}\" disable",
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                
                Process.Start(psiDisable).WaitForExit();
                
                // Wait a moment before enabling
                System.Threading.Thread.Sleep(1000);
                
                ProcessStartInfo psiEnable = new ProcessStartInfo
                {
                    FileName = "netsh",
                    Arguments = $"interface set interface \"{adapterName}\" enable",
                    CreateNoWindow = true,
                    UseShellExecute = false
                };
                
                Process.Start(psiEnable).WaitForExit();
            }
            catch (Exception ex)
            {
                throw new Exception($"Error disabling/enabling network adapter: {ex.Message}", ex);
            }
        }
        #endregion

        #region IP Address Spoofing
        public void SpoofIpAddress(string newIpAddress = null)
        {
            // Backup original IP address if not already backed up
            if (!_originalValues.ContainsKey("IpAddress"))
            {
                _originalValues["IpAddress"] = NetworkHelper.GetIpAddress();
                SaveBackupValue("IpAddress", _originalValues["IpAddress"]);
            }

            // If no IP address is provided, generate a random one
            if (string.IsNullOrEmpty(newIpAddress))
            {
                newIpAddress = NetworkHelper.GenerateRandomIpAddress();
            }

            // Get the default network interface
            NetworkInterface defaultInterface = null;
            IPGlobalProperties properties = IPGlobalProperties.GetIPGlobalProperties();
            
            foreach (NetworkInterface netInterface in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (netInterface.OperationalStatus == OperationalStatus.Up &&
                    netInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                {
                    defaultInterface = netInterface;
                    break;
                }
            }

            if (defaultInterface == null)
            {
                throw new Exception("No active network interfaces found.");
            }

            // Set static IP address
            string interfaceName = defaultInterface.Name;
            string subnet = "255.255.255.0"; // Default subnet mask
            string gateway = "192.168.1.1";  // Default gateway
            
            // Use netsh to set the static IP
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = $"interface ip set address name=\"{interfaceName}\" static {newIpAddress} {subnet} {gateway}",
                CreateNoWindow = true,
                UseShellExecute = false
            };
            
            Process.Start(psi).WaitForExit();
        }

        public void RestoreIpAddress()
        {
            // Get the default network interface
            NetworkInterface defaultInterface = null;
            
            foreach (NetworkInterface netInterface in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (netInterface.OperationalStatus == OperationalStatus.Up &&
                    netInterface.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                {
                    defaultInterface = netInterface;
                    break;
                }
            }

            if (defaultInterface == null)
            {
                throw new Exception("No active network interfaces found.");
            }

            // Set to DHCP
            string interfaceName = defaultInterface.Name;
            
            // Use netsh to set the interface to DHCP
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = $"interface ip set address name=\"{interfaceName}\" dhcp",
                CreateNoWindow = true,
                UseShellExecute = false
            };
            
            Process.Start(psi).WaitForExit();
        }
        #endregion

        #region Hardware ID Spoofing
        public void SpoofHardwareId(string newHardwareId = null)
        {
            LoggingHelper.LogSpoofing("Starting", "Hardware ID", SystemIdentifierHelper.GetHardwareId());
            
            // Backup original HWID if not already backed up
            if (!_originalValues.ContainsKey("HardwareId"))
            {
                _originalValues["HardwareId"] = SystemIdentifierHelper.GetHardwareId();
                SaveBackupValue("HardwareId", _originalValues["HardwareId"]);
            }

            // If no hardware ID is provided, generate a random one
            if (string.IsNullOrEmpty(newHardwareId))
            {
                newHardwareId = SystemIdentifierHelper.GenerateRandomHardwareId();
            }

            // Set spoofed HWID in registry
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\GeoMSpoofer\Spoofing"))
            {
                if (key != null)
                {
                    key.SetValue("SpoofedHWID", newHardwareId, RegistryValueKind.String);
                }
            }

            // Set registry keys to spoof hardware ID detection
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Control\SystemInformation"))
            {
                if (key != null)
                {
                    // Modify system information that applications might use to identify the system
                    key.SetValue("ComputerHardwareId", newHardwareId, RegistryValueKind.String);
                }
            }
            
            // Set registry keys to spoof hardware information
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"HARDWARE\DESCRIPTION\System\BIOS"))
            {
                if (key != null)
                {
                    // Generate random BIOS information
                    key.SetValue("BaseBoardManufacturer", "Spoof-" + Guid.NewGuid().ToString().Substring(0, 8), RegistryValueKind.String);
                    key.SetValue("BaseBoardProduct", "SpoofBoard-" + Guid.NewGuid().ToString().Substring(0, 6), RegistryValueKind.String);
                    key.SetValue("BaseBoardSerialNumber", newHardwareId, RegistryValueKind.String);
                }
            }
            
            LoggingHelper.LogSpoofing("Applied", "Hardware ID", _originalValues["HardwareId"], newHardwareId);
        }

        public void RestoreHardwareId()
        {
            // Clean up spoofing registry entries
            try
            {
                Registry.LocalMachine.DeleteSubKey(@"SOFTWARE\GeoMSpoofer\Spoofing", false);
            }
            catch { /* Ignore errors if key doesn't exist */ }

            // Restore original HWID if available
            if (_originalValues.TryGetValue("HardwareId", out string originalHwid))
            {
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Control\SystemInformation"))
                {
                    if (key != null)
                    {
                        // Remove spoofed value
                        key.DeleteValue("ComputerHardwareId", false);
                    }
                }
            }
        }
        #endregion

        #region Hostname Spoofing
        public void SpoofHostname(string newHostname = null)
        {
            // Backup original hostname if not already backed up
            if (!_originalValues.ContainsKey("Hostname"))
            {
                _originalValues["Hostname"] = Environment.MachineName;
                SaveBackupValue("Hostname", _originalValues["Hostname"]);
            }

            // If no hostname is provided, generate a random one
            if (string.IsNullOrEmpty(newHostname))
            {
                newHostname = SystemIdentifierHelper.GenerateRandomHostname();
            }

            // Set computer name in registry
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\ComputerName\ComputerName", true))
            {
                if (key != null)
                {
                    key.SetValue("ComputerName", newHostname, RegistryValueKind.String);
                }
            }

            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\ComputerName\ActiveComputerName", true))
            {
                if (key != null)
                {
                    key.SetValue("ComputerName", newHostname, RegistryValueKind.String);
                }
            }

            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", true))
            {
                if (key != null)
                {
                    key.SetValue("Hostname", newHostname, RegistryValueKind.String);
                    key.SetValue("NV Hostname", newHostname, RegistryValueKind.String);
                }
            }
        }

        public void RestoreHostname()
        {
            // Restore original hostname if available
            if (_originalValues.TryGetValue("Hostname", out string originalHostname))
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\ComputerName\ComputerName", true))
                {
                    if (key != null)
                    {
                        key.SetValue("ComputerName", originalHostname, RegistryValueKind.String);
                    }
                }

                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\ComputerName\ActiveComputerName", true))
                {
                    if (key != null)
                    {
                        key.SetValue("ComputerName", originalHostname, RegistryValueKind.String);
                    }
                }

                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters", true))
                {
                    if (key != null)
                    {
                        key.SetValue("Hostname", originalHostname, RegistryValueKind.String);
                        key.SetValue("NV Hostname", originalHostname, RegistryValueKind.String);
                    }
                }
            }
        }
        #endregion

        #region Machine ID Spoofing
        public void SpoofMachineId(string newMachineId = null)
        {
            // Backup original machine ID if not already backed up
            if (!_originalValues.ContainsKey("MachineId"))
            {
                _originalValues["MachineId"] = SystemIdentifierHelper.GetMachineId();
                SaveBackupValue("MachineId", _originalValues["MachineId"]);
            }

            // If no machine ID is provided, generate a random one
            if (string.IsNullOrEmpty(newMachineId))
            {
                newMachineId = SystemIdentifierHelper.GenerateRandomMachineId();
            }

            // Set spoofed Machine ID in registry
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\GeoMSpoofer\Spoofing"))
            {
                if (key != null)
                {
                    key.SetValue("SpoofedMachineId", newMachineId, RegistryValueKind.String);
                }
            }

            // Modify the real Machine GUID in the registry
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography", true))
            {
                if (key != null)
                {
                    key.SetValue("MachineGuid", newMachineId, RegistryValueKind.String);
                }
            }
        }

        public void RestoreMachineId()
        {
            // Restore original machine ID if available
            if (_originalValues.TryGetValue("MachineId", out string originalMachineId))
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography", true))
                {
                    if (key != null)
                    {
                        key.SetValue("MachineGuid", originalMachineId, RegistryValueKind.String);
                    }
                }
            }

            // Clean up spoofing registry entries
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\GeoMSpoofer\Spoofing", true))
                {
                    if (key != null)
                    {
                        key.DeleteValue("SpoofedMachineId", false);
                    }
                }
            }
            catch { /* Ignore errors if key doesn't exist */ }
        }
        #endregion

        #region Advanced System Spoofing
        /// <summary>
        /// Spooft erweiterte System-Identifikatoren für bessere Anti-Detection
        /// </summary>
        public void SpoofAdvancedSystemIdentifiers()
        {
            LoggingHelper.LogInfo("Starting advanced system identifier spoofing", "ADVANCED");
            
            try
            {
                // Spoof Volume Serial Number
                SpoofVolumeSerial();
                
                // Spoof Product ID
                SpoofProductId();
                
                // Spoof Installation ID
                SpoofInstallationId();
                
                // Spoof Disk Serial
                SpoofDiskSerial();
                
                // Spoof Motherboard Serial
                SpoofMotherboardSerial();
                
                // Spoof BIOS Serial
                SpoofBiosSerial();
                
                LoggingHelper.LogInfo("Advanced system identifier spoofing completed", "ADVANCED");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error in advanced system spoofing", ex, "ADVANCED");
                throw;
            }
        }

        private void SpoofVolumeSerial()
        {
            try
            {
                string originalSerial = AdvancedSystemHelper.GetVolumeSerialNumber();
                if (!_originalValues.ContainsKey("VolumeSerial"))
                {
                    _originalValues["VolumeSerial"] = originalSerial;
                    SaveBackupValue("VolumeSerial", originalSerial);
                }

                string newSerial = AdvancedSystemHelper.GenerateRandomVolumeSerial();
                
                // Volume Serial is stored in registry
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\GeoMSpoofer\Spoofing"))
                {
                    if (key != null)
                    {
                        key.SetValue("SpoofedVolumeSerial", newSerial, RegistryValueKind.String);
                    }
                }
                
                LoggingHelper.LogSpoofing("Applied", "Volume Serial", originalSerial, newSerial);
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing volume serial", ex, "ADVANCED");
            }
        }

        private void SpoofProductId()
        {
            try
            {
                string originalProductId = AdvancedSystemHelper.GetProductId();
                if (!_originalValues.ContainsKey("ProductId"))
                {
                    _originalValues["ProductId"] = originalProductId;
                    SaveBackupValue("ProductId", originalProductId);
                }

                string newProductId = AdvancedSystemHelper.GenerateRandomProductId();
                
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", true))
                {
                    if (key != null)
                    {
                        key.SetValue("ProductId", newProductId, RegistryValueKind.String);
                    }
                }
                
                LoggingHelper.LogSpoofing("Applied", "Product ID", originalProductId, newProductId);
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing product ID", ex, "ADVANCED");
            }
        }

        private void SpoofInstallationId()
        {
            try
            {
                string originalInstallationId = AdvancedSystemHelper.GetInstallationId();
                if (!_originalValues.ContainsKey("InstallationId"))
                {
                    _originalValues["InstallationId"] = originalInstallationId;
                    SaveBackupValue("InstallationId", originalInstallationId);
                }

                string newInstallationId = AdvancedSystemHelper.GenerateRandomInstallationId();
                
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", true))
                {
                    if (key != null)
                    {
                        key.SetValue("InstallationID", newInstallationId, RegistryValueKind.String);
                    }
                }
                
                LoggingHelper.LogSpoofing("Applied", "Installation ID", originalInstallationId, newInstallationId);
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing installation ID", ex, "ADVANCED");
            }
        }

        private void SpoofDiskSerial()
        {
            try
            {
                string originalDiskSerial = AdvancedSystemHelper.GetDiskSerialNumber();
                if (!_originalValues.ContainsKey("DiskSerial"))
                {
                    _originalValues["DiskSerial"] = originalDiskSerial;
                    SaveBackupValue("DiskSerial", originalDiskSerial);
                }

                string newDiskSerial = AdvancedSystemHelper.GenerateRandomDiskSerial();
                
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\GeoMSpoofer\Spoofing"))
                {
                    if (key != null)
                    {
                        key.SetValue("SpoofedDiskSerial", newDiskSerial, RegistryValueKind.String);
                    }
                }
                
                LoggingHelper.LogSpoofing("Applied", "Disk Serial", originalDiskSerial, newDiskSerial);
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing disk serial", ex, "ADVANCED");
            }
        }

        private void SpoofMotherboardSerial()
        {
            try
            {
                string originalMbSerial = AdvancedSystemHelper.GetMotherboardSerial();
                if (!_originalValues.ContainsKey("MotherboardSerial"))
                {
                    _originalValues["MotherboardSerial"] = originalMbSerial;
                    SaveBackupValue("MotherboardSerial", originalMbSerial);
                }

                string newMbSerial = AdvancedSystemHelper.GenerateRandomMotherboardSerial();
                
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\GeoMSpoofer\Spoofing"))
                {
                    if (key != null)
                    {
                        key.SetValue("SpoofedMotherboardSerial", newMbSerial, RegistryValueKind.String);
                    }
                }
                
                LoggingHelper.LogSpoofing("Applied", "Motherboard Serial", originalMbSerial, newMbSerial);
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing motherboard serial", ex, "ADVANCED");
            }
        }

        private void SpoofBiosSerial()
        {
            try
            {
                string originalBiosSerial = AdvancedSystemHelper.GetBiosSerial();
                if (!_originalValues.ContainsKey("BiosSerial"))
                {
                    _originalValues["BiosSerial"] = originalBiosSerial;
                    SaveBackupValue("BiosSerial", originalBiosSerial);
                }

                string newBiosSerial = AdvancedSystemHelper.GenerateRandomBiosSerial();
                
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\GeoMSpoofer\Spoofing"))
                {
                    if (key != null)
                    {
                        key.SetValue("SpoofedBiosSerial", newBiosSerial, RegistryValueKind.String);
                    }
                }
                
                LoggingHelper.LogSpoofing("Applied", "BIOS Serial", originalBiosSerial, newBiosSerial);
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing BIOS serial", ex, "ADVANCED");
            }
        }

        /// <summary>
        /// Stellt alle erweiterten System-Identifikatoren wieder her
        /// </summary>
        public void RestoreAdvancedSystemIdentifiers()
        {
            LoggingHelper.LogInfo("Restoring advanced system identifiers", "ADVANCED");
            
            try
            {
                // Restore Product ID
                if (_originalValues.TryGetValue("ProductId", out string originalProductId))
                {
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                        @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", true))
                    {
                        if (key != null)
                        {
                            key.SetValue("ProductId", originalProductId, RegistryValueKind.String);
                        }
                    }
                }

                // Restore Installation ID
                if (_originalValues.TryGetValue("InstallationId", out string originalInstallationId))
                {
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                        @"SOFTWARE\Microsoft\Windows NT\CurrentVersion", true))
                    {
                        if (key != null)
                        {
                            key.SetValue("InstallationID", originalInstallationId, RegistryValueKind.String);
                        }
                    }
                }
                
                LoggingHelper.LogInfo("Advanced system identifiers restored", "ADVANCED");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error restoring advanced system identifiers", ex, "ADVANCED");
                throw;
            }
        }
        #endregion

        #region Backup/Restore Helpers
        private void SaveBackupValue(string identifier, string value)
        {
            try
            {
                string backupFilePath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeoMSpoofer",
                    BackupFolderPath,
                    $"{identifier}.bak");
                
                File.WriteAllText(backupFilePath, value);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving backup value for {identifier}: {ex.Message}");
            }
        }

        private void LoadBackupValues()
        {
            try
            {
                string backupFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeoMSpoofer",
                    BackupFolderPath);
                
                if (Directory.Exists(backupFolder))
                {
                    foreach (string file in Directory.GetFiles(backupFolder, "*.bak"))
                    {
                        string identifier = Path.GetFileNameWithoutExtension(file);
                        string value = File.ReadAllText(file);
                        
                        if (!string.IsNullOrEmpty(value))
                        {
                            _originalValues[identifier] = value;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading backup values: {ex.Message}");
            }
        }
        #endregion

        #region Profile-Based Spoofing
        /// <summary>
        /// Wendet ein Spoofing-Profil an (mit optionalem graduellem Spoofing)
        /// </summary>
        public async Task ApplyProfileAsync(Models.SpoofingProfile profile)
        {
            if (profile == null)
            {
                throw new ArgumentNullException(nameof(profile));
            }

            LoggingHelper.LogInfo($"Applying profile: {profile.ProfileName}", "PROFILE");

            try
            {
                if (profile.GradualSpoofing)
                {
                    // Graduelles Spoofing - Änderungen werden verzögert angewendet
                    await ApplyGradualSpoofingAsync(profile);
                }
                else
                {
                    // Sofortiges Spoofing
                    ApplyImmediateSpoofing(profile);
                }

                // Update profile last used time
                _profileService.SaveProfile(profile);
                
                LoggingHelper.LogInfo($"Profile applied successfully: {profile.ProfileName}", "PROFILE");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError($"Error applying profile: {profile.ProfileName}", ex, "PROFILE");
                throw;
            }
        }

        private void ApplyImmediateSpoofing(Models.SpoofingProfile profile)
        {
            if (!string.IsNullOrEmpty(profile.MacAddress))
            {
                SpoofMacAddress(profile.MacAddress);
            }

            if (!string.IsNullOrEmpty(profile.IpAddress))
            {
                SpoofIpAddress(profile.IpAddress);
            }

            if (!string.IsNullOrEmpty(profile.HardwareId))
            {
                SpoofHardwareId(profile.HardwareId);
            }

            if (!string.IsNullOrEmpty(profile.Hostname))
            {
                SpoofHostname(profile.Hostname);
            }

            if (!string.IsNullOrEmpty(profile.MachineId))
            {
                SpoofMachineId(profile.MachineId);
            }

            if (profile.UseAdvancedSpoofing)
            {
                SpoofAdvancedSystemIdentifiers();
            }
        }

        private async Task ApplyGradualSpoofingAsync(Models.SpoofingProfile profile)
        {
            LoggingHelper.LogInfo("Starting gradual spoofing", "GRADUAL");

            if (!string.IsNullOrEmpty(profile.MacAddress))
            {
                SpoofMacAddress(profile.MacAddress);
                await Task.Delay(profile.SpoofingDelayMs);
            }

            if (!string.IsNullOrEmpty(profile.IpAddress))
            {
                SpoofIpAddress(profile.IpAddress);
                await Task.Delay(profile.SpoofingDelayMs);
            }

            if (!string.IsNullOrEmpty(profile.HardwareId))
            {
                SpoofHardwareId(profile.HardwareId);
                await Task.Delay(profile.SpoofingDelayMs);
            }

            if (!string.IsNullOrEmpty(profile.Hostname))
            {
                SpoofHostname(profile.Hostname);
                await Task.Delay(profile.SpoofingDelayMs);
            }

            if (!string.IsNullOrEmpty(profile.MachineId))
            {
                SpoofMachineId(profile.MachineId);
                await Task.Delay(profile.SpoofingDelayMs);
            }

            if (profile.UseAdvancedSpoofing)
            {
                SpoofAdvancedSystemIdentifiers();
            }

            // Apply deep system spoofing for maximum anti-detection
            ApplyDeepSystemSpoofing();

            LoggingHelper.LogInfo("Gradual spoofing completed", "GRADUAL");
        }

        /// <summary>
        /// Wendet tiefes System-Spoofing an für maximale Anti-Detection
        /// </summary>
        public void ApplyDeepSystemSpoofing()
        {
            try
            {
                LoggingHelper.LogInfo("Applying deep system spoofing", "DEEP");
                
                // Generate a consistent base identifier for all deep spoofing
                string baseIdentifier = SystemIdentifierHelper.GetHardwareId() + 
                                     SystemIdentifierHelper.GetMachineId() + 
                                     Environment.MachineName;
                
                // Apply deep registry spoofing
                _deepSpoofingService.SpoofDeepRegistryKeys(baseIdentifier);
                
                // Clean event logs and traces
                _deepSpoofingService.CleanEventLogsAndTraces();
                
                LoggingHelper.LogInfo("Deep system spoofing applied successfully", "DEEP");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error applying deep system spoofing", ex, "DEEP");
                // Don't throw - deep spoofing is optional
            }
        }
        #endregion
    }
}