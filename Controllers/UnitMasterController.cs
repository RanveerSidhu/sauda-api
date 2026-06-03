using GALerp_API.Data;
using GALerp_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GALerp_API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class UnitMasterController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        // ✅ GET ALL UNITS
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? unitName, [FromQuery] string? showActive)
        {
            var query = _context.UnitMaster.AsQueryable();
              

            if (!string.IsNullOrWhiteSpace(unitName))
            {
                query = query.Where(x => x.UnitName.Contains(unitName));
            }

           
            if (!string.IsNullOrWhiteSpace(showActive) && showActive != "All")
            {
                query = query.Where(x => x.IsActive == (showActive == "Active"));
            }

            var data = await query.OrderBy(x => x.UnitName).ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }
        // ✅ GET UNIT BY ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var unit = await _context.UnitMaster.FindAsync(id);
            if (unit == null)
                return NotFound();

            return Ok(ApiResponse.Ok(unit));
        }

        // ✅ CREATE NEW UNIT
        [HttpPost]
        public async Task<IActionResult> Create(UnitMaster model)
        {
            
            model.IsActive = true;

            _context.UnitMaster.Add(model);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Ok(model));
        }

        // ✅ UPDATE UNIT
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, UnitMaster model)
        {
            var unit = await _context.UnitMaster.FindAsync(id);
            if (unit == null)
                return NotFound();

            unit.UnitName = model.UnitName;
            unit.UnitDescription = model.UnitDescription;
            unit.IsActive = model.IsActive;
          

            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(unit));
        }

       
    }
}
