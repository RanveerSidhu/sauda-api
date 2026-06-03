namespace GALerp_API.Models
{
    public abstract class BaseEntity
    {
        public bool IsActive { get; set; } = true;
        public int CreatedByUserId { get; set; }
        public DateTime CreatedOn { get; set; }

        public int? ModifiedByUserId { get; set; }
        public DateTime? ModifiedOn { get; set; }
    }

}
