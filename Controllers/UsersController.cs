using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SifreYonetimAPI.Data;
using SifreYonetimAPI.Models;
using SifreYonetimAPI.Services;
using Microsoft.AspNetCore.Authorization;

namespace SifreYonetimAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IJwtService _jwtService;

        public UsersController(AppDbContext context, IJwtService jwtService)
        {
            _context = context;
            _jwtService = jwtService;
        }

        // GET: api/users
        [Authorize(Roles = "SuperAdmin")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetUsers()
        {
            var users = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.IsActive)
                .Select(u => new
                {
                    u.UserId,
                    u.FullName,
                    u.Email,
                    RoleName = u.Role!.RoleName,
                    u.IsActive,
                    u.CreatedAt
                })
                .ToListAsync();

            return Ok(users);
        }

        // POST: api/users  (yeni teknik personel ekleme - sadece SuperAdmin yapabilir)
        [HttpPost]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<ActionResult> CreateUser(CreateUserDto dto)
        {
            var exists = await _context.Users.AnyAsync(u => u.Email == dto.Email);
            if (exists)
                return BadRequest(new { message = "Bu e-posta adresi zaten kayitli." });

            var role = await _context.Roles.FindAsync(dto.RoleId);
            if (role == null)
                return BadRequest(new { message = "Gecersiz rol." });

            var user = new User
            {
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                RoleId = dto.RoleId,
                IsActive = true,
                CreatedAt = DateTime.Now
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Kullanici basariyla olusturuldu.", userId = user.UserId });
        }

        // POST: api/users/login  (giris yapmadan token almak icin herkese acik olmali)
        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<ActionResult> Login(LoginDto dto)
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Email == dto.Email && u.IsActive);

            if (user == null)
                return Unauthorized(new { message = "E-posta veya sifre hatali." });

            bool passwordOk = BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash);
            if (!passwordOk)
                return Unauthorized(new { message = "E-posta veya sifre hatali." });

            var token = _jwtService.GenerateToken(user);

            return Ok(new
            {
                message = "Giris basarili.",
                token,
                userId = user.UserId,
                fullName = user.FullName,
                role = user.Role!.RoleName
            });
        }
    }

    public class CreateUserDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public int RoleId { get; set; }
    }

    public class LoginDto
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}