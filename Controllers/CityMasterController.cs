using GALerp_API.Data;
using GALerp_API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
namespace GALerp_API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]

    public class CityMasterController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? cityName, [FromQuery] int? stateId, [FromQuery] string? showActive)
        {
            var query = _context.CityMaster
                                .Include(x => x.State)
                                .ThenInclude(s => s.Country)
                                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(cityName))
            {
                query = query.Where(x => x.CityName.Contains(cityName));
            }

            if (stateId > 0)
            {
                query = query.Where(x => x.StateId == stateId.Value);
            }

            if (!string.IsNullOrWhiteSpace(showActive) && showActive != "All")
            {
                query = query.Where(x => x.IsActive == (showActive == "Active"));
            }

            var data = await query.OrderBy(x => x.CityName).ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var data = await _context.CityMaster
                .Include(x => x.State)
                .ThenInclude(s => s.Country)
                .FirstOrDefaultAsync(x => x.CityId == id);

            if (data == null) return NotFound();
            return Ok(ApiResponse.Ok(data));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CityMaster model)
        {

            model.IsActive = true;

            _context.CityMaster.Add(model);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Ok(model));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CityMaster model)
        {
            var data = await _context.CityMaster.FindAsync(id);
            if (data == null) return NotFound();

            data.CityName = model.CityName;
            data.StateId = model.StateId;
            data.IsActive = model.IsActive;



            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(data));
        }


    }
}
