using System;
using System.Collections.Generic;

namespace SifreYonetimAPI.Models
{
    public class Credential
    {
        public int CredentialId { get; set; }

        public int DeviceId { get; set; }
        public Device? Device { get; set; }

        public string? Username { get; set; }

        // ONEMLI: Sifre asla duz metin tutulmaz, burada sifreli (encrypted) saklanir.
        public string EncryptedValue { get; set; } = string.Empty;

        public DateTime LastChangedAt { get; set; } = DateTime.Now;

        public int? ChangedByUserId { get; set; }
        public User? ChangedByUser { get; set; }

        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<AccessLog> AccessLogs { get; set; } = new List<AccessLog>();
        public ICollection<CredentialSuggestion> Suggestions { get; set; } = new List<CredentialSuggestion>();
    }
}
