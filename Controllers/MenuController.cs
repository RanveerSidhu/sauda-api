using GALerp_API.Data;
using GALerp_API.Dtos;
using GALerp_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Security.Claims;

namespace GALerp_API.Controllers
{
    [ApiController]
    [Route("api/menu")]
    public class MenuController(SaudaDbContext db) : ControllerBase
    {
        private readonly SaudaDbContext _db = db;

        [Authorize]
        [HttpGet("user-menu")]
        public async Task<IActionResult> GetUserMenu()
        {
            try
            {
                var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

                var effective = from p in _db.Permissions.Include(p => p.Menu)
                                join up in _db.UserPermission
                                    .Where(u => u.UserId == userId)
                                    on p.PermissionId equals up.PermissionId into userJoin
                                from up in userJoin.DefaultIfEmpty()

                                where
                                    (up != null && up.IsGranted)

                                select new
                                {
                                    p.Menu.MenuId,
                                    p.Menu.Name,
                                    p.Menu.Code,
                                    p.Menu.Route,
                                    p.Menu.Icon,
                                    p.Menu.ParentMenuId,
                                    p.ActionName
                                };

                var data = await effective.ToListAsync();

                var visibleMenus = data
                    .GroupBy(x => x.MenuId)
                    .Select(g => new UserMenuDto
                    {
                        MenuId = g.Key,
                        Name = g.First().Name,
                        Code = g.First().Code,
                        Route = g.First().Route,
                        Icon = g.First().Icon,
                        ParentMenuId = g.First().ParentMenuId,
                        Actions = g.Select(x => x.ActionName).Distinct().ToList()
                    })
                    .Where(m => m.Actions.Contains("View"))
                    .ToList();

                var lookup = visibleMenus.ToDictionary(x => x.MenuId);
                foreach (var m in visibleMenus)
                {
                    if (m.ParentMenuId.HasValue && lookup.ContainsKey(m.ParentMenuId.Value))
                        lookup[m.ParentMenuId.Value].Children.Add(m);
                }

                var roots = visibleMenus.Where(x => x.ParentMenuId == null).ToList();

                return Ok(ApiResponse.Ok(roots));
            }
            catch (Exception ex)
            {
                return Ok(ApiResponse.Fail(ex.Message));
            }
        }
                private List<UserMenuDto> BuildTree(int? parentId, List<UserMenuDto> visibleMenus, List<MenuParent> allMenus)
        {
            var children = allMenus.Where(m => m.ParentMenuId == parentId).ToList();

            var result = new List<UserMenuDto>();

            foreach (var child in children)
            {
                var menu = visibleMenus.FirstOrDefault(v => v.MenuId == child.MenuId);

                var node = new UserMenuDto
                {
                    MenuId = child.MenuId,
                    Name = menu?.Name ?? _db.MenuMaster.Find(child.MenuId)?.Name,
                    Code = menu?.Code ?? _db.MenuMaster.Find(child.MenuId)?.Code,
                    Route = menu?.Route,
                    Icon = menu?.Icon,
                    Actions = menu?.Actions ?? new List<string>(),
                    Children = BuildTree(child.MenuId, visibleMenus, allMenus)
                };

                // Only add if user can view OR has visible children
                if (node.Actions.Contains("View") || node.Children.Any())
                {
                    result.Add(node);
                }
            }

            return result;
        }


        private class MenuParent
        {
            public int MenuId { get; set; }
            public int? ParentMenuId { get; set; }
        }
    }
}
