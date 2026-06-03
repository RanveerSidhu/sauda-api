using System;
using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class CityMaster : BaseEntity
    {
        [Key]
        public int CityId { get; set; }

        public string CityName { get; set; } = null!;

        public int StateId { get; set; }   // ✅ FK
        
        public StateMaster? State { get; set; }
    }
}
