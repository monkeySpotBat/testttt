using System;
using System.Management;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace GeoMSpoofer.Helpers
{
    public static class SystemIdentifierHelper
    {
        #region Get System Information
        public static string GetCpuInfo()
        {
            try
            {
                string cpuInfo = string.Empty;
                
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        cpuInfo = obj["Name"].ToString().Trim();
                        break; // Just get the first CPU
                    }
                }
                
                return cpuInfo;
            }
            catch (Exception ex)
            {
                return $"Error retrieving CPU info: {ex.Message}";
            }
        }

        public static string GetRamInfo()
        {
            try
            {
                long totalRamBytes = 0;
                
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PhysicalMemory"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        totalRamBytes += Convert.ToInt64(obj["Capacity"]);
                    }
                }
                
                // Convert to GB
                double totalRamGB = Math.Round(totalRamBytes / (1024.0 * 1024.0 * 1024.0), 2);
                return $"{totalRamGB} GB";
            }
            catch (Exception ex)
            {
                return $"Error retrieving RAM info: {ex.Message}";
            }
        }

        public static string GetHardwareId()
        {
            try
            {
                // Check if we're in spoofed mode first
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\GeoMSpoofer\Spoofing"))
                {
                    if (key != null)
                    {
                        object spoofedValue = key.GetValue("SpoofedHWID");
                        if (spoofedValue != null)
                        {
                            return spoofedValue.ToString();
                        }
                    }
                }
                
                // Generate a hardware ID based on system components
                StringBuilder sb = new StringBuilder();
                
                // Add CPU info
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT ProcessorId FROM Win32_Processor"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        sb.Append(obj["ProcessorId"].ToString());
                        break;
                    }
                }
                
                // Add BIOS serial
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BIOS"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        sb.Append(obj["SerialNumber"].ToString());
                        break;
                    }
                }
                
                // Add motherboard serial
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT SerialNumber FROM Win32_BaseBoard"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        sb.Append(obj["SerialNumber"].ToString());
                        break;
                    }
                }
                
                // Hash the combined string for a consistent HWID
                using (SHA256 sha256 = SHA256.Create())
                {
                    byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                    return BitConverter.ToString(hashBytes).Replace("-", "").Substring(0, 24);
                }
            }
            catch (Exception ex)
            {
                return $"Error retrieving Hardware ID: {ex.Message}";
            }
        }

        public static string GetMachineId()
        {
            try
            {
                // Check if we're in spoofed mode first
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\GeoMSpoofer\Spoofing"))
                {
                    if (key != null)
                    {
                        object spoofedValue = key.GetValue("SpoofedMachineId");
                        if (spoofedValue != null)
                        {
                            return spoofedValue.ToString();
                        }
                    }
                }
                
                // Try to get the MachineGuid from the registry
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                {
                    if (key != null)
                    {
                        object machineGuid = key.GetValue("MachineGuid");
                        if (machineGuid != null)
                        {
                            return machineGuid.ToString();
                        }
                    }
                }
                
                // Fallback to a generated ID
                return GenerateRandomMachineId();
            }
            catch (Exception ex)
            {
                return $"Error retrieving Machine ID: {ex.Message}";
            }
        }
        #endregion

        #region Generate Random Identifiers
        public static string GenerateRandomHardwareId()
        {
            Random random = new Random();
            byte[] buffer = new byte[12];
            random.NextBytes(buffer);
            return BitConverter.ToString(buffer).Replace("-", "");
        }

        public static string GenerateRandomHostname()
        {
            // Generate random hostname like DESKTOP-XXXXXX
            Random random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            char[] suffix = new char[6];
            
            for (int i = 0; i < suffix.Length; i++)
            {
                suffix[i] = chars[random.Next(chars.Length)];
            }
            
            return $"DESKTOP-{new string(suffix)}";
        }

        public static string GenerateRandomMachineId()
        {
            // Generate a random GUID
            return Guid.NewGuid().ToString();
        }
        #endregion
    }
}