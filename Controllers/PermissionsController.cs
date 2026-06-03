using Azure.Core;
using GALerp_API.Data;
using GALerp_API.Models;
using GALerp_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GALerp_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PermissionsController(SaudaDbContext context, PermissionService permissionService) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;
        private readonly PermissionService _permissionService = permissionService;

        // 1️⃣ GET ALL PERMISSIONS
        [HttpGet("all")]
        public async Task<IActionResult> GetAllPermissions()
        {
            var menus = await _context.MenuMaster
                .AsNoTracking()
                .OrderBy(m => m.SortOrder)
                .Select(m => new
                {
                    m.MenuId,
                    m.Name,
                    m.Code,
                    m.ParentMenuId
                })
                .ToListAsync();

            var permissions = await _context.Permissions
                .AsNoTracking()
                .Select(p => new
                {
                    p.PermissionId,
                    p.ActionName,
                    p.MenuId
                })
                .ToListAsync();

            var menuLookup = menus.ToDictionary(x => x.MenuId);

            var tree = new Dictionary<int, List<int>>();

            foreach (var m in menus)
            {
                if (m.ParentMenuId.HasValue)
                {
                    if (!tree.ContainsKey(m.ParentMenuId.Value))
                        tree[m.ParentMenuId.Value] = new List<int>();

                    tree[m.ParentMenuId.Value].Add(m.MenuId);
                }
            }

            var orderedMenuIds = new List<int>();

            void Walk(int menuId)
            {
                orderedMenuIds.Add(menuId);
                if (tree.ContainsKey(menuId))
                    foreach (var c in tree[menuId])
                        Walk(c);
            }

            foreach (var root in menus.Where(x => x.ParentMenuId == null))
                Walk(root.MenuId);

            var ordered = orderedMenuIds
                .SelectMany(menuId =>
                    permissions
                        .Where(p => p.MenuId == menuId)
                        .Select(p => new
                        {
                            p.PermissionId,
                            menu = menuLookup[menuId].Name,
                            menuCode = menuLookup[menuId].Code,
                            actionName = p.ActionName
                        })
                )
                .ToList();

            return Ok(ApiResponse.Ok(ordered));
        }
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var data = await _context.Permissions
                .Include(p => p.Menu)
                .Where(p => p.ActionName != "View" && p.ActionName != "Add" && p.ActionName != "Edit" && p.ActionName != "Delete")
                .Select(p => new
                {
                    p.PermissionId,
                    p.MenuId,
                    MenuName = p.Menu!.Name,
                    p.ActionName
                })
                .ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }

        [HttpPost]
        public async Task<IActionResult> Create(int menuId, string actionName)
        {
            if (await _context.Permissions.AnyAsync(p => p.MenuId == menuId && p.ActionName == actionName))
                return BadRequest(ApiResponse.Fail("Permission already exists"));

            _context.Permissions.Add(new Permission
            {
                MenuId = menuId,
                ActionName = actionName
            });

            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok());
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _context.Permissions.FindAsync(id);
            if (p == null) return NotFound();

            _context.Permissions.Remove(p);
            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok());
        }
    }
}
