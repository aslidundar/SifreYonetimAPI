using System.Collections.Generic;

namespace SifreYonetimAPI.Models
{
    public class PlatformType
    {
        public int PlatformTypeId { get; set; }
        public string PlatformName { get; set; } = string.Empty; // "Excel","WinRAR","Uzak Masaustu (RDP)"...
        public bool SupportsApi { get; set; } = false;

        public ICollection<Device> Devices { get; set; } = new List<Device>();
    }
}
