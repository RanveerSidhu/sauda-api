using System.ComponentModel.DataAnnotations;

namespace GALerp_API.Models
{
    public class Permission
    {
        [Key]
        public int PermissionId { get; set; }

        public int MenuId { get; set; }
        public string ActionName { get; set; } = string.Empty; // View, Add, Edit, Delete

        // Navigation
        public MenuMaster? Menu { get; set; }
    }

}
