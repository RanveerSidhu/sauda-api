using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GALerp_API.Models
{
    public class Inward
    {
        [Key]
        public int InwardId { get; set; }
        public int InwardNo { get; set; }
        public int ProductId { get; set; }
        public int PartyId { get; set; }
        public decimal Quantity { get; set; }
        public decimal? Rate { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public decimal Amount { get; private set; }
        public DateTime InwardDate { get; set; }
        public string? BillNo { get; set; }
        public DateTime BillDate { get; set; }
        public string? Remarks { get; set; }
        public string? StatusRemarks { get; set; }

        
        public string Status { get; set; } = "Pending"; // Pending, Approved, Rejected


        public int? ApprovedByUserId { get; set; }
        public DateTime? ApprovedOn { get; set; }

        public int CreatedByUserId { get; set; }
        public DateTime CreatedOn { get; set; }


        // ✅ Navigation
        public Product? Product { get; set; }
        public PartyMaster? Party { get; set; }
    }
}
