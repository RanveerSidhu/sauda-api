namespace GALerp_API.Dtos
{
    public class UserMenuDto
    {
        public int MenuId { get; set; }
        public string Name { get; set; } = "";
        public string Code { get; set; } = "";
        public string? Route { get; set; }
        public string? Icon { get; set; }
        public int? ParentMenuId { get; set; }

        public List<string> Actions { get; set; } = new();
        public List<UserMenuDto> Children { get; set; } = new();
    }

}
