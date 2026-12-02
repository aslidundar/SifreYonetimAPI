namespace SifreYonetimAPI.Models;

public class CredentialHistory
{
    public int CredentialHistoryId { get; set; }

    public int CredentialId { get; set; }
    public Credential? Credential { get; set; }

    public string EncryptedValue { get; set; } = string.Empty;

    public int ChangedByUserId { get; set; }

    public DateTime ChangedAt { get; set; } = DateTime.Now;
}