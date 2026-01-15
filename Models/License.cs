using System;

namespace GeoMSpoofer.Models
{
    public class License
    {
        public string LicenseId { get; set; }
        public string UserId { get; set; }
        public string LicenseKey { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime ExpirationDate { get; set; }
        public bool IsUsed { get; set; }
        public bool IsValid { get; set; }

        // Neue Properties basierend auf deinem Firestore Screenshot:
        public string Status { get; set; }
        public string UsedBy { get; set; }
        public DateTime UsedAt { get; set; }
        public string GeneratedBy { get; set; }

        public License()
        {
            // Default constructor
        }

        public License(string licenseId, string userId, string licenseKey, DateTime expirationDate, bool isUsed = false)
        {
            LicenseId = licenseId;
            UserId = userId;
            LicenseKey = licenseKey;
            CreatedAt = DateTime.Now;
            ExpirationDate = expirationDate;
            IsUsed = isUsed;
            IsValid = true;
        }

        public bool IsExpired => DateTime.Now > ExpirationDate;

        // Neue Validierungslogik basierend auf deinem Firestore-Format:
        public bool IsValidLicense => Status == "used" && !IsExpired && IsUsed;
    }
}