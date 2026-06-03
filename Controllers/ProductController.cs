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
    public class ProductController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;

        // ✅ GET ALL PRODUCTS
        [HttpGet]
        public async Task<IActionResult> GetAll([FromQuery] string? productName, [FromQuery] int? unitID, [FromQuery] string? showActive)
        {
            var query = _context.Products
                .Include(p => p.Unit)
                .AsQueryable();


            if (!string.IsNullOrWhiteSpace(productName))
            {
                query = query.Where(x => x.ProductName.Contains(productName));
            }

            if (unitID > 0)
            {
                query = query.Where(x => x.UnitId == unitID.Value);
            }

            if (!string.IsNullOrWhiteSpace(showActive) && showActive != "All")
            {
                query = query.Where(x => x.IsActive == (showActive == "Active"));
            }

            var data = await query.OrderBy(x => x.ProductName ).ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }
      
        // ✅ GET PRODUCT BY ID
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _context.Products
                .Include(p => p.Unit)
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null)
                return NotFound();

            return Ok(ApiResponse.Ok(product));
        }

        // ✅ CREATE PRODUCT
        [HttpPost]
        public async Task<IActionResult> Create(Product model)
        {
            
            model.IsActive = true;

            _context.Products.Add(model);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Ok(model));
        }

        // ✅ UPDATE PRODUCT
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, Product model)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            product.ProductName = model.ProductName;
            product.Category = model.Category;
            product.UnitId = model.UnitId;
            product.MinStockQty = model.MinStockQty;
            product.IsActive = model.IsActive;

            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(product));
        }

        
    }
}
