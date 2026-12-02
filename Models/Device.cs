using System;
using System.Collections.Generic;

namespace SifreYonetimAPI.Models
{
    public class Device
    {
        public int DeviceId { get; set; }

        public int CompanyId { get; set; }
        public Company? Company { get; set; }

        public int PlatformTypeId { get; set; }
        public PlatformType? PlatformType { get; set; }

        public string DeviceName { get; set; } = string.Empty; // ornek: "ABC Ltd - Muhasebe PC"
        public string? IpAddress { get; set; }
        public string? Notes { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public ICollection<Credential> Credentials { get; set; } = new List<Credential>();
    }
}
