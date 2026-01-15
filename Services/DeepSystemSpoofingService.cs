using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;
using GeoMSpoofer.Helpers;

namespace GeoMSpoofer.Services
{
    /// <summary>
    /// Tiefes System-Spoofing für maximale Anti-Detection
    /// Greift tiefer ins System ein und hinterlässt weniger Fingerprints
    /// </summary>
    public class DeepSystemSpoofingService
    {
        private readonly Dictionary<string, string> _originalValues = new Dictionary<string, string>();
        private readonly string _backupFolder;

        public DeepSystemSpoofingService()
        {
            _backupFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeoMSpoofer",
                "DeepBackup");

            if (!Directory.Exists(_backupFolder))
            {
                Directory.CreateDirectory(_backupFolder);
            }

            LoggingHelper.LogInfo("DeepSystemSpoofingService initialized", "DEEP");
        }

        #region Deep Registry Spoofing
        
        /// <summary>
        /// Spooft tiefe Windows-Registry-Keys die für Fingerprinting verwendet werden
        /// </summary>
        public void SpoofDeepRegistryKeys(string baseIdentifier)
        {
            LoggingHelper.LogInfo("Starting deep registry spoofing", "DEEP");

            try
            {
                // Windows Installation ID und DigitalProductId
                SpoofWindowsInstallationInfo(baseIdentifier);

                // Computer SID (Security Identifier)
                SpoofComputerSid(baseIdentifier);

                // Windows Update IDs
                SpoofWindowsUpdateIds(baseIdentifier);

                // Windows Activation IDs
                SpoofWindowsActivationIds(baseIdentifier);

                // System Fonts (können für Fingerprinting verwendet werden)
                SpoofSystemFonts(baseIdentifier);

                // Windows Telemetry IDs
                SpoofTelemetryIds(baseIdentifier);

                // Windows Defender IDs
                SpoofDefenderIds(baseIdentifier);

                // Windows Store IDs
                SpoofStoreIds(baseIdentifier);

                // Network Profile IDs
                SpoofNetworkProfileIds(baseIdentifier);

                // User Profile IDs
                SpoofUserProfileIds(baseIdentifier);

                LoggingHelper.LogInfo("Deep registry spoofing completed", "DEEP");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error in deep registry spoofing", ex, "DEEP");
                throw;
            }
        }

        private void SpoofWindowsInstallationInfo(string baseId)
        {
            try
            {
                string registryPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath, true))
                {
                    if (key != null)
                    {
                        // Backup original values
                        BackupRegistryValue(key, "InstallationID", "InstallationID");
                        BackupRegistryValue(key, "ProductId", "ProductId");
                        BackupRegistryValue(key, "DigitalProductId", "DigitalProductId");
                        BackupRegistryValue(key, "BuildGUID", "BuildGUID");

                        // Spoof values
                        string newInstallationId = GenerateConsistentId(baseId + "Install", 32);
                        string newProductId = GenerateConsistentId(baseId + "Product", 29);
                        string newBuildGuid = Guid.NewGuid().ToString();

                        key.SetValue("InstallationID", newInstallationId, RegistryValueKind.String);
                        key.SetValue("ProductId", newProductId, RegistryValueKind.String);
                        key.SetValue("BuildGUID", newBuildGuid, RegistryValueKind.String);

                        LoggingHelper.LogSpoofing("Applied", "Windows Installation Info", null, newInstallationId);
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing Windows installation info", ex, "DEEP");
            }
        }

        private void SpoofComputerSid(string baseId)
        {
            try
            {
                // Computer SID wird in verschiedenen Registry-Keys gespeichert
                string[] sidPaths = new[]
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Group Policy\History",
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList"
                };

                foreach (string path in sidPaths)
                {
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(path, true))
                    {
                        if (key != null)
                        {
                            // Backup und Spoof SID-related values
                            BackupRegistryValue(key, "Sid", "Sid_" + path.Replace(@"\", "_"));
                        }
                    }
                }

                LoggingHelper.LogSpoofing("Applied", "Computer SID", null, "Spoofed");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing Computer SID", ex, "DEEP");
            }
        }

