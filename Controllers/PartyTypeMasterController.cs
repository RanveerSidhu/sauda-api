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
    public class PartyTypeMasterController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        // ✅ GET ALL
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? partyTypeName, [FromQuery] string? showActive)
        {
            var query = _context.PartyTypeMaster.AsQueryable();

            if (!string.IsNullOrWhiteSpace(partyTypeName))
            {
                query = query.Where(x => x.PartyTypeName.Contains(partyTypeName));
            }

            if (!string.IsNullOrWhiteSpace(showActive) && showActive != "All")
                query = query.Where(x => x.IsActive == (showActive == "Active"));


            var data = await query.OrderBy(x => x.PartyTypeName).ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }

        // ✅ GET BY ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var data = await _context.PartyTypeMaster.FindAsync(id);
            if (data == null)
                return NotFound();

            return Ok(ApiResponse.Ok(data));
        }

        // ✅ CREATE
        [HttpPost]
        public async Task<IActionResult> Create(PartyTypeMaster model)
        {

            model.IsActive = true;

            _context.PartyTypeMaster.Add(model);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Ok(model));
        }

        // ✅ UPDATE
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, PartyTypeMaster model)
        {
            var data = await _context.PartyTypeMaster.FindAsync(id);
            if (data == null)
                return NotFound();

            data.PartyTypeName = model.PartyTypeName;
            data.Description = model.Description;
            data.IsActive = model.IsActive;



            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(data));
        }


    }
}
