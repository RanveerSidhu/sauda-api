using System;
using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class CountryMaster : BaseEntity
    {
        [Key]
        public int CountryId { get; set; }

        public string CountryName { get; set; } = null!;
        public string? CountryCode { get; set; }

        

    }
}
