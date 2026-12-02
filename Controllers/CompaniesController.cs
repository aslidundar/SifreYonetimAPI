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
    public class CompaniesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public CompaniesController(AppDbContext context)
        {
            _context = context;
        }

        // Giris yapan kullanicinin ID'sini JWT'den okur
        private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // SuperAdmin her seyi gorur; digerleri sadece yetkili oldugu firmalari
        private async Task<IQueryable<Company>> GetAccessibleCompaniesQuery()
        {
            var query = _context.Companies.Where(c => c.IsActive);

            if (User.IsInRole("SuperAdmin"))
                return query;

            var userId = CurrentUserId;
            var allowedCompanyIds = await _context.UserCompanyAccess
                .Where(uca => uca.UserId == userId)
                .Select(uca => uca.CompanyId)
                .ToListAsync();

            return query.Where(c => allowedCompanyIds.Contains(c.CompanyId));
        }

        // GET: api/companies  (sadece yetkili oldugun firmalari gorursun)
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Company>>> GetCompanies()
        {
            var query = await GetAccessibleCompaniesQuery();
            var companies = await query.OrderBy(c => c.CompanyName).ToListAsync();
            return Ok(companies);
        }

        // GET: api/companies/5
        [HttpGet("{id}")]
        public async Task<ActionResult<Company>> GetCompany(int id)
        {
            var query = await GetAccessibleCompaniesQuery();
            var company = await query.FirstOrDefaultAsync(c => c.CompanyId == id);

            if (company == null)
                return NotFound(new { message = "Firma bulunamadi veya bu firmaya erisim yetkiniz yok." });

            return company;
        }

        // POST: api/companies
        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult<Company>> CreateCompany(CreateCompanyDto dto)
        {
            var company = new Company
            {
                CompanyName = dto.CompanyName,
                ContactEmail = dto.ContactEmail,
                ContactPhone = dto.ContactPhone,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Companies.Add(company);
            await _context.SaveChangesAsync(); // once kaydet, boylece gercek CompanyId olusur

            _context.AccessLogs.Add(new AccessLog
            {
                UserId = CurrentUserId,
                EntityType = "Company",
                EntityId = company.CompanyId,
                ActionType = "CREATE",
                Reason = "Yeni firma olusturuldu",
                ActionAt = DateTime.Now
            });
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetCompany), new { id = company.CompanyId }, company);
        }

        // PUT: api/companies/5
        // PUT: api/companies/5
        [HttpPut("{id}")]
        [Authorize(Roles = "SuperAdmin,Supervisor")]
        public async Task<IActionResult> UpdateCompany(
            int id,
            CreateCompanyDto dto)
        {
            var query = await GetAccessibleCompaniesQuery();

            var company = await query
                .FirstOrDefaultAsync(c => c.CompanyId == id);

            if (company == null)
                return NotFound(new
                {
                    message = "Firma bulunamadi veya bu firmaya erisim yetkiniz yok."
                });

            company.CompanyName = dto.CompanyName;
            company.ContactEmail = dto.ContactEmail;
            company.ContactPhone = dto.ContactPhone;

            _context.AccessLogs.Add(new AccessLog
            {
                UserId = CurrentUserId,
                EntityType = "Company",
                EntityId = id,
                ActionType = "UPDATE",
                Reason = "Firma bilgileri guncellendi",
                ActionAt = DateTime.Now
            });

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // DELETE: api/companies/5  (soft delete)
        [HttpDelete("{id}")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> DeleteCompany(int id)
        {
            var company = await _context.Companies.FindAsync(id);
            if (company == null)
                return NotFound(new { message = "Firma bulunamadi." });

            company.IsActive = false;

            // Bagli cihaz ve sifre kayitlari da pasife alinir (fiziksel silme yapilmaz).
            var companyDevices = await _context.Devices
                .Where(dev => dev.CompanyId == id && dev.IsActive)
                .ToListAsync();
            foreach (var dev in companyDevices)
                dev.IsActive = false;

            var companyDeviceIds = companyDevices.Select(dev => dev.DeviceId).ToList();
            var companyCredentials = await _context.Credentials
                .Where(cred => companyDeviceIds.Contains(cred.DeviceId) && cred.IsActive)
                .ToListAsync();
            foreach (var cred in companyCredentials)
                cred.IsActive = false;

            _context.AccessLogs.Add(new AccessLog
            {
                UserId = CurrentUserId,
                EntityType = "Company",
                EntityId = id,
                ActionType = "DELETE",
                Reason = $"Firma silindi (soft delete); {companyDevices.Count} cihaz ve {companyCredentials.Count} sifre kaydi pasife alindi",
                ActionAt = DateTime.Now
            });

            await _context.SaveChangesAsync();
            return NoContent();
        }

        // POST: api/companies/5/grant-access  (SuperAdmin bir kullaniciya bu firmaya erisim verir)
        [HttpPost("{id}/grant-access")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> GrantAccess(int id, [FromBody] GrantAccessDto dto)
        {
            var companyExists = await _context.Companies.AnyAsync(c => c.CompanyId == id);
            if (!companyExists)
                return NotFound(new { message = "Firma bulunamadi." });

            var userExists = await _context.Users.AnyAsync(u => u.UserId == dto.UserId);
            if (!userExists)
                return NotFound(new { message = "Kullanici bulunamadi." });

            var alreadyExists = await _context.UserCompanyAccess
                .AnyAsync(uca => uca.UserId == dto.UserId && uca.CompanyId == id);
            if (alreadyExists)
                return BadRequest(new { message = "Bu kullanicinin zaten bu firmaya erisimi var." });

            _context.UserCompanyAccess.Add(new UserCompanyAccess
            {
                UserId = dto.UserId,
                CompanyId = id
            });
            await _context.SaveChangesAsync();

            return Ok(new { message = "Erisim verildi." });
        }

        // GET: api/companies/5/users  (bu firmaya erisimi olan kullanicilar - SuperAdmin gorur)
        [HttpGet("{id}/users")]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult> GetCompanyUsers(int id)
        {
            var users = await _context.UserCompanyAccess
                .Where(uca => uca.CompanyId == id)
                .Include(uca => uca.User)
                .Select(uca => new { uca.User!.UserId, uca.User.FullName, uca.User.Email })
                .ToListAsync();

            return Ok(users);
        }
    }

    public class CreateCompanyDto
    {
        public string CompanyName { get; set; } = string.Empty;
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
    }

    public class GrantAccessDto
    {
        public int UserId { get; set; }
    }
}