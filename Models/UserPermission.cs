namespace GALerp_API.Models
{
    public class UserPermission
    {
        public int UserPermissionId { get; set; }
        public int UserId { get; set; }
        public int PermissionId { get; set; }
        public bool IsGranted { get; set; }

        public User User { get; set; }
        public Permission Permission { get; set; }
    }

}
