using System;
using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class StateMaster : BaseEntity
    {
        [Key]
        public int StateId { get; set; }

        public string StateName { get; set; } = null!;
        public string? StateCode { get; set; }

        public int CountryId { get; set; }   // ✅ FK

        // ✅ Navigation
        public CountryMaster? Country { get; set; }
    }
}
