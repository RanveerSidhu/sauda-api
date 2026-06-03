using GALerp_API.Data;
using GALerp_API.Dtos;
using GALerp_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GALerp_API.Controllers
{
    [ApiController]
    [Route("api/userpermissions")]
    [Authorize]
    public class UserPermissionsController(SaudaDbContext db) : ControllerBase
    {
        private readonly SaudaDbContext _db = db;

        // GET: api/userpermissions/5
        [HttpGet("{userId}")]
        public async Task<IActionResult> GetForUser(int userId)
        {
            var list = await _db.UserPermission
                .Where(x => x.UserId == userId)
                .Select(x => new
                {
                    permissionId = x.PermissionId,
                    isGranted = x.IsGranted
                })
                .ToListAsync();

            return Ok(ApiResponse.Ok(list));
        }


        // POST: api/userpermissions/user/5
        [HttpPost("user/{userId}")]
        public async Task<IActionResult> SetForUser(int userId, [FromBody] List<UserPermissionDto> perms)
        {
            var existing = _db.UserPermission.Where(x => x.UserId == userId);
            _db.UserPermission.RemoveRange(existing);

            foreach (var p in perms)
            {
                _db.UserPermission.Add(new UserPermission
                {
                    UserId = userId,
                    PermissionId = p.PermissionId,
                    IsGranted = p.IsGranted
                });
            }

            await _db.SaveChangesAsync();
            return Ok(ApiResponse.Ok("Permissions updated"));
        }
    }


}
