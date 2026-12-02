using System.Collections.Generic;

namespace SifreYonetimAPI.Models
{
    public class Role
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty; // "SuperAdmin","Supervisor","Staff"
        public string? Description { get; set; }

        public ICollection<User> Users { get; set; } = new List<User>();
    }
}
