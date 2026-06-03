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
    public class OutwardController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        // ✅ GET ALL OUTWARD
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var data = await _context.Outward
                .Include(x => x.Product)
                .Include(x => x.Party)
                .OrderByDescending(x => x.OutwardId)
                .ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }

        // ✅ CREATE OUTWARD (PENDING)
        [HttpPost]

        public async Task<IActionResult> Create([FromBody] OutwardRequest request)
        {
            if (request.Quantity <= 0)
                return BadRequest("Quantity must be greater than zero.");

            var userId = (int)_context.GetLoggedInUserId();
            if (userId == 0) return BadRequest("Invalid user.");

            if (request.Mappings == null || request.Mappings.Count == 0)
                return BadRequest("No inward selected.");

            using var tx = await _context.Database.BeginTransactionAsync();

            var newOutwardNo = (await _context.Outward.MaxAsync(x => (int?)x.OutwardNo) ?? 0) + 1;

            var outward = new Outward
            {
                OutwardNo = newOutwardNo ,
                ProductId = request.ProductId,
                PartyId = request.PartyId,
                Quantity = request.Quantity,
                Rate = request.Rate,
                OutwardDate = request.OutwardDate,
                Remarks = request.Remarks,
                Status = "Pending",
                CreatedByUserId = userId,
                CreatedOn = DateTime.Now
            };

            _context.Outward.Add(outward);
            await _context.SaveChangesAsync();

            var inwardIds = request.Mappings.Select(x => x.InwardId).ToList();

            var inwards = await _context.Inward
                .Where(x => inwardIds.Contains(x.InwardId))
                .ToListAsync();

            var inwardUsage = await _context.InwardOutwardMaps
                .Where(x => inwardIds.Contains(x.InwardId))
                .GroupBy(x => x.InwardId)
                .Select(g => new { InwardId = g.Key, Used = g.Sum(x => x.QuantityUsed) })
                .ToDictionaryAsync(x => x.InwardId, x => x.Used);

            var mapEntities = new List<InwardOutwardMap>();
            decimal totalUsed = 0;

            foreach (var map in request.Mappings)
            {
                var inward = inwards.FirstOrDefault(i => i.InwardId == map.InwardId);
                if (inward == null)
                    return BadRequest($"Invalid inward {map.InwardId}");

                var used = inwardUsage.ContainsKey(inward.InwardId) ? inwardUsage[inward.InwardId] : 0;
                var available = inward.Quantity - used;

                if (map.Qty  <= 0)
                    return BadRequest("Quantity must be greater than zero.");

                if (map.Qty > available)
                    return BadRequest($"Inward {inward.InwardId} has only {available} available.");

                mapEntities.Add(new InwardOutwardMap
                {
                    InwardId = inward.InwardId,
                    OutwardId = outward.OutwardId,
                    QuantityUsed = map.Qty
                });

                totalUsed += map.Qty;
            }

            if (totalUsed != request.Quantity)
                return BadRequest("Total inward quantities must match outward quantity.");

            _context.InwardOutwardMaps.AddRange(mapEntities);
            await _context.SaveChangesAsync();
            await tx.CommitAsync();

            return Ok(ApiResponse.Ok(outward));
        }






        // ✅ APPROVE OUTWARD (WITH STOCK CHECK)
        [HttpPut("approve/{id}")]

        public async Task<IActionResult> Approve(int id, [FromBody] string? statusRemarks)
        {
            var tempUserID = _context.GetLoggedInUserId();
            var outward = await _context.Outward.FindAsync(id);
            if (outward == null)
                return NotFound("Outward not found.");

            if (outward.Status == "Approved")
                return BadRequest("Already approved.");

            outward.Status = "Approved";
            outward.ApprovedByUserId = tempUserID;
            outward.ApprovedOn = DateTime.Now;
            outward.StatusRemarks = statusRemarks;

            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(outward));
        }


        // ✅ REJECT OUTWARD
        [HttpPut("reject/{id}")]
        public async Task<IActionResult> Reject(int id, [FromBody] string? statusRemarks)
        {
            var tempUserID = _context.GetLoggedInUserId();
            var data = await _context.Outward.FindAsync(id);
            if (data == null)
                return NotFound();

            data.Status = "Rejected";
            data.ApprovedByUserId = tempUserID;
            data.ApprovedOn = DateTime.Now;
            data.StatusRemarks = statusRemarks;

            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(data));
        }
        [HttpGet("detail/{id}")]
        public async Task<IActionResult> Detail(int id)
        {
            var outward = await _context.Outward
                .Include(x => x.Party)
                .Include(x => x.Product)
                .FirstOrDefaultAsync(x => x.OutwardId == id);

            if (outward == null)
                return NotFound();

            var mapped = await _context.InwardOutwardMaps
                .Where(x => x.OutwardId == id)
                .Include(x => x.Inward)
                .Select(x => new
                {
                    x.InwardId,
                    x.QuantityUsed,
                    x.Inward.InwardDate,
                    x.Inward.BillNo
                })
                .ToListAsync();

            return Ok(new
            {
                outward.OutwardId,
                Product = outward.Product.ProductName,
                Party = outward.Party.PartyName,
                outward.Quantity,
                outward.Remarks,
                outward.Status,
                outward.CreatedByUserId,
                outward.CreatedOn,
                outward.ApprovedByUserId,
                outward.ApprovedOn,
                Mappings = mapped
            });
        }
        [HttpGet("filter")]
        public async Task<IActionResult> Filter(int? productId, int? partyId, DateTime? fromDate, DateTime? toDate)
        {
            var query = _context.Outward
                .Include(x => x.Party)
                .Include(x => x.Product)
                .AsQueryable();

            if (productId.HasValue)
                query = query.Where(x => x.ProductId == productId);

            if (partyId.HasValue)
                query = query.Where(x => x.PartyId == partyId);

            if (fromDate.HasValue)
                query = query.Where(x => x.OutwardDate >= fromDate);

            if (toDate.HasValue)
                query = query.Where(x => x.OutwardDate <= toDate);

            return Ok(await query.OrderByDescending(x => x.OutwardId).ToListAsync());
        }

    }
}
