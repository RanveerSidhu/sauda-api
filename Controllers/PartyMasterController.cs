using GALerp_API.Data;
using GALerp_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography.X509Certificates;

namespace GALerp_API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class PartyMasterController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        // ✅ GET ALL PARTIES
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? partyName, [FromQuery] string? showActive)
        {
            var query = _context.PartyMaster
                .Include(x => x.PartyType)
                .Include(x => x.City)
                .ThenInclude(c => c.State)
                .ThenInclude(s => s.Country)
                 .AsQueryable();

            if (!string.IsNullOrWhiteSpace(partyName))
            {
                query = query.Where(x => x.PartyName.Contains(partyName));
            }
                   

            if (!string.IsNullOrWhiteSpace(showActive) && showActive != "All")
            {
                query = query.Where(x => x.IsActive == (showActive == "Active"));
            }

            var data = await query.OrderBy(x => x.PartyName).ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }
      
        // ✅ GET PARTY BY ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var data = await _context.PartyMaster
                .Include(x => x.PartyType)
                .Include(x => x.City)
                    .ThenInclude(c => c.State)
                        .ThenInclude(s => s.Country)
                .FirstOrDefaultAsync(x => x.PartyId == id);

            if (data == null)
                return NotFound();

            return Ok(ApiResponse.Ok(data));
        }

        // ✅ CREATE PARTY
        [HttpPost]
        public async Task<IActionResult> Create(PartyMaster model)
        {
            
            model.IsActive = true;

            _context.PartyMaster.Add(model);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Ok(model));
        }

        // ✅ UPDATE PARTY
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, PartyMaster model)
        {
            var data = await _context.PartyMaster.FindAsync(id);
            if (data == null)
                return NotFound();

            data.PartyName = model.PartyName;
            data.PartyTypeId = model.PartyTypeId;
            data.CityId = model.CityId;

            data.ContactPerson = model.ContactPerson;
            data.Mobile = model.Mobile;
            data.AlternateMobile = model.AlternateMobile;
            data.Email = model.Email;
            data.Address = model.Address;

            data.GSTNo = model.GSTNo;
            data.PANNo = model.PANNo;
            data.OpeningBalance = model.OpeningBalance;
            data.BalanceType = model.BalanceType;

            data.IsActive = model.IsActive;
            
            

            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(data));
        }

       
    }
}
