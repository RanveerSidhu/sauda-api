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
    public class StockController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        [HttpGet("ledger/{productId}")]
        public async Task<IActionResult> GetLedger(int productId)
        {
            var inward = await _context.Inward
                .Where(x => x.ProductId == productId && x.Status == "Approved")
                .Select(x => new
                {
                    Date = x.InwardDate,
                    Type = "Inward",
                    Quantity = x.Quantity,
                    Party = x.Party!.PartyName
                })
                .ToListAsync();

            var outward = await _context.Outward
                .Where(x => x.ProductId == productId && x.Status == "Approved")
                .Select(x => new
                {
                    Date = x.OutwardDate,
                    Type = "Outward",
                    Quantity = x.Quantity * -1, // negative for ledger format
                    Party = x.Party!.PartyName
                })
                .ToListAsync();

            var ledger = inward
                .Concat(outward)
                .OrderBy(x => x.Date)
                .ToList();

            var totalInward = inward.Sum(x => x.Quantity);
            var totalOutward = outward.Sum(x => x.Quantity);
            var balance = totalInward + totalOutward; // outward is negative

            return Ok(new
            {
                ProductId = productId,
                TotalInward = totalInward,
                TotalOutward = Math.Abs(totalOutward),
                Balance = balance,
                Movements = ledger
            });
        }
        [HttpGet("product-stock")]
        public async Task<IActionResult> GetProductStock()
        {
            var products = await _context.Products.ToListAsync();

            var result = new List<object>();

            foreach (var p in products)
            {
                var inward = await _context.Inward
                    .Where(x => x.ProductId == p.ProductId && x.Status == "Approved")
                    .SumAsync(x => (decimal?)x.Quantity) ?? 0;

                var outward = await _context.Outward
                    .Where(x => x.ProductId == p.ProductId && x.Status == "Approved")
                    .SumAsync(x => (decimal?)x.Quantity) ?? 0;

                var balance = inward - outward;

                result.Add(new
                {
                    p.ProductId,
                    p.ProductName,
                    TotalInward = inward,
                    TotalOutward = outward,
                    Balance = balance
                });
            }

            return Ok(ApiResponse.Ok(result));;
        }
        [HttpGet("batch-stock/{productId}")]
        public async Task<IActionResult> GetBatchStock(int productId)
        {
            var Inward = await _context.Inward
                .Where(x => x.ProductId == productId && x.Status == "Approved")
                .Include(x => x.Party)
                .OrderBy(x => x.InwardDate)
                .ToListAsync();

            var maps = await _context.InwardOutwardMaps
                .Include(x => x.Outward)
                .Where(x => Inward.Select(i => i.InwardId).Contains(x.InwardId)
                       && x.Outward.Status == "Approved")
                .ToListAsync();

            var result = Inward.Select(inward =>
            {
                var used = maps.Where(m => m.InwardId == inward.InwardId)
                               .Sum(m => m.QuantityUsed);

                return new
                {
                    inward.InwardId,
                    inward.InwardDate,
                    inward.BillNo,
                    inward.Party.PartyName,
                    inward.Quantity,
                    UsedQuantity = used,
                    Available = inward.Quantity - used
                };
            });

            return Ok(ApiResponse.Ok(result));;
        }
        [HttpGet("party-stock/{partyId}")]
        public async Task<IActionResult> GetPartyStock(int partyId)
        {
            var inward = await _context.Inward
                .Where(x => x.PartyId == partyId && x.Status == "Approved")
                .Include(x => x.Product)
                .ToListAsync();

            var outward = await _context.Outward
                .Where(x => x.PartyId == partyId && x.Status == "Approved")
                .Include(x => x.Product)
                .ToListAsync();

            return Ok(new
            {
                PartyId = partyId,
                Inward = inward.Select(x => new {
                    x.InwardId,
                    x.InwardDate,
                    x.Product.ProductName,
                    x.Quantity
                }),
                Outward = outward.Select(x => new {
                    x.OutwardId,
                    x.OutwardDate,
                    x.Product.ProductName,
                    x.Quantity
                })
            });
        }
        [HttpGet("valuation/{productId}")]
        public async Task<IActionResult> GetStockValuation(int productId)
        {
            var Inward = await _context.Inward
                .Where(x => x.ProductId == productId && x.Status == "Approved")
                .ToListAsync();

            var maps = await _context.InwardOutwardMaps
                .Where(m => Inward.Select(i => i.InwardId).Contains(m.InwardId))
                .Include(m => m.Outward)
                .Where(m => m.Outward.Status == "Approved")
                .ToListAsync();

            // ensure these are declared as non-nullable decimals
            decimal totalQty = 0m;
            decimal totalValue = 0m;

            foreach (var inward in Inward)
            {
                // used can be nullable sum, so coalesce to 0
                var used = maps
                    .Where(m => m.InwardId == inward.InwardId)
                    .Sum(m => (decimal?)m.QuantityUsed) ?? 0m;

                // inward.Quantity should be decimal (non-null). If it's nullable, use ?? 0m
                var quantity = inward.Quantity; // or: inward.Quantity ?? 0m

                // inward.Rate is likely nullable (decimal?). Use 0 if missing.
                var rate = inward.Rate ?? 0m;

                var available = quantity - used;

                if (available < 0) available = 0m;

                totalQty += available;
                totalValue += available * rate; // both operands are decimal now
            }


            var averageRate = totalQty > 0 ? totalValue / totalQty : 0;

            return Ok(new
            {
                ProductId = productId,
                TotalQty = totalQty,
                TotalValue = totalValue,
                WeightedAverageRate = averageRate
            });
        }
        [HttpGet("dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            var totalProducts = await _context.Products.CountAsync();

            var totalInward = await _context.Inward
                .Where(x => x.Status == "Approved")
                .SumAsync(x => (decimal?)x.Quantity) ?? 0;

            var totalOutward = await _context.Outward
                .Where(x => x.Status == "Approved")
                .SumAsync(x => (decimal?)x.Quantity) ?? 0;

            var totalBalance = totalInward - totalOutward;

            var lowStockProducts = await _context.Products
                .Where(p =>
                    (_context.Inward.Where(i => i.ProductId == p.ProductId && i.Status == "Approved").Sum(i => (decimal?)i.Quantity) ?? 0)
                    -
                    (_context.Outward.Where(o => o.ProductId == p.ProductId && o.Status == "Approved").Sum(o => (decimal?)o.Quantity) ?? 0)
                    < p.MinStockQty
                )
                .Select(p => new { p.ProductId, p.ProductName })
                .ToListAsync();

            return Ok(new
            {
                TotalProducts = totalProducts,
                TotalStockValue = totalBalance,
                LowStock = lowStockProducts
            });
        }

    }
}
