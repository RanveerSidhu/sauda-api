using System;
using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class PartyTypeMaster : BaseEntity
    {
        [Key]
        public int PartyTypeId { get; set; }

        public string PartyTypeName { get; set; } = null!;  // Supplier, Buyer, etc.
        public string? Description { get; set; }

        

       
    }
}
