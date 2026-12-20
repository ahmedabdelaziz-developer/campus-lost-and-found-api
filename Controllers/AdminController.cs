using CampusLostFoundAPI.Data;
using CampusLostFoundAPI.Models;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace CampusLostFoundAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _env;
        private readonly ILogger<AdminController> _logger;

        public AdminController(
            AppDbContext context,
            IConfiguration configuration,
            IWebHostEnvironment env,
            ILogger<AdminController> logger)
        {
            _context = context;
            _configuration = configuration;
            _env = env;
            _logger = logger;
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginDto? dto)
        {
            if (dto == null)
            {
                _logger.LogWarning("Login failed: DTO was null.");
                return Unauthorized(new { message = "Empty or invalid JSON body.", reason = "null_dto" });
            }

            var username = (dto.Username ?? string.Empty).Trim();
            var password = (dto.Password ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                _logger.LogWarning("Login failed: missing username or password. RawUsername='{RawUser}'", dto.Username);
                return Unauthorized(new
                {
                    message = "Invalid username or password.",
                    reason = "missing_credentials",
                    receivedUsername = dto.Username
                });
            }

            var admin = await _context.Admins
                .FirstOrDefaultAsync(a => a.Username == username);

            if (admin == null)
            {
                _logger.LogWarning("Login failed: user '{Username}' not found.", username);
                return Unauthorized(new
                {
                    message = "Invalid username or password.",
                    reason = "user_not_found",
                    searchedUsername = username
                });
            }

            var storedPassword = (admin.PasswordHash ?? string.Empty).Trim();
            if (!string.Equals(storedPassword, password, StringComparison.Ordinal))
            {
                _logger.LogWarning(
                    "Login failed: password mismatch for '{Username}'. StoredLen={StoredLen}, InputLen={InputLen}",
                    username,
                    storedPassword.Length,
                    password.Length);

                return Unauthorized(new
                {
                    message = "Invalid username or password.",
                    reason = "password_mismatch",
                    username = admin.Username,
                    storedLength = storedPassword.Length,
                    inputLength = password.Length
                });
            }

            var token = GenerateJwtToken(admin);
            _logger.LogInformation("Login succeeded for '{Username}'.", admin.Username);

            return Ok(new
            {
                token,
                username = admin.Username,
                adminId = admin.AdminId
            });
        }

        [Authorize]
        [HttpPost("add-admin")]
        public async Task<IActionResult> AddAdmin([FromBody] AddAdminDto dto)
        {
            var username = dto.Username.Trim();
            var password = dto.Password.Trim();

            var exists = await _context.Admins
                .AnyAsync(a => a.Username == username);

            if (exists)
                return Conflict("Admin username already exists.");

            var admin = new Admin
            {
                Username = username,
                PasswordHash = password,
                CreatedAt = DateTime.UtcNow
            };

            _context.Admins.Add(admin);
            await _context.SaveChangesAsync();

            return Ok(new { admin.AdminId, admin.Username });
        }

        [Authorize]
        [HttpGet("claims")]
        public async Task<IActionResult> GetClaims()
        {
            var claims = await _context.ItemClaims
                .OrderByDescending(c => c.ClaimId)
                .ToListAsync();

            return Ok(claims);
        }

        [Authorize]
        [HttpPost("post-found-item")]
        public async Task<IActionResult> PostFoundItem([FromForm] PostFoundItemDto dto)
        {
            if (dto.AnimeImage == null || dto.AnimeImage.Length == 0)
                return BadRequest("Image file is required.");

            var imageUrl = await SaveUploadAsync(dto.AnimeImage);

            var item = new FoundItem
            {
                ItemName = dto.ItemName,
                Description = dto.Description,
                DateFound = dto.DateFound ?? DateTime.UtcNow,
                AnimeImageUrl = imageUrl,
                IsClaimed = false,
                CreatedAt = DateTime.UtcNow
            };

            _context.FoundItems.Add(item);
            await _context.SaveChangesAsync();

            return Ok(item);
        }

        [Authorize]
        [HttpPost("update-found-item")]
        public async Task<IActionResult> UpdateFoundItem([FromForm] UpdateFoundItemDto dto)
        {
            var item = await _context.FoundItems.FindAsync(dto.ItemId);
            if (item == null)
                return NotFound("Found item not found.");

            if (!string.IsNullOrWhiteSpace(dto.ItemName))
                item.ItemName = dto.ItemName;

            if (!string.IsNullOrWhiteSpace(dto.Description))
                item.Description = dto.Description;

            if (dto.AnimeImage != null && dto.AnimeImage.Length > 0)
                item.AnimeImageUrl = await SaveUploadAsync(dto.AnimeImage);

            await _context.SaveChangesAsync();
            return Ok(item);
        }

        private async Task<string> SaveUploadAsync(IFormFile file)
        {
            var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
            var uploadsDir = Path.Combine(webRoot, "uploads");
            Directory.CreateDirectory(uploadsDir);

            var safeFileName = $"{Guid.NewGuid()}_{Path.GetFileName(file.FileName)}";
            var fullPath = Path.Combine(uploadsDir, safeFileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            return $"/uploads/{safeFileName}";
        }

        private string GenerateJwtToken(Admin admin)
        {
            var jwtSection = _configuration.GetSection("Jwt");
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection["Key"]!));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, admin.Username),
                new Claim(ClaimTypes.NameIdentifier, admin.AdminId.ToString()),
                new Claim(ClaimTypes.Name, admin.Username),
                new Claim(ClaimTypes.Role, "Admin")
            };

            var token = new JwtSecurityToken(
                issuer: jwtSection["Issuer"],
                audience: jwtSection["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(12),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

    public class LoginDto
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class AddAdminDto
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }

    public class PostFoundItemDto
    {
        public string ItemName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public DateTime? DateFound { get; set; }
        public IFormFile? AnimeImage { get; set; }
    }

    public class UpdateFoundItemDto
    {
        public int ItemId { get; set; }
        public string? ItemName { get; set; }
        public string? Description { get; set; }
        public IFormFile? AnimeImage { get; set; }
    }
}