using System;

namespace SifreYonetimAPI.Models
{
    // Autofill / oneri ozelligi icin: kullanicinin en cok/en son kullandigi
    // credential kayitlarini tutar, benzer platforma girince onermek icin.
    public class CredentialSuggestion
    {
        public int SuggestionId { get; set; }

        public int UserId { get; set; }
        public User? User { get; set; }

        public int CredentialId { get; set; }
        public Credential? Credential { get; set; }

        public DateTime LastUsedAt { get; set; } = DateTime.Now;
        public int UseCount { get; set; } = 1;
    }
}
