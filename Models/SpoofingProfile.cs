using System;
using System.Collections.Generic;

namespace GeoMSpoofer.Models
{
    /// <summary>
    /// Spoofing-Profil für verschiedene Konfigurationen
    /// </summary>
    public class SpoofingProfile
    {
        public string ProfileName { get; set; } = string.Empty;
        public string? MacAddress { get; set; }
        public string? IpAddress { get; set; }
        public string? HardwareId { get; set; }
        public string? Hostname { get; set; }
        public string? MachineId { get; set; }
        public bool UseAdvancedSpoofing { get; set; }
        public bool GradualSpoofing { get; set; }
        public int SpoofingDelayMs { get; set; } = 500;
        public DateTime CreatedAt { get; set; }
        public DateTime LastUsed { get; set; }

        public SpoofingProfile()
        {
            CreatedAt = DateTime.Now;
            LastUsed = DateTime.Now;
        }

        /// <summary>
        /// Erstellt ein Standard-Profil mit zufälligen Werten
        /// </summary>
        public static SpoofingProfile CreateDefaultProfile(string profileName = "Default")
        {
            return new SpoofingProfile
            {
                ProfileName = profileName,
                MacAddress = null, // Wird beim Spoofing generiert
                IpAddress = null,
                HardwareId = null,
                Hostname = null,
                MachineId = null,
                UseAdvancedSpoofing = true,
                GradualSpoofing = true,
                SpoofingDelayMs = 500
            };
        }
    }
}
