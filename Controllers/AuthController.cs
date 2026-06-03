using GALerp_API.Data;
using GALerp_API.Models;
using GALerp_API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace GALerp_API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController(SaudaDbContext context, JwtService jwtService, IConfiguration config) : ControllerBase
    {
        private readonly SaudaDbContext _context = context;
        private readonly JwtService _jwtService = jwtService;
        private readonly IConfiguration _config = config;

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var hash = HashPassword(request.Password);

            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == request.Username
                                        && u.PasswordHash == hash);

            if (user == null)
                return Unauthorized(ApiResponse.Fail("Invalid username or password"));
            if (!user.IsActive)
                return Unauthorized(ApiResponse.Fail("User is not active."));

            var accessToken = _jwtService.GenerateAccessToken(user);

            var refreshRaw = _jwtService.GenerateRefreshTokenString();
            var refreshHash = JwtService.HashToken(refreshRaw);

            var refresh = new RefreshToken
            {
                UserId = user.UserId,
                TokenHash = refreshHash,
                ExpiresOn = DateTime.UtcNow.AddDays(30),
                CreatedOn = DateTime.UtcNow,
                CreatedByIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? ""
            };

            _context.RefreshTokens.Add(refresh);
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Ok(new
            {
                AccessToken = accessToken,
                RefreshToken = refreshRaw
            }));
        }


        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<IActionResult> Refresh([FromBody] RefreshRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.RefreshToken))
                return BadRequest(ApiResponse.Fail("Refresh token required"));

            var incomingHash = JwtService.HashToken(req.RefreshToken);
            var stored = await _context.RefreshTokens
                .FirstOrDefaultAsync(r => r.TokenHash == incomingHash);

            if (stored == null || stored.IsRevoked || stored.ExpiresOn < DateTime.UtcNow)
                return Unauthorized(ApiResponse.Fail("Invalid or expired refresh token"));

            var user = await _context.Users.FindAsync(stored.UserId);
            if (user == null || !user.IsActive)
                return Unauthorized(ApiResponse.Fail("User not found or inactive"));

            // rotate: revoke old
            stored.IsRevoked = true;
            stored.RevokedOn = DateTime.UtcNow;

            // create new refresh token
            var newRaw = _jwtService.GenerateRefreshTokenString();
            var newHash = JwtService.HashToken(newRaw);

            stored.ReplacedByToken = newHash;

            var newRefresh = new RefreshToken
            {
                UserId = user.UserId,
                TokenHash = newHash,
                ExpiresOn = DateTime.UtcNow.AddDays(int.Parse(_config["JwtSettings:RefreshDays"] ?? "30")),
                CreatedOn = DateTime.UtcNow,
                CreatedByIp = HttpContext.Connection.RemoteIpAddress?.ToString() ?? ""
            };

            _context.RefreshTokens.Add(newRefresh);
            await _context.SaveChangesAsync();

            var newAccess = _jwtService.GenerateAccessToken(user);

            return Ok(ApiResponse.Ok(new
            {
                AccessToken = newAccess,
                RefreshToken = newRaw,
                ExpiresIn = int.Parse(_config["JwtSettings:ExpiryMinutes"] ?? "60") * 60
            }));
        }

        [HttpPost("revoke")]
        public async Task<IActionResult> Revoke([FromBody] RevokeRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.RefreshToken))
                return BadRequest(ApiResponse.Fail("Refresh token required"));

            var hash = JwtService.HashToken(req.RefreshToken);
            var r = await _context.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash);
            if (r == null) return NotFound(ApiResponse.Fail("Token not found"));

            r.IsRevoked = true;
            r.RevokedOn = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(ApiResponse.Ok(null, "Refresh token revoked"));
        }

        // small helper for hashing password (reuse your existing logic)
        private static string HashPassword(string password)
        {
            using var sha = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(password);
            var hash = sha.ComputeHash(bytes);
            return Convert.ToBase64String(hash);
        }


        [HttpGet]
        public IActionResult GetMenuTree()
        {
            var menus = _context.MenuMaster
                .Where(m => m.IsActive)
                .OrderBy(m => m.SortOrder)
                .ToList();

            var tree = BuildTree(null, menus);
            return Ok(tree);
        }

        private List<MenuMaster> BuildTree(int? parentId, List<MenuMaster> all)
        {
            return all
                .Where(m => m.ParentMenuId == parentId)
                .OrderBy(m => m.SortOrder)
                .Select(m => new MenuMaster
                {
                    MenuId = m.MenuId,
                    Name = m.Name,
                    Route = m.Route,
                    Icon = m.Icon,
                    Children = BuildTree(m.MenuId, all)
                })
                .ToList();
        }


    }

    // DTOs
    public class LoginRequest { public string Username { get; set; } = string.Empty; public string Password { get; set; } = string.Empty; }
    public class RefreshRequest { public string RefreshToken { get; set; } = string.Empty; }
    public class RevokeRequest { public string RefreshToken { get; set; } = string.Empty; }



}
