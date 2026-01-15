using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using GeoMSpoofer.Models;
using GeoMSpoofer.Helpers;

namespace GeoMSpoofer.Services
{
    /// <summary>
    /// Service für das Management von Spoofing-Profilen
    /// </summary>
    public class ProfileService
    {
        private readonly string _profilesDirectory;
        private readonly string _profilesFilePath;

        public ProfileService()
        {
            _profilesDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GeoMSpoofer",
                "Profiles");
            
            _profilesFilePath = Path.Combine(_profilesDirectory, "profiles.json");

            // Ensure directory exists
            if (!Directory.Exists(_profilesDirectory))
            {
                Directory.CreateDirectory(_profilesDirectory);
            }

            LoggingHelper.LogInfo("ProfileService initialized", "PROFILE");
        }

        /// <summary>
        /// Speichert ein Profil
        /// </summary>
        public void SaveProfile(SpoofingProfile profile)
        {
            try
            {
                profile.LastUsed = DateTime.Now;
                var profiles = LoadAllProfiles();
                
                // Remove existing profile with same name
                profiles.RemoveAll(p => p.ProfileName == profile.ProfileName);
                
                // Add updated profile
                profiles.Add(profile);
                
                // Save to file
                var options = new JsonSerializerOptions { WriteIndented = true };
                string json = JsonSerializer.Serialize(profiles, options);
                File.WriteAllText(_profilesFilePath, json);
                
                LoggingHelper.LogInfo($"Profile saved: {profile.ProfileName}", "PROFILE");
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError($"Error saving profile: {profile.ProfileName}", ex, "PROFILE");
                throw;
            }
        }

        /// <summary>
        /// Lädt ein Profil nach Namen
        /// </summary>
        public SpoofingProfile LoadProfile(string profileName)
        {
            try
            {
                var profiles = LoadAllProfiles();
                var profile = profiles.FirstOrDefault(p => p.ProfileName == profileName);
                
                if (profile != null)
                {
                    LoggingHelper.LogInfo($"Profile loaded: {profileName}", "PROFILE");
                }
                
                return profile;
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError($"Error loading profile: {profileName}", ex, "PROFILE");
                return null;
            }
        }

        /// <summary>
        /// Lädt alle Profile
        /// </summary>
        public List<SpoofingProfile> LoadAllProfiles()
        {
            try
            {
                if (!File.Exists(_profilesFilePath))
                {
                    return new List<SpoofingProfile>();
                }

                string json = File.ReadAllText(_profilesFilePath);
                var profiles = JsonSerializer.Deserialize<List<SpoofingProfile>>(json);
                
                return profiles ?? new List<SpoofingProfile>();
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError("Error loading all profiles", ex, "PROFILE");
                return new List<SpoofingProfile>();
            }
        }

        /// <summary>
        /// Löscht ein Profil
        /// </summary>
        public bool DeleteProfile(string profileName)
        {
            try
            {
                var profiles = LoadAllProfiles();
                int removed = profiles.RemoveAll(p => p.ProfileName == profileName);
                
                if (removed > 0)
                {
                    var options = new JsonSerializerOptions { WriteIndented = true };
                    string json = JsonSerializer.Serialize(profiles, options);
                    File.WriteAllText(_profilesFilePath, json);
                    
                    LoggingHelper.LogInfo($"Profile deleted: {profileName}", "PROFILE");
                    return true;
                }
                
                return false;
            }
            catch (Exception ex)
            {
                LoggingHelper.LogError($"Error deleting profile: {profileName}", ex, "PROFILE");
                return false;
            }
        }

        /// <summary>
        /// Prüft ob ein Profil existiert
        /// </summary>
        public bool ProfileExists(string profileName)
        {
            var profiles = LoadAllProfiles();
            return profiles.Any(p => p.ProfileName == profileName);
        }
    }
}
