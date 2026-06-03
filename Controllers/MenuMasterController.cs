using GALerp_API.Data;
using GALerp_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GALerp_API.Controllers
{
    [ApiController]
    [Route("api/menu-master")]
    [Authorize]
    public class MenuMasterController : ControllerBase
    {
        private readonly SaudaDbContext _db;

        public MenuMasterController(SaudaDbContext db)
        {
            _db = db;
        }

        public class MenuWithPermissionsDto
        {
            public int? MenuId { get; set; }
            public string Name { get; set; } = "";
            public string Code { get; set; } = "";
            public string Route { get; set; } = "";
            public string Icon { get; set; } = "";
            public int SortOrder { get; set; }
            public int? ParentMenuId { get; set; }
            public List<string> Permissions { get; set; } = new();
        }

        // GET ALL
        [HttpGet]
        public async Task<IActionResult> GetAll(string? name = null)
        {
            var query = _db.MenuMaster
                .Include(x => x.ParentMenu)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(name))
                query = query.Where(x => x.Name.Contains(name));

            var data = await query
                .OrderBy(x => x.SortOrder)
                .Select(x => new
                {
                    x.MenuId,
                    x.Name,
                    x.Code,
                    x.Route,
                    x.Icon,
                    x.SortOrder,
                    x.ParentMenuId,
                    ParentMenuName = x.ParentMenu != null ? x.ParentMenu.Name : null
                })
                .ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }

        // GET ONE
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var menu = await _db.MenuMaster
                .Include(x => x.Permissions)
                .FirstOrDefaultAsync(x => x.MenuId == id);

            if (menu == null)
                return NotFound(ApiResponse.Fail("Menu not found"));

            var dto = new MenuWithPermissionsDto
            {
                MenuId = menu.MenuId,
                Name = menu.Name,
                Code = menu.Code,
                Route = menu.Route,
                Icon = menu.Icon,
                SortOrder = menu.SortOrder,
                ParentMenuId = menu.ParentMenuId,
                Permissions = menu.Permissions.Select(p => p.ActionName).ToList()
            };

            return Ok(ApiResponse.Ok(dto));
        }

        // CREATE
        [HttpPost]
        public async Task<IActionResult> Create(MenuWithPermissionsDto dto)
        {
            using var tx = await _db.Database.BeginTransactionAsync();

            var menu = new MenuMaster
            {
                Name = dto.Name,
                Code = dto.Code,
                Route = dto.Route,
                Icon = dto.Icon,
                SortOrder = dto.SortOrder,
                ParentMenuId = dto.ParentMenuId
            };

            _db.MenuMaster.Add(menu);
            await _db.SaveChangesAsync();

            foreach (var p in dto.Permissions.Distinct())
            {
                _db.Permissions.Add(new Permission
                {
                    MenuId = menu.MenuId,
                    ActionName = p
                });
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            dto.MenuId = menu.MenuId;
            return Ok(ApiResponse.Ok(dto));
        }

        // UPDATE
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, MenuWithPermissionsDto dto)
        {
            using var tx = await _db.Database.BeginTransactionAsync();

            var menu = await _db.MenuMaster.FindAsync(id);
            if (menu == null)
                return NotFound(ApiResponse.Fail("Menu not found"));

            menu.Name = dto.Name;
            menu.Code = dto.Code;
            menu.Route = dto.Route;
            menu.Icon = dto.Icon;
            menu.SortOrder = dto.SortOrder;
            menu.ParentMenuId = dto.ParentMenuId;

            var existing = _db.Permissions.Where(p => p.MenuId == id);
            _db.Permissions.RemoveRange(existing);

            foreach (var p in dto.Permissions.Distinct())
            {
                _db.Permissions.Add(new Permission
                {
                    MenuId = id,
                    ActionName = p
                });
            }

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            dto.MenuId = id;
            return Ok(ApiResponse.Ok(dto));
        }

        // DELETE
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            using var tx = await _db.Database.BeginTransactionAsync();

            var menu = await _db.MenuMaster
                .Include(x => x.Children)
                .FirstOrDefaultAsync(x => x.MenuId == id);

            if (menu == null)
                return NotFound(ApiResponse.Fail("Menu not found"));

            if (menu.Children.Any())
                return BadRequest(ApiResponse.Fail("Cannot delete menu with child menus."));

            var perms = _db.Permissions.Where(p => p.MenuId == id);
            _db.Permissions.RemoveRange(perms);

            _db.MenuMaster.Remove(menu);

            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            return Ok(ApiResponse.Ok("Menu deleted"));
        }
    }
}
