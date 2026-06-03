using System;
using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class PartyMaster : BaseEntity
    {
        [Key]
        public int PartyId { get; set; }

        public string PartyName { get; set; } = null!;

        public int PartyTypeId { get; set; }   // ✅ FK to PartyTypeMaster
        public int CityId { get; set; }        // ✅ FK to CityMaster

        public string? ContactPerson { get; set; }
        public string? Mobile { get; set; }
        public string? AlternateMobile { get; set; }
        public string? Email { get; set; }

        public string? Address { get; set; }

        public string? GSTNo { get; set; }
        public string? PANNo { get; set; }
        public string? TANNo { get; set; }

        public decimal OpeningBalance { get; set; }
        public string? BalanceType { get; set; }  // Dr / Cr

        


        // ✅ Navigation Properties (for Include)
        public PartyTypeMaster? PartyType { get; set; }
        public CityMaster? City { get; set; }
    }
}
