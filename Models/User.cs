using System;

namespace GeoMSpoofer.Models
{
    public class User
    {
        public string UserId { get; set; }
        public string Email { get; set; }
        public string DisplayName { get; set; }
        public string Token { get; set; } // Hinzugefügtes Token-Feld für Firebase-Authentifizierung
        
        public User()
        {
            UserId = string.Empty;
            Email = string.Empty;
            DisplayName = string.Empty;
            Token = string.Empty;
        }
    }
}