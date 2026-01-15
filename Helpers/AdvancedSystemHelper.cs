using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace GeoMSpoofer.Helpers
{
    /// <summary>
    /// Erweiterte System-Identifikatoren für besseres Spoofing
    /// </summary>
    public static class AdvancedSystemHelper
    {
        #region Get Advanced System Identifiers
        
        /// <summary>
        /// Ruft die Volume Serial Number der C: Partition ab
        /// </summary>
        public static string GetVolumeSerialNumber()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT VolumeSerialNumber FROM Win32_LogicalDisk WHERE DeviceID='C:'"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        return obj["VolumeSerialNumber"]?.ToString() ?? "Unknown";
                    }
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
            return "Unknown";
        }

        /// <summary>
        /// Ruft die Disk Serial Number ab
        /// </summary>
        public static string GetDiskSerialNumber()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT SerialNumber FROM Win32_DiskDrive WHERE Index=0"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        return obj["SerialNumber"]?.ToString().Trim() ?? "Unknown";
                    }
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
            return "Unknown";
        }

        /// <summary>
        /// Ruft die Windows Product ID ab
        /// </summary>
        public static string GetProductId()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        return key.GetValue("ProductId")?.ToString() ?? "Unknown";
                    }
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
            return "Unknown";
        }

        /// <summary>
        /// Ruft die Installation ID ab
        /// </summary>
        public static string GetInstallationId()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        return key.GetValue("InstallationID")?.ToString() ?? "Unknown";
                    }
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
            return "Unknown";
        }

        /// <summary>
        /// Ruft die DigitalProductId ab (verschlüsselte Product ID)
        /// </summary>
        public static string GetDigitalProductId()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        byte[] digitalProductId = (byte[])key.GetValue("DigitalProductId");
                        if (digitalProductId != null)
                        {
                            return Convert.ToBase64String(digitalProductId);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
            return "Unknown";
        }

        /// <summary>
        /// Ruft die Computer SID ab
        /// </summary>
        public static string GetComputerSid()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Group Policy\History"))
                {
                    if (key != null)
                    {
                        // Alternative: Use WMI
                        using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                            "SELECT SID FROM Win32_UserAccount WHERE Name='SYSTEM'"))
                        {
                            foreach (ManagementObject obj in searcher.Get())
                            {
                                string sid = obj["SID"]?.ToString();
                                if (!string.IsNullOrEmpty(sid))
                                {
                                    // Extract computer SID (remove last part)
                                    string[] parts = sid.Split('-');
                                    if (parts.Length > 1)
                                    {
                                        return string.Join("-", parts.Take(parts.Length - 1));
                                    }
                                    return sid;
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
            return "Unknown";
        }

        /// <summary>
        /// Ruft die Motherboard Serial Number ab
        /// </summary>
        public static string GetMotherboardSerial()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT SerialNumber FROM Win32_BaseBoard"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        return obj["SerialNumber"]?.ToString().Trim() ?? "Unknown";
                    }
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
            return "Unknown";
        }

        /// <summary>
        /// Ruft die BIOS Serial Number ab
        /// </summary>
        public static string GetBiosSerial()
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(
                    "SELECT SerialNumber FROM Win32_BIOS"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        return obj["SerialNumber"]?.ToString().Trim() ?? "Unknown";
                    }
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
            return "Unknown";
        }

        /// <summary>
        /// Erstellt einen erweiterten System-Fingerprint
        /// </summary>
        public static string GetAdvancedFingerprint()
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                
                sb.Append(GetVolumeSerialNumber());
                sb.Append(GetDiskSerialNumber());
                sb.Append(GetProductId());
                sb.Append(GetMotherboardSerial());
                sb.Append(GetBiosSerial());
                sb.Append(Environment.MachineName);
                
                using (SHA256 sha256 = SHA256.Create())
                {
                    byte[] hashBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(sb.ToString()));
                    return BitConverter.ToString(hashBytes).Replace("-", "").Substring(0, 32);
                }
            }
            catch (Exception ex)
            {
                return $"Error: {ex.Message}";
            }
        }
        #endregion

        #region Generate Random Advanced Identifiers
        
        /// <summary>
        /// Generiert eine realistische Volume Serial Number (Hex-Format)
        /// </summary>
        public static string GenerateRandomVolumeSerial()
        {
            Random random = new Random();
            return random.Next(0x1000, 0xFFFF).ToString("X4");
        }

        /// <summary>
        /// Generiert eine realistische Disk Serial Number
        /// </summary>
        public static string GenerateRandomDiskSerial()
        {
            Random random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            char[] serial = new char[20];
            
            for (int i = 0; i < serial.Length; i++)
            {
                serial[i] = chars[random.Next(chars.Length)];
            }
            
            return new string(serial);
        }

        /// <summary>
        /// Generiert eine realistische Product ID (Format: XXXXX-XXXXX-XXXXX-XXXXX-XXXXX)
        /// </summary>
        public static string GenerateRandomProductId()
        {
            Random random = new Random();
            return $"{random.Next(10000, 99999)}-{random.Next(10000, 99999)}-{random.Next(10000, 99999)}-{random.Next(10000, 99999)}-{random.Next(10000, 99999)}";
        }

        /// <summary>
        /// Generiert eine realistische Installation ID
        /// </summary>
        public static string GenerateRandomInstallationId()
        {
            Random random = new Random();
            const string chars = "0123456789ABCDEF";
            char[] id = new char[32];
            
            for (int i = 0; i < id.Length; i++)
            {
                id[i] = chars[random.Next(chars.Length)];
            }
            
            return new string(id);
        }

        /// <summary>
        /// Generiert eine realistische Motherboard Serial Number
        /// </summary>
        public static string GenerateRandomMotherboardSerial()
        {
            Random random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            char[] serial = new char[12];
            
            for (int i = 0; i < serial.Length; i++)
            {
                serial[i] = chars[random.Next(chars.Length)];
            }
            
            return new string(serial);
        }

        /// <summary>
        /// Generiert eine realistische BIOS Serial Number
        /// </summary>
        public static string GenerateRandomBiosSerial()
        {
            Random random = new Random();
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            char[] serial = new char[10];
            
            for (int i = 0; i < serial.Length; i++)
            {
                serial[i] = chars[random.Next(chars.Length)];
            }
            
            return new string(serial);
        }
        #endregion
    }
}
