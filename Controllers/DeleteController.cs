using GALerp_API.Data;
using GALerp_API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GALerp_API.Controllers
{
    [Route("api/delete")]
    [ApiController]
    public class DeleteController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        [HttpDelete("hard/{entityName}/{id}")]
        public async Task<IActionResult> HardDelete(string entityName, int id)
        {
            // Resolve model type
            var type = Type.GetType($"GALerp_API.Models.{entityName}");
            if (type == null)
                return BadRequest(ApiResponse.Fail("Invalid entity name."));

            // Find entity instance
            var entry = await _context.FindAsync(type, id);
            if (entry == null)
                return NotFound(ApiResponse.Fail("Record not found."));

            // Dependency check
            var hasDeps = _context
                .HasDependenciesMethod(type, id);

            if (hasDeps)
                return BadRequest(ApiResponse.Fail($"{entityName} cannot be deleted because it is referenced by other tables."));

            // Hard delete
            _context.Remove(entry);

            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Ok(null, $"{entityName} permanently deleted."));
        }
    }

    public static class DbContextDeleteExtensions
    {
        public static bool HasDependenciesMethod(this DbContext context, Type type, int id)
        {
            var method = typeof(SaudaDbContext)
                .GetMethod("HasDependencies")
                .MakeGenericMethod(type);

            return (bool)method.Invoke(context, new object[] { id });
        }
    }
}
