using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SifreYonetimAPI.Data;

namespace SifreYonetimAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PlatformTypesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PlatformTypesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/platformtypes
        // (Excel, WinRAR, Uzak Masaustu, Web Uygulamasi, Mail Hesabi - script'te tanimliydi)
        [HttpGet]
        public async Task<ActionResult> GetPlatformTypes()
        {
            var types = await _context.PlatformTypes
                .Select(p => new { p.PlatformTypeId, p.PlatformName, p.SupportsApi })
                .ToListAsync();

            return Ok(types);
        }
    }
}