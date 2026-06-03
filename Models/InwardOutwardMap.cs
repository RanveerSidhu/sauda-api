using System;
using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class InwardOutwardMap
    {
        [Key]
        public int MapId { get; set; }

        public int InwardId { get; set; }
        public int OutwardId { get; set; }

        public decimal QuantityUsed { get; set; }

        public Inward? Inward { get; set; }
        public Outward? Outward { get; set; }
    }
}
