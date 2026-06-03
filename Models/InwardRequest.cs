namespace GALerp_API.Models
{
    public class InwardRequest
    {
        public DateTime InwardDate { get; set; }
        public int ProductId { get; set; }
        public int PartyId { get; set; }
        public decimal Quantity { get; set; }
        public decimal Rate { get; set; }
        public string BillNo { get; set; } = string.Empty;
        public DateTime BillDate { get; set; }
        public string? Remarks { get; set; }
    }

}
