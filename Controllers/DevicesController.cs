using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SifreYonetimAPI.Data;
using SifreYonetimAPI.Models;
using System.Security.Claims;

namespace SifreYonetimAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DevicesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public DevicesController(AppDbContext context)
        {
            _context = context;
        }

        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // SuperAdmin her seyi gorur; digerleri sadece yetkili oldugu firmalarin cihazlarini
        private async Task<List<int>?> GetAllowedCompanyIdsOrNull()
        {
            if (User.IsInRole("SuperAdmin"))
                return null; // null = kisitlama yok, hepsini gorur

            var userId = CurrentUserId;
            return await _context.UserCompanyAccess
                .Where(uca => uca.UserId == userId)
                .Select(uca => uca.CompanyId)
                .ToListAsync();
        }

        // Bu firmaya erisim yetkin var mi kontrolu (Create/Update icin)
        private async Task<bool> HasAccessToCompany(int companyId)
        {
            if (User.IsInRole("SuperAdmin")) return true;
            var userId = CurrentUserId;
            return await _context.UserCompanyAccess
                .AnyAsync(uca => uca.UserId == userId && uca.CompanyId == companyId);
        }

        // GET: api/devices  (hepsini listeler, istege bagli companyId ile filtrelenebilir)
        [HttpGet]
        public async Task<ActionResult> GetDevices([FromQuery] int? companyId)
        {
            var allowedCompanyIds = await GetAllowedCompanyIdsOrNull();

            var query = _context.Devices
                .Include(d => d.Company)
                .Include(d => d.PlatformType)
                .Where(d => d.IsActive)
                .AsQueryable();

            if (allowedCompanyIds != null)
                query = query.Where(d => allowedCompanyIds.Contains(d.CompanyId));

            if (companyId.HasValue)
                query = query.Where(d => d.CompanyId == companyId.Value);

            var devices = await query
                .Select(d => new
                {
                    d.DeviceId,
                    d.DeviceName,
                    d.IpAddress,
                    d.Notes,
                    d.CompanyId,
                    CompanyName = d.Company!.CompanyName,
                    PlatformName = d.PlatformType!.PlatformName,
                    d.CreatedAt
                })
                .ToListAsync();

            return Ok(devices);
        }

        // GET: api/devices/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Device>> GetDevice(int id)
        {
            var device = await _context.Devices
                .Include(d => d.Company)
                .Include(d => d.PlatformType)
                .FirstOrDefaultAsync(d => d.DeviceId == id);

            if (device == null)
                return NotFound(new { message = "Cihaz bulunamadi." });

            if (!await HasAccessToCompany(device.CompanyId))
                return NotFound(new { message = "Bu cihaza erisim yetkiniz yok." });

            return Ok(device);
        }

        // POST: api/devices
        [HttpPost]
        public async Task<ActionResult> CreateDevice(CreateDeviceDto dto)
        {
            var companyExists = await _context.Companies.AnyAsync(c => c.CompanyId == dto.CompanyId);
            if (!companyExists)
                return BadRequest(new { message = "Gecersiz firma." });

            if (!await HasAccessToCompany(dto.CompanyId))
                return StatusCode(403, new { message = "Bu firmaya cihaz ekleme yetkiniz yok." });

            var platformExists = await _context.PlatformTypes.AnyAsync(p => p.PlatformTypeId == dto.PlatformTypeId);
            if (!platformExists)
                return BadRequest(new { message = "Gecersiz platform turu." });

            var device = new Device
            {
                CompanyId = dto.CompanyId,
                PlatformTypeId = dto.PlatformTypeId,
                DeviceName = dto.DeviceName,
                IpAddress = dto.IpAddress,
                Notes = dto.Notes,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Devices.Add(device);
            await _context.SaveChangesAsync();

            _context.AccessLogs.Add(new AccessLog
            {
                UserId = CurrentUserId,
                EntityType = "Device",
                EntityId = device.DeviceId,
                ActionType = "CREATE",
                Reason = "Yeni cihaz olusturuldu",
                ActionAt = DateTime.Now
            });
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetDevice), new { id = device.DeviceId }, device);
        }

        // PUT: api/devices/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateDevice(int id, CreateDeviceDto dto)
        {
            var device = await _context.Devices.FindAsync(id);

            if (device == null)
                return NotFound(new { message = "Cihaz bulunamadi." });

            // Mevcut firmaya erisim kontrolu
            if (!await HasAccessToCompany(device.CompanyId))
                return StatusCode(403, new { message = "Bu cihazi guncelleme yetkiniz yok." });

            // Yeni firma farkliysa yeni firmaya da erisim kontrolu yapilir.
            if (device.CompanyId != dto.CompanyId)
            {
                if (!await HasAccessToCompany(dto.CompanyId))
                    return StatusCode(403, new { message = "Cihazi bu firmaya tasima yetkiniz yok." });
            }

            // Platform turunun mevcut olup olmadigi kontrol edilir.
            var platformExists = await _context.PlatformTypes
                .AnyAsync(p => p.PlatformTypeId == dto.PlatformTypeId);

            if (!platformExists)
                return BadRequest(new { message = "Gecersiz platform turu." });

            device.DeviceName = dto.DeviceName;
            device.IpAddress = dto.IpAddress;
            device.Notes = dto.Notes;
            device.CompanyId = dto.CompanyId;
            device.PlatformTypeId = dto.PlatformTypeId;

            _context.AccessLogs.Add(new AccessLog
            {
                UserId = CurrentUserId,
                EntityType = "Device",
                EntityId = device.DeviceId,
                ActionType = "UPDATE",
                Reason = "Cihaz bilgileri guncellendi",
                ActionAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/devices/5 (soft delete)
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteDevice(int id)
        {
            var device = await _context.Devices.FindAsync(id);
            if (device == null)
                return NotFound(new { message = "Cihaz bulunamadi." });

            if (!await HasAccessToCompany(device.CompanyId))
                return StatusCode(403, new { message = "Bu cihazi silme yetkiniz yok." });

            device.IsActive = false;

            // Cihaza bagli sifre kayitlari da pasife alinir (fiziksel silme yapilmaz).
            var deviceCredentials = await _context.Credentials
                .Where(cred => cred.DeviceId == id && cred.IsActive)
                .ToListAsync();
            foreach (var cred in deviceCredentials)
                cred.IsActive = false;

            _context.AccessLogs.Add(new AccessLog
            {
                UserId = CurrentUserId,
                EntityType = "Device",
                EntityId = device.DeviceId,
                ActionType = "DELETE",
                Reason = $"Cihaz silindi (soft delete); {deviceCredentials.Count} sifre kaydi pasife alindi",
                ActionAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
            return NoContent();
        }
    }

    public class CreateDeviceDto
    {
        public int CompanyId { get; set; }
        public int PlatformTypeId { get; set; }
        public string DeviceName { get; set; } = string.Empty;
        public string? IpAddress { get; set; }
        public string? Notes { get; set; }
    }
}