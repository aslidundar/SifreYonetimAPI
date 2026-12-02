using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SifreYonetimAPI.Data;
using SifreYonetimAPI.Models;
using SifreYonetimAPI.Services;
using System.Security.Claims;

namespace SifreYonetimAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CredentialsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IEncryptionService _encryption;

        public CredentialsController(AppDbContext context, IEncryptionService encryption)
        {
            _context = context;
            _encryption = encryption;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        private async Task<List<int>?> GetAllowedCompanyIdsOrNull()
        {
            if (User.IsInRole("SuperAdmin"))
                return null;

            var userId = CurrentUserId;
            return await _context.UserCompanyAccess
                .Where(uca => uca.UserId == userId)
                .Select(uca => uca.CompanyId)
                .ToListAsync();
        }

        private async Task<bool> HasAccessToCredential(int credentialId)
        {
            if (User.IsInRole("SuperAdmin")) return true;

            var companyId = await _context.Credentials
                .Where(c => c.CredentialId == credentialId)
                .Select(c => c.Device!.CompanyId)
                .FirstOrDefaultAsync();

            var userId = CurrentUserId;
            return await _context.UserCompanyAccess
                .AnyAsync(uca => uca.UserId == userId && uca.CompanyId == companyId);
        }

        private async Task<bool> HasAccessToDevice(int deviceId)
        {
            if (User.IsInRole("SuperAdmin")) return true;

            var companyId = await _context.Devices
                .Where(d => d.DeviceId == deviceId)
                .Select(d => d.CompanyId)
                .FirstOrDefaultAsync();

            var userId = CurrentUserId;
            return await _context.UserCompanyAccess
                .AnyAsync(uca => uca.UserId == userId && uca.CompanyId == companyId);
        }

        // GET: api/credentials?deviceId=1
        [HttpGet]
        public async Task<ActionResult> GetCredentials([FromQuery] int? deviceId)
        {
            var allowedCompanyIds = await GetAllowedCompanyIdsOrNull();

            var query = _context.Credentials
                .Include(c => c.Device)
                .Where(c => c.IsActive)
                .AsQueryable();

            if (allowedCompanyIds != null)
                query = query.Where(c => allowedCompanyIds.Contains(c.Device!.CompanyId));

            if (deviceId.HasValue)
                query = query.Where(c => c.DeviceId == deviceId.Value);

            var credentials = await query
                .Select(c => new
                {
                    c.CredentialId,
                    c.Username,
                    DeviceName = c.Device!.DeviceName,
                    c.LastChangedAt,
                    c.IsActive
                })
                .ToListAsync();

            return Ok(credentials);
        }

        // GET: api/credentials/5/reveal?userId=1&reason=musteri talebi
        // GET: api/credentials/5/reveal?reason=musteri talebi
        [HttpGet("{id}/reveal")]
        public async Task<ActionResult> RevealCredential(
            int id,
            [FromQuery] string reason = "")
        {
            // Rapor 2.14: parola yalnizca erisim gerekcesi belirtildiginde gosterilir.
            if (string.IsNullOrWhiteSpace(reason))
                return BadRequest(new { message = "Erisim gerekcesi zorunludur." });

            var credential = await _context.Credentials.FindAsync(id);

            if (credential == null || !credential.IsActive)
                return NotFound(new { message = "Kayit bulunamadi." });

            if (!await HasAccessToCredential(id))
                return StatusCode(403, new
                {
                    message = "Bu kayda erisim yetkiniz yok."
                });

            // Giris yapan kullanicinin ID'si JWT token'dan alinir.
            var userId = CurrentUserId;

            string decrypted;

            try
            {
                decrypted = _encryption.Decrypt(credential.EncryptedValue);
            }
            catch
            {
                return StatusCode(500, new
                {
                    message = "Sifre cozulemedi."
                });
            }

            _context.AccessLogs.Add(new AccessLog
            {
                UserId = userId,
                CredentialId = id,
                EntityType = "Credential",
                EntityId = id,
                ActionType = "REVEAL",
                Reason = string.IsNullOrWhiteSpace(reason)
                    ? "Sifre goruntulendi"
                    : reason,
                ActionAt = DateTime.Now
            });

            // Kullanici bu kaydi kullandiysa oneriler icin gecmis kaydi guncellenir.
            var suggestion = await _context.CredentialSuggestions
                .FirstOrDefaultAsync(
                    s => s.UserId == userId &&
                         s.CredentialId == id);

            if (suggestion == null)
            {
                _context.CredentialSuggestions.Add(new CredentialSuggestion
                {
                    UserId = userId,
                    CredentialId = id,
                    LastUsedAt = DateTime.Now,
                    UseCount = 1
                });
            }
            else
            {
                suggestion.LastUsedAt = DateTime.Now;
                suggestion.UseCount += 1;
            }

            await _context.SaveChangesAsync();

            return Ok(new
            {
                credential.CredentialId,
                credential.Username,
                Password = decrypted
            });
        }

        // POST: api/credentials
        // POST: api/credentials
        [HttpPost]
        public async Task<ActionResult> CreateCredential(CreateCredentialDto dto)
        {
            var deviceExists = await _context.Devices
                .AnyAsync(d => d.DeviceId == dto.DeviceId);

            if (!deviceExists)
                return BadRequest(new
                {
                    message = "Gecersiz cihaz."
                });

            if (!await HasAccessToDevice(dto.DeviceId))
                return StatusCode(403, new
                {
                    message = "Bu cihaza sifre ekleme yetkiniz yok."
                });

            // Islemi yapan kullanicinin ID'si JWT'den alinir.
            var userId = CurrentUserId;

            var credential = new Credential
            {
                DeviceId = dto.DeviceId,
                Username = dto.Username,
                EncryptedValue = _encryption.Encrypt(dto.Password),
                LastChangedAt = DateTime.Now,
                ChangedByUserId = userId,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Credentials.Add(credential);

            await _context.SaveChangesAsync();

            _context.AccessLogs.Add(new AccessLog
            {
                UserId = userId,
                CredentialId = credential.CredentialId,
                EntityType = "Credential",
                EntityId = credential.CredentialId,
                ActionType = "CREATE",
                Reason = "Yeni sifre kaydi olusturuldu",
                ActionAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Sifre kaydi olusturuldu.",
                credentialId = credential.CredentialId
            });
        }

        // PUT: api/credentials/5
        // PUT: api/credentials/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCredential(
            int id,
            UpdateCredentialDto dto)
        {
            var credential = await _context.Credentials.FindAsync(id);

            if (credential == null || !credential.IsActive)
                return NotFound(new
                {
                    message = "Kayit bulunamadi."
                });

            if (!await HasAccessToCredential(id))
                return StatusCode(403, new
                {
                    message = "Bu kaydi guncelleme yetkiniz yok."
                });

            // Islemi yapan kullanicinin ID'si JWT'den alinir.
            var userId = CurrentUserId;

            // Mevcut sifrenin gecmisi kaydedilir.
            _context.CredentialHistories.Add(new CredentialHistory
            {
                CredentialId = credential.CredentialId,
                EncryptedValue = credential.EncryptedValue,
                ChangedByUserId = userId,
                ChangedAt = DateTime.Now
            });

            credential.Username = dto.Username ?? credential.Username;
            credential.EncryptedValue = _encryption.Encrypt(dto.NewPassword);
            credential.LastChangedAt = DateTime.Now;
            credential.ChangedByUserId = userId;

            _context.AccessLogs.Add(new AccessLog
            {
                UserId = userId,
                CredentialId = id,
                EntityType = "Credential",
                EntityId = id,
                ActionType = "UPDATE",
                Reason = string.IsNullOrWhiteSpace(dto.Reason)
                    ? "Sifre guncellendi"
                    : dto.Reason,
                ActionAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // GET: api/credentials/suggestions?deviceId=3
        // Verilen cihazla ayni platform turunde, bu kullanicinin daha once kullandigi
        // kayitlari onerir (Mac Keychain benzeri autofill ozelligi).
        [HttpGet("suggestions")]
        public async Task<ActionResult> GetSuggestions([FromQuery] int deviceId)
        {
            var userId = CurrentUserId;

            var platformTypeId = await _context.Devices
                .Where(d => d.DeviceId == deviceId)
                .Select(d => d.PlatformTypeId)
                .FirstOrDefaultAsync();

            if (platformTypeId == 0)
                return BadRequest(new { message = "Gecersiz cihaz." });

            var suggestions = await _context.CredentialSuggestions
                .Include(s => s.Credential)
                    .ThenInclude(c => c!.Device)
                .Where(s => s.UserId == userId
                    && s.Credential!.Device!.PlatformTypeId == platformTypeId
                    && s.Credential.IsActive)
                .OrderByDescending(s => s.LastUsedAt)
                .Select(s => new
                {
                    s.Credential!.CredentialId,
                    s.Credential.Username,
                    DeviceName = s.Credential.Device!.DeviceName,
                    s.LastUsedAt,
                    s.UseCount
                })
                .Take(5)
                .ToListAsync();

            return Ok(suggestions);
        }

        // GET: api/credentials/5/logs
        [HttpGet("{id}/logs")]
        public async Task<ActionResult> GetCredentialLogs(int id)
        {
            if (!await HasAccessToCredential(id))
                return StatusCode(403, new { message = "Bu kaydin loglarini gorme yetkiniz yok." });

            var logs = await _context.AccessLogs
                .Include(a => a.User)
                .Where(a => a.CredentialId == id)
                .OrderByDescending(a => a.ActionAt)
                .Select(a => new
                {
                    a.LogId,
                    UserName = a.User!.FullName,
                    a.ActionType,
                    a.Reason,
                    a.ActionAt
                })
                .ToListAsync();

            return Ok(logs);
        }
    }

    public class CreateCredentialDto
    {
        public int DeviceId { get; set; }

        public string? Username { get; set; }

        public string Password { get; set; } = string.Empty;
    }

    public class UpdateCredentialDto
    {
        public string? Username { get; set; }

        public string NewPassword { get; set; } = string.Empty;

        public string? Reason { get; set; }
    }
}