using GALerp_API.Data;
using GALerp_API.Models;
using GALerp_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace GALerp_API.Controllers
{

    [Route("api/[controller]")]
    [ApiController]
    public class UsersController(SaudaDbContext context) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;


        // ✅ GET ALL USERS
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> GetAll([FromQuery] string? userName, [FromQuery] string? role, [FromQuery] string? showActive)
        {

            var query = _context.Users.AsQueryable();


            if (!string.IsNullOrWhiteSpace(userName))
            {
                query = query.Where(x => x.Username.Contains(userName));
            }
            if (!string.IsNullOrWhiteSpace(role)&& role != "All" )
            {
                query = query.Where(x => x.Role.Contains(role));
            }

            if (!string.IsNullOrWhiteSpace(showActive) && showActive != "All")
            {
                query = query.Where(x => x.IsActive == (showActive == "Active"));
            }

            var data = await query.OrderBy(x => x.Username).ToListAsync();

            return Ok(ApiResponse.Ok(data));
        }

        // ✅ GET USER BY ID
        [HttpGet("{id}")]
        [Authorize]
        public async Task<IActionResult> GetById(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            return Ok(ApiResponse.Ok(user));
        }

        // ✅ CREATE USER
        [HttpPost]
        [Authorize]
        
        public async Task<IActionResult> Create(User model)
        {
            
            model.IsActive = true;

            // ✅ Hash Password
            model.PasswordHash = HashPassword(model.PasswordHash);

            _context.Users.Add(model);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Ok(model));
        }

        // ✅ UPDATE USER
        [HttpPut("{id}")]
        [Authorize]
        public async Task<IActionResult> Update(int id, User model)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                return NotFound();

            user.FullName = model.FullName;
            user.Username = model.Username;
            user.Role = model.Role;
            user.IsActive = model.IsActive;

            if (!string.IsNullOrEmpty(model.PasswordHash))
                user.PasswordHash = HashPassword(model.PasswordHash);


            await _context.SaveChangesAsync();
            return Ok(ApiResponse.Ok(user));
        }

        // ✅ PASSWORD HASH METHOD
        private static string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(password)));
        }
    }
}
