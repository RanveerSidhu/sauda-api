using GALerp_API.Data;
using GALerp_API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace GALerp_API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class InwardController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;
        public class FilterRequest
        {
            public DateTime? Date { get; set; }
            public string? PartyName { get; set; }
            public string? Product { get; set; }
            public string? Remarks { get; set; }
        }

        // ✅ GET ALL INWARD
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] FilterRequest filter)
        {
            var query = _context.Inward
                .Include(x => x.Product)
                .Include(x => x.Party)
                .AsQueryable();

            if (filter.Date.HasValue)
                query = query.Where(x => x.InwardDate == filter.Date);

            if (!string.IsNullOrWhiteSpace(filter.PartyName))
                query = query.Where(x => x.Party.PartyName.Contains(filter.PartyName));

            if (!string.IsNullOrWhiteSpace(filter.Product))
                query = query.Where(x => x.Product.ProductName.Contains(filter.Product));

            if (!string.IsNullOrWhiteSpace(filter.Remarks))
                query = query.Where(x => x.Remarks.Contains(filter.Remarks));

            var data = await query.OrderByDescending(x => x.InwardId).ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }
        // ✅ CREATE INWARD ENTRY
        [HttpPost]
            // modify as you want
        public async Task<IActionResult> Create([FromBody] InwardRequest request)
        {
            // Empty validations
            if (request.Quantity <= 0)
                return BadRequest("Quantity must be greater than zero.");
            if (request.Rate <= 0)
                return BadRequest("Rate must be greater than zero.");

            // Duplicate Bill Check for same party
            bool duplicateBill = await _context.Inward
                .AnyAsync(x => x.PartyId == request.PartyId
                            && x.BillNo == request.BillNo
                            && x.Status != "Rejected");

            if (duplicateBill)
                return BadRequest("Bill No already exists for this party.");

            var tempUserID = (int)_context.GetLoggedInUserId();
            if (tempUserID == 0)
                return BadRequest("Invalid user.");

            var newInwardNo = (await _context.Inward.MaxAsync(x => (int?)x.InwardNo) ?? 0) + 1;



            var inward = new Inward
            {
                InwardDate = request.InwardDate,
                ProductId = request.ProductId,
                PartyId = request.PartyId,
                Quantity = request.Quantity,
                Rate = request.Rate,
                BillNo = request.BillNo,
                BillDate = request.BillDate,
                Status = "Pending",
                CreatedByUserId = tempUserID,
                CreatedOn = DateTime.Now,
                Remarks = request.Remarks,
                InwardNo = newInwardNo
            };

            _context.Inward.Add(inward);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Ok(inward));
        }


        // ✅ APPROVE INWARD (ADMIN ONLY)
        [HttpPut("approve/{id}")]
        
        public async Task<IActionResult> Approve(int id, [FromBody] string? statusRemarks)
        {
            var tempUserID = _context.GetLoggedInUserId();
            var inward = await _context.Inward.FindAsync(id);
            if (inward == null)
                return NotFound();

            if (inward.Status == "Approved")
                return BadRequest("Already approved.");

            inward.Status = "Approved";
            inward.ApprovedByUserId = tempUserID;
            inward.ApprovedOn = DateTime.Now;
            inward.StatusRemarks = statusRemarks;

            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(inward));
        }


        // ✅ REJECT INWARD
        [HttpPut("reject/{id}")]
        
        public async Task<IActionResult> Reject(int id, [FromBody] string? statusRemarks)
        {
            var tempUserID = _context.GetLoggedInUserId();
            var data = await _context.Inward.FindAsync(id);
            if (data == null)
                return NotFound();

            data.Status = "Rejected";
            data.ApprovedByUserId = tempUserID;
            data.ApprovedOn = DateTime.Now;
            data.StatusRemarks = statusRemarks;

            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(data));
        }
        [HttpGet("available")]
        public async Task<IActionResult> GetAvailableInward(int selectedProductId, string? term)
        {
            var inwardList = await _context.Inward
                .Where(x => x.ProductId == selectedProductId && x.Status == "Approved" && x.InwardNo.ToString().Contains(term))
                .Include(x => x.Party).Include(x=> x.Product)
                .OrderBy(x => x.InwardDate)
                .ToListAsync();

            var mapped = await _context.InwardOutwardMaps
                .Where(x => inwardList.Select(i => i.InwardId).Contains(x.InwardId))
                .GroupBy(x => x.InwardId)
                .Select(g => new
                {
                    InwardId = g.Key,
                    UsedQty = g.Sum(x => x.QuantityUsed)
                })
                .ToListAsync();

            var result =
                inwardList.Select(inward =>
                {
                    var used = mapped.FirstOrDefault(m => m.InwardId == inward.InwardId)?.UsedQty ?? 0;
                    var available = inward.Quantity - used;

                    return new
                    {
                        inward.InwardId,
                        inward.InwardNo,
                        inward.InwardDate,
                        inward.Quantity,
                        UsedQuantity = used,
                        AvailableQuantity = available,
                        inward.Rate,
                        inward.Amount,
                        inward.BillNo,
                        inward.Party?.PartyName,
                        inward.Product?.ProductName
                    };
                })
                .Where(x => x.AvailableQuantity > 0)  // Only show remaining stock
                .ToList();


            return Ok(ApiResponse.Ok(result));
        }

        [HttpGet("validate-mapping")]
        public async Task<IActionResult> ValidateMapping(int inwardId, decimal quantity)
        {
            var inward = await _context.Inward.FindAsync(inwardId);
            if (inward == null)
                return BadRequest("Invalid inward.");

            var used = await _context.InwardOutwardMaps
                .Where(x => x.InwardId == inwardId)
                .SumAsync(x => (decimal?)x.QuantityUsed) ?? 0;

            var available = inward.Quantity - used;

            if (quantity > available)
                return BadRequest($"Only {available} quantity available.");

            return Ok(new
            {
                Message = "Valid",
                AvailableQuantity = available
            });
        }
        [HttpGet("filter")]
        public async Task<IActionResult> Filter(int? partyId, int? productId, DateTime? fromDate, DateTime? toDate)
        {
            var query = _context.Inward
                .Include(x => x.Party)
                .Include(x => x.Product)
                .AsQueryable();

            if (partyId.HasValue)
                query = query.Where(x => x.PartyId == partyId.Value);

            if (productId.HasValue)
                query = query.Where(x => x.ProductId == productId.Value);

            if (fromDate.HasValue)
                query = query.Where(x => x.InwardDate >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(x => x.InwardDate <= toDate.Value);

            var list = await query
                .OrderByDescending(x => x.InwardId)
                .ToListAsync();

            return Ok(ApiResponse.Ok(list)); ;
        }
        [HttpGet("detail/{id}")]
        public async Task<IActionResult> Detail(int id)
        {
            var inward = await _context.Inward
                .Include(x => x.Party)
                .Include(x => x.Product)
                .FirstOrDefaultAsync(x => x.InwardId == id);

            if (inward == null)
                return NotFound();

            return Ok(new
            {
                inward.InwardId,
                Product = inward.Product.ProductName,
                Party = inward.Party.PartyName,
                inward.Quantity,
                inward.Rate,
                inward.Amount,
                inward.BillNo,
                inward.InwardDate,
                inward.Status,
                inward.CreatedByUserId,
                inward.CreatedOn,
                inward.ApprovedByUserId,
                inward.ApprovedOn
            });
        }


    }
}
