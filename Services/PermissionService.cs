using GALerp_API.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Security.Claims;

namespace GALerp_API.Services
{
    public class PermissionService(SaudaDbContext db, IMemoryCache cache)
    {
        private readonly SaudaDbContext _db = db;
        private readonly IMemoryCache _cache = cache;

        public async Task<bool> HasPermissionAsync(ClaimsPrincipal user, string menuCode, string action)
        {
            var userId = int.Parse(user.FindFirst(ClaimTypes.NameIdentifier)!.Value);


            var userOverrides = _db.UserPermission
                .Where(up => up.UserId == userId);

            var effective = _db.Permissions.Where(p =>
                userOverrides.Any(up => up.PermissionId == p.PermissionId && up.IsGranted));

            effective = effective.Where(p =>
                !userOverrides.Any(up => up.PermissionId == p.PermissionId && !up.IsGranted));

            return await effective.AnyAsync(p =>
                p.Menu.Code == menuCode &&
                p.ActionName == action);
        }


        public void InvalidateRole(string role)
        {
            _cache.Remove($"perm:{role}");
        }
    }
}
