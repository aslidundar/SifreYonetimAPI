using System;
using System.Collections.Generic;

namespace SifreYonetimAPI.Models
{
    public class Company
    {
        public int CompanyId { get; set; }
        public string CompanyName { get; set; } = string.Empty;
        public string? ContactEmail { get; set; }
        public string? ContactPhone { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<Device> Devices { get; set; } = new List<Device>();
        public ICollection<UserCompanyAccess> UserAccess { get; set; } = new List<UserCompanyAccess>();
    }
}
