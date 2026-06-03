namespace GALerp_API.Models
{
    public class OutwardRequest
    {
        public int ProductId { get; set; }
        public int PartyId { get; set; }
        public DateTime OutwardDate { get; set; }
        public string? Remarks { get; set; }
        public decimal Quantity { get; set; }
        public decimal Rate { get; set; }

        public List<InwardPickRequest> Mappings { get; set; } = [];
    }

    public class InwardPickRequest
    {
        public int InwardId { get; set; }
        public int Qty { get; set; }
    }


}
