using System;
using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class Product : BaseEntity
    {
        [Key]
        public int ProductId { get; set; }

        public string ProductName { get; set; } = null!;
        public string? Category { get; set; }

        public int UnitId { get; set; }   // ✅ FK with UnitMaster

        public decimal MinStockQty { get; set; }
        

     

        // ✅ Navigation Property
        public UnitMaster? Unit { get; set; }
    }
}
