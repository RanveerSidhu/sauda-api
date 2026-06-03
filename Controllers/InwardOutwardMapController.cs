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
    public class InwardOutwardMapController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        public class MapRequest
        {
            public int OutwardId { get; set; }
            public List<MapItem> Items { get; set; } = new();
        }

        public class MapItem
        {
            public int InwardId { get; set; }
            public decimal QuantityUsed { get; set; }
        }

        [HttpPost("map")]
        
        public async Task<IActionResult> MapOutward([FromBody] MapRequest request)
        {
            var outward = await _context.Outward.FindAsync(request.OutwardId);
            if (outward == null)
                return BadRequest("Invalid outward.");

            decimal totalUsed = request.Items.Sum(i => i.QuantityUsed);

            if (totalUsed != outward.Quantity)
                return BadRequest("Total mapped quantity must equal the outward quantity.");

            foreach (var item in request.Items)
            {
                var inward = await _context.Inward.FindAsync(item.InwardId);
                if (inward == null)
                    return BadRequest($"Invalid inward: {item.InwardId}");

                // Validate available inward qty
                var alreadyUsed = await _context.InwardOutwardMaps
                    .Where(x => x.InwardId == item.InwardId)
                    .SumAsync(x => (decimal?)x.QuantityUsed) ?? 0;

                var available = inward.Quantity - alreadyUsed;

                if (item.QuantityUsed > available)
                    return BadRequest($"Cannot use {item.QuantityUsed}. Only {available} available from Inward {item.InwardId}.");

                _context.InwardOutwardMaps.Add(new InwardOutwardMap
                {
                    InwardId = item.InwardId,
                    OutwardId = outward.OutwardId,
                    QuantityUsed = item.QuantityUsed
                });
            }

            await _context.SaveChangesAsync();
            return Ok("Outward mapped successfully.");
        }

    }
}