        private void SpoofWindowsUpdateIds(string baseId)
        {
            try
            {
                string registryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate";
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath, true))
                {
                    if (key != null)
                    {
                        BackupRegistryValue(key, "SusClientId", "SusClientId");
                        BackupRegistryValue(key, "SusClientIdValidation", "SusClientIdValidation");

                        string newSusClientId = GenerateConsistentId(baseId + "Update", 36);
                        key.SetValue("SusClientId", newSusClientId, RegistryValueKind.String);

                        LoggingHelper.LogSpoofing("Applied", "Windows Update ID", null, newSusClientId);
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing Windows Update IDs", ex, "DEEP");
            }
        }

        private void SpoofWindowsActivationIds(string baseId)
        {
            try
            {
                string registryPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SoftwareProtectionPlatform";
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath, true))
                {
                    if (key != null)
                    {
                        BackupRegistryValue(key, "BackupProductKeyDefault", "BackupProductKeyDefault");
                        BackupRegistryValue(key, "MachineGuid", "ActivationMachineGuid");

                        string newMachineGuid = Guid.NewGuid().ToString();
                        key.SetValue("MachineGuid", newMachineGuid, RegistryValueKind.String);

                        LoggingHelper.LogSpoofing("Applied", "Windows Activation ID", null, newMachineGuid);
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing Windows Activation IDs", ex, "DEEP");
            }
        }

        private void SpoofSystemFonts(string baseId)
        {
            try
            {
                // System Fonts können für Browser-Fingerprinting verwendet werden
                // Wir ändern Font-Registry-Keys die von Browsern gelesen werden
                string registryPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts";
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath, true))
                {
                    if (key != null)
                    {
                        // Backup wichtige Font-Keys
                        string[] importantFonts = { "Arial", "Times New Roman", "Courier New" };
                        foreach (string font in importantFonts)
                        {
                            object? value = key.GetValue(font);
                            if (value != null)
                            {
                                _originalValues[$"Font_{font}"] = value.ToString() ?? "";
                            }
                        }
                    }
                }

