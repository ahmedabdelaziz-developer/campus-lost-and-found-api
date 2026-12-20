using CampusLostFoundAPI.Data;
using CampusLostFoundAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusLostFoundAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PublicController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public PublicController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        [HttpGet("found-items")]
        public async Task<IActionResult> GetFoundItems()
        {
            var items = await _context.FoundItems
                .Where(x => !x.IsClaimed)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();
            return Ok(items);
        }

        [HttpPost("claim-item")]
        public async Task<IActionResult> ClaimItem([FromBody] ItemClaim claim)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var item = await _context.FoundItems.FindAsync(claim.ItemId);
            if (item == null)
                return NotFound("Found item does not exist.");

            if (item.IsClaimed)
                return Conflict("This item has already been claimed.");

            _context.ItemClaims.Add(claim);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Claim submitted successfully!" });
        }

        [HttpPost("report-lost")]
        public async Task<IActionResult> ReportLostItem(
            [FromForm] string fullName,
            [FromForm] string faculty,
            [FromForm] string yearOfStudy,
            [FromForm] string lostItemName,
            [FromForm] string description,
            [FromForm] string mobileNumber,
            IFormFile? oldPhoto)
        {
            string? photoPath = null;

            if (oldPhoto != null && oldPhoto.Length > 0)
            {
                var webRoot = _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
                var uploadsFolder = Path.Combine(webRoot, "uploads");
                Directory.CreateDirectory(uploadsFolder);

                var safeFileName = Path.GetFileName(oldPhoto.FileName);
                var uniqueFileName = $"{Guid.NewGuid()}_{safeFileName}";
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await oldPhoto.CopyToAsync(stream);
                }
                photoPath = $"/uploads/{uniqueFileName}";
            }

            var report = new LostItemReport
            {
                FullName = fullName.Trim(),
                Faculty = faculty.Trim(),
                YearOfStudy = yearOfStudy.Trim(),
                LostItemName = lostItemName.Trim(),
                Description = description.Trim(),
                MobileNumber = mobileNumber.Trim(),
                OldPhotoUrl = photoPath
            };

            _context.LostItemReports.Add(report);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Lost item report submitted for admin review." });
        }
    }
}