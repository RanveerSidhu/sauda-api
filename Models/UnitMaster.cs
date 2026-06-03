using System;
using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class UnitMaster : BaseEntity
    {
        [Key]
        public int UnitId { get; set; }

        public string UnitName { get; set; } = null!; // Kg, Piece, Box
        public string? UnitDescription { get; set; }

        

    
    }
}
