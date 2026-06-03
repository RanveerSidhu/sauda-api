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
    public class CountryMasterController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? countryCode, [FromQuery] string? countryName, [FromQuery] string? showActive)
        {
            var query = _context.CountryMaster.AsQueryable();

            if (!string.IsNullOrWhiteSpace(countryCode))
            {
                query = query.Where(x => x.CountryCode.Contains(countryCode));
            }

            if (!string.IsNullOrWhiteSpace(countryName))
            {
                query = query.Where(x => x.CountryName.Contains(countryName));
            }

            if (!string.IsNullOrWhiteSpace(showActive) && showActive != "All")
                query = query.Where(x => x.IsActive == (showActive == "Active"));


            var data = await query.OrderBy(x => x.CountryName).ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }
              
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var data = await _context.CountryMaster.FindAsync(id);
            if (data == null) return NotFound();
            return Ok(ApiResponse.Ok(data));
        }

        [HttpPost]
        public async Task<IActionResult> Create(CountryMaster model)
        {

            model.IsActive = true;

            _context.CountryMaster.Add(model);
            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(model));
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, CountryMaster model)
        {
            var data = await _context.CountryMaster.FindAsync(id);
            if (data == null) return NotFound();

            data.CountryName = model.CountryName;
            data.CountryCode = model.CountryCode;
            data.IsActive = model.IsActive;




            await _context.SaveChangesAsync();


            return Ok(ApiResponse.Ok(data));
        }


    }
}
