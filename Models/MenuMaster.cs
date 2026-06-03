using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class MenuMaster : BaseEntity
    {
        [Key]
        public int MenuId { get; set; }

        public string Name { get; set; } = null!;
        public string Code { get; set; } = null!;
        public string Route { get; set; } = null!;
        public string Icon { get; set; } = null!;
        public int SortOrder { get; set; }

        public int? ParentMenuId { get; set; }
        public MenuMaster? ParentMenu { get; set; }
        public ICollection<MenuMaster> Children { get; set; } = new List<MenuMaster>();
        public ICollection<Permission>? Permissions { get; set; }

    }


}
