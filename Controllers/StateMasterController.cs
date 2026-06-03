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
    public class StateMasterController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? stateName, [FromQuery] int? countryId, [FromQuery] string? showActive)
        {
            var query = _context.StateMaster
                .Include(x => x.Country)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(stateName))
            {
                query = query.Where(x => x.StateName.Contains(stateName));
            }

            if (countryId > 0)
            {
                query = query.Where(x => x.CountryId == countryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(showActive) && showActive != "All")
            {
                query = query.Where(x => x.IsActive == (showActive == "Active"));
            }

            var data = await query.OrderBy(x => x.StateName).ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }
      
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var data = await _context.StateMaster
                .Include(x => x.Country)
                .FirstOrDefaultAsync(x => x.StateId == id);

            if (data == null) return NotFound();
            return Ok(ApiResponse.Ok(data));
        }

        [HttpPost]
        public async Task<IActionResult> Create(StateMaster model)
        {
            
            model.IsActive = true;

            _context.StateMaster.Add(model);
            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(model));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, StateMaster model)
        {
            var data = await _context.StateMaster.FindAsync(id);
            if (data == null) return NotFound();

            data.StateName = model.StateName;
            data.StateCode = model.StateCode;
            data.CountryId = model.CountryId;
            data.IsActive = model.IsActive;
            
            

            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(data));
        }

       
    }
}