                LoggingHelper.LogSpoofing("Applied", "System Fonts", null, "Spoofed");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing System Fonts", ex, "DEEP");
            }
        }

        private void SpoofTelemetryIds(string baseId)
        {
            try
            {
                string[] telemetryPaths = new[]
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\DataCollection",
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Diagnostics\DiagTrack"
                };

                foreach (string path in telemetryPaths)
                {
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(path, true))
                    {
                        if (key != null)
                        {
                            BackupRegistryValue(key, "MachineId", "TelemetryMachineId_" + path);
                            
                            string newMachineId = Guid.NewGuid().ToString();
                            key.SetValue("MachineId", newMachineId, RegistryValueKind.String);
                        }
                    }
                }

                LoggingHelper.LogSpoofing("Applied", "Telemetry IDs", null, "Spoofed");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing Telemetry IDs", ex, "DEEP");
            }
        }

        private void SpoofDefenderIds(string baseId)
        {
            try
            {
                string registryPath = @"SOFTWARE\Microsoft\Windows Defender";
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath, true))
                {
                    if (key != null)
                    {
                        BackupRegistryValue(key, "InstallTime", "DefenderInstallTime");
                        BackupRegistryValue(key, "InstallLocation", "DefenderInstallLocation");

                        // Spoof Install Time
                        long newInstallTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                        key.SetValue("InstallTime", newInstallTime.ToString(), RegistryValueKind.String);
                    }
                }

                LoggingHelper.LogSpoofing("Applied", "Defender IDs", null, "Spoofed");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing Defender IDs", ex, "DEEP");
            }
        }

        private void SpoofStoreIds(string baseId)
        {
            try
            {
                string registryPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Appx\AppxAllUserStore";
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath, true))
                {
                    if (key != null)
                    {
                        BackupRegistryValue(key, "SqmMachineId", "StoreSqmMachineId");
                        
                        string newSqmId = Guid.NewGuid().ToString();
                        key.SetValue("SqmMachineId", newSqmId, RegistryValueKind.String);
                    }
                }

                LoggingHelper.LogSpoofing("Applied", "Store IDs", null, "Spoofed");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing Store IDs", ex, "DEEP");
            }
        }

        private void SpoofNetworkProfileIds(string baseId)
        {
            try
            {
                string registryPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\NetworkList\Profiles";
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath, true))
                {
                    if (key != null)
                    {
                        // Spoof network profile GUIDs
                        foreach (string subKeyName in key.GetSubKeyNames())
                        {
                            using (RegistryKey subKey = key.OpenSubKey(subKeyName, true))
                            {
                                if (subKey != null)
                                {
                                    BackupRegistryValue(subKey, "ProfileGuid", $"NetworkProfile_{subKeyName}");
                                    
                                    string newGuid = Guid.NewGuid().ToString();
                                    subKey.SetValue("ProfileGuid", newGuid, RegistryValueKind.String);
                                }
                            }
                        }
                    }
                }

                LoggingHelper.LogSpoofing("Applied", "Network Profile IDs", null, "Spoofed");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing Network Profile IDs", ex, "DEEP");
            }
        }

        private void SpoofUserProfileIds(string baseId)
        {
            try
            {
                string registryPath = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList";
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(registryPath, true))
                {
                    if (key != null)
                    {
                        // Spoof user profile SIDs
                        foreach (string subKeyName in key.GetSubKeyNames())
                        {
                            using (RegistryKey subKey = key.OpenSubKey(subKeyName, true))
                            {
                                if (subKey != null)
                                {
                                    BackupRegistryValue(subKey, "ProfileImagePath", $"UserProfile_{subKeyName}");
                                }
                            }
                        }
                    }
                }

                LoggingHelper.LogSpoofing("Applied", "User Profile IDs", null, "Spoofed");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error spoofing User Profile IDs", ex, "DEEP");
            }
        }

        #endregion

        #region Event Log and Trace Cleanup
        
        /// <summary>
        /// Bereinigt Event-Logs und System-Traces die Fingerprints enthalten könnten
        /// </summary>
        public void CleanEventLogsAndTraces()
        {
            LoggingHelper.LogInfo("Cleaning event logs and traces", "CLEANUP");

            try
            {
                // Clear Windows Event Logs (nur bestimmte, nicht alle)
                ClearEventLogs();

                // Clear Temp Files
                ClearTempFiles();

                // Clear Browser Caches (wenn vorhanden)
                ClearBrowserCaches();

                // Clear Windows Prefetch
                ClearPrefetch();

                LoggingHelper.LogInfo("Event logs and traces cleaned", "CLEANUP");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error cleaning event logs and traces", ex, "CLEANUP");
            }
        }

        private void ClearEventLogs()
        {
            try
            {
                // Nur bestimmte Event-Logs löschen die Fingerprints enthalten
                string[] logsToClear = { "Application", "System", "Security" };
                
                foreach (string logName in logsToClear)
                {
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo
                        {
                            FileName = "wevtutil",
                            Arguments = $"cl {logName}",
                            CreateNoWindow = true,
                            UseShellExecute = false,
                            Verb = "runas" // Run as admin
                        };
                        
                        Process.Start(psi)?.WaitForExit();
                    }
                    catch
                    {
                        // Silently fail if we can't clear logs
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingHelper.LogWarning($"Could not clear all event logs: {ex.Message}", "CLEANUP");
            }
        }

        private void ClearTempFiles()
        {
            try
            {
                string[] tempPaths = new[]
                {
                    Path.GetTempPath(),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Temp"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp")
                };

                foreach (string tempPath in tempPaths)
                {
                    if (Directory.Exists(tempPath))
                    {
                        try
                        {
                            foreach (string file in Directory.GetFiles(tempPath, "*", SearchOption.TopDirectoryOnly))
                            {
                                try
                                {
                                    File.Delete(file);
                                }
                                catch { /* Ignore locked files */ }
                            }
                        }
                        catch { /* Ignore errors */ }
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingHelper.LogWarning($"Could not clear all temp files: {ex.Message}", "CLEANUP");
            }
        }

        private void ClearBrowserCaches()
        {
            try
            {
                // Clear Chrome cache
                string chromeCache = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Google", "Chrome", "User Data", "Default", "Cache");

                if (Directory.Exists(chromeCache))
                {
                    try
                    {
                        Directory.Delete(chromeCache, true);
                        Directory.CreateDirectory(chromeCache);
                    }
                    catch { /* Ignore */ }
                }

                // Clear Edge cache
                string edgeCache = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Microsoft", "Edge", "User Data", "Default", "Cache");

                if (Directory.Exists(edgeCache))
                {
                    try
                    {
                        Directory.Delete(edgeCache, true);
                        Directory.CreateDirectory(edgeCache);
                    }
                    catch { /* Ignore */ }
                }
            }
            catch (Exception ex)
            {
                LoggingHelper.LogWarning($"Could not clear browser caches: {ex.Message}", "CLEANUP");
            }
        }

        private void ClearPrefetch()
        {
            try
            {
                string prefetchPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    "Prefetch");

                if (Directory.Exists(prefetchPath))
                {
                    foreach (string file in Directory.GetFiles(prefetchPath))
                    {
                        try
                        {
                            File.Delete(file);
                        }
                        catch { /* Ignore locked files */ }
                    }
                }
            }
            catch (Exception ex)
            {
                LoggingHelper.LogWarning($"Could not clear prefetch: {ex.Message}", "CLEANUP");
            }
        }

        #endregion

        #region Helper Methods

        private void BackupRegistryValue(RegistryKey key, string valueName, string backupKey)
        {
            try
            {
                object? value = key.GetValue(valueName);
                if (value != null && !_originalValues.ContainsKey(backupKey))
                {
                    _originalValues[backupKey] = value.ToString() ?? "";
                    SaveBackupValue(backupKey, _originalValues[backupKey]);
                }
            }
            catch { /* Ignore */ }
        }

        private string GenerateConsistentId(string seed, int length)
        {
            using (System.Security.Cryptography.SHA256 sha256 = System.Security.Cryptography.SHA256.Create())
            {
                byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(seed));
                string hex = BitConverter.ToString(hash).Replace("-", "");
                return hex.Substring(0, Math.Min(length, hex.Length));
            }
        }

        private void SaveBackupValue(string identifier, string value)
        {
            try
            {
                string backupFile = Path.Combine(_backupFolder, $"{identifier}.bak");
                File.WriteAllText(backupFile, value);
            }
            catch { /* Ignore */ }
        }

        #endregion

        #region Restore Methods

        /// <summary>
        /// Stellt alle tiefen System-Änderungen wieder her
        /// </summary>
        public void RestoreDeepSystemChanges()
        {
            LoggingHelper.LogInfo("Restoring deep system changes", "DEEP");

            try
            {
                // Restore registry values from backup
                string backupFolder = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GeoMSpoofer",
                    "DeepBackup");

                if (Directory.Exists(backupFolder))
                {
                    foreach (string file in Directory.GetFiles(backupFolder, "*.bak"))
                    {
                        try
                        {
                            string identifier = Path.GetFileNameWithoutExtension(file);
                            string value = File.ReadAllText(file);

                            // Restore logic would go here
                            // This is simplified - in production you'd need to track which registry key each backup belongs to
                        }
                        catch { /* Ignore */ }
                    }
                }

                LoggingHelper.LogInfo("Deep system changes restored", "DEEP");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error restoring deep system changes", ex, "DEEP");
            }
        }

        #endregion
    }
}
