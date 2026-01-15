using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace GeoMSpoofer.Helpers
{
    public static class NetworkHelper
    {
        #region Get Network Information
        public static string GetMacAddress()
        {
            try
            {
                // Get all network interfaces
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                
                // Filter to physical adapters that are up
                var physicalNic = nics.FirstOrDefault(
                    nic => nic.OperationalStatus == OperationalStatus.Up &&
                    nic.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                    !nic.Description.ToLower().Contains("virtual") &&
                    !nic.Description.ToLower().Contains("pseudo"));
                
                if (physicalNic != null)
                {
                    // Get the physical address (MAC)
                    byte[] bytes = physicalNic.GetPhysicalAddress().GetAddressBytes();
                    return BitConverter.ToString(bytes);
                }
                
                return "No physical network adapter found";
            }
            catch (Exception ex)
            {
                return $"Error retrieving MAC address: {ex.Message}";
            }
        }

        public static string GetIpAddress()
        {
            try
            {
                // Get host entry by name
                string hostName = Dns.GetHostName();
                IPHostEntry hostEntry = Dns.GetHostEntry(hostName);
                
                // Find the first IPv4 address
                foreach (IPAddress ip in hostEntry.AddressList)
                {
                    if (ip.AddressFamily == AddressFamily.InterNetwork) // IPv4
                    {
                        return ip.ToString();
                    }
                }
                
                return "No IPv4 address found";
            }
            catch (Exception ex)
            {
                return $"Error retrieving IP address: {ex.Message}";
            }
        }

        public static string GetNetworkName()
        {
            try
            {
                // Get all network interfaces
                NetworkInterface[] nics = NetworkInterface.GetAllNetworkInterfaces();
                
                // Find the first connected interface
                var activeNic = nics.FirstOrDefault(
                    nic => nic.OperationalStatus == OperationalStatus.Up &&
                    nic.NetworkInterfaceType != NetworkInterfaceType.Loopback);
                
                if (activeNic != null)
                {
                    return activeNic.Name;
                }
                
                return "No active network found";
            }
            catch (Exception ex)
            {
                return $"Error retrieving network name: {ex.Message}";
            }
        }
        #endregion

        #region Generate Random Network Identifiers
        /// <summary>
        /// Generates a realistic MAC address using real OUI (Organizationally Unique Identifier)
        /// from common hardware manufacturers. This makes the MAC address less detectable.
        /// </summary>
        public static string GenerateRandomMacAddress()
        {
            Random random = new Random();
            
            // Real OUI prefixes from common manufacturers (first 3 bytes)
            // This makes MAC addresses look more legitimate
            string[][] realOuis = new string[][]
            {
                // Intel Corporation
                new string[] { "00", "1B", "21" },
                new string[] { "00", "1E", "67" },
                new string[] { "00", "1F", "3C" },
                new string[] { "00", "21", "70" },
                new string[] { "00", "23", "24" },
                // Realtek Semiconductor
                new string[] { "00", "E0", "4C" },
                new string[] { "00", "E0", "4D" },
                new string[] { "00", "E0", "4E" },
                // Broadcom Corporation
                new string[] { "00", "10", "18" },
                new string[] { "00", "10", "19" },
                // Qualcomm
                new string[] { "00", "A0", "C6" },
                new string[] { "00", "A0", "C9" },
                // TP-Link
                new string[] { "00", "27", "19" },
                new string[] { "00", "27", "22" },
                // ASUS
                new string[] { "00", "1D", "60" },
                new string[] { "00", "1E", "8C" },
                // Dell
                new string[] { "00", "14", "22" },
                new string[] { "00", "21", "70" },
                // HP
                new string[] { "00", "1E", "0B" },
                new string[] { "00", "1F", "29" },
                // Microsoft (for virtual adapters)
                new string[] { "00", "15", "5D" },
                // Apple (common in many devices)
                new string[] { "00", "1E", "C2" },
                new string[] { "00", "23", "DF" }
            };
            
            // Select random OUI
            string[] selectedOui = realOuis[random.Next(realOuis.Length)];
            
            // Generate last 3 bytes randomly
            byte[] lastBytes = new byte[3];
            random.NextBytes(lastBytes);
            
            // Ensure unicast (bit 0 of first byte is 0)
            // For locally administered, we can set bit 1, but using real OUI is better
            // So we keep it as global (bit 1 = 0) for maximum realism
            
            return $"{selectedOui[0]}-{selectedOui[1]}-{selectedOui[2]}-{BitConverter.ToString(lastBytes)}";
        }
        
        /// <summary>
        /// Generates a MAC address with locally administered bit set (for custom adapters)
        /// </summary>
        public static string GenerateLocallyAdministeredMacAddress()
        {
            Random random = new Random();
            byte[] macBytes = new byte[6];
            random.NextBytes(macBytes);
            
            // Set locally administered bit (bit 1 of first byte = 1)
            // and ensure unicast (bit 0 = 0)
            macBytes[0] = (byte)(macBytes[0] & 0xFE | 0x02);
            
            return BitConverter.ToString(macBytes);
        }

        public static string GenerateRandomIpAddress()
        {
            Random random = new Random();
            
            // Generate random IPs in common private ranges
            int type = random.Next(3);
            
            // Class A private: 10.0.0.0 to 10.255.255.255
            if (type == 0)
            {
                return $"10.{random.Next(256)}.{random.Next(256)}.{random.Next(1, 255)}";
            }
            // Class B private: 172.16.0.0 to 172.31.255.255
            else if (type == 1)
            {
                return $"172.{random.Next(16, 32)}.{random.Next(256)}.{random.Next(1, 255)}";
            }
            // Class C private: 192.168.0.0 to 192.168.255.255
            else
            {
                return $"192.168.{random.Next(256)}.{random.Next(1, 255)}";
            }
        }
        #endregion
    }
}