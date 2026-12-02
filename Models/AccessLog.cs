namespace SifreYonetimAPI.Models;

public class AccessLog
{
    public int LogId { get; set; }

    public int? UserId { get; set; }
    public User? User { get; set; }

    // Şifre işlemlerinde kullanılıyor
    public int? CredentialId { get; set; }
    public Credential? Credential { get; set; }

    // Firma işlemleri için
    public string EntityType { get; set; } = string.Empty;
    public int? EntityId { get; set; }

    // İşlem bilgisi
    public string ActionType { get; set; } = string.Empty;

    public string Reason { get; set; } = string.Empty;

    public DateTime ActionAt { get; set; } = DateTime.Now;
}