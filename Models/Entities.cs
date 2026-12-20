using System.ComponentModel.DataAnnotations;

namespace CampusLostFoundAPI.Models
{
    public class Admin
    {
        [Key] public int AdminId { get; set; }
        [Required] public string Username { get; set; } = string.Empty;
        [Required] public string PasswordHash { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class FoundItem
    {
        [Key] public int ItemId { get; set; }
        [Required] public string ItemName { get; set; } = string.Empty;
        public string? Description { get; set; }
        [Required] public DateTime DateFound { get; set; }
        [Required] public string AnimeImageUrl { get; set; } = string.Empty;
        public bool IsClaimed { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    public class ItemClaim
    {
        [Key] public int ClaimId { get; set; }
        [Required] public int ItemId { get; set; }
        [Required] public string FullName { get; set; } = string.Empty;
        [Required] public string MobileNumber { get; set; } = string.Empty;
        public DateTime? DateLost { get; set; }
        [Required] public string ItemDescription { get; set; } = string.Empty;
        [Required] public string Faculty { get; set; } = string.Empty;
        [Required] public string YearOfStudy { get; set; } = string.Empty;
        public DateTime SubmittedAt { get; set; } = DateTime.Now;
    }

    public class LostItemReport
    {
        [Key] public int ReportId { get; set; }
        [Required] public string FullName { get; set; } = string.Empty;
        [Required] public string Faculty { get; set; } = string.Empty;
        [Required] public string YearOfStudy { get; set; } = string.Empty;
        [Required] public string LostItemName { get; set; } = string.Empty;
        [Required] public string Description { get; set; } = string.Empty;
        [Required] public string MobileNumber { get; set; } = string.Empty;
        public string? OldPhotoUrl { get; set; }
        public DateTime SubmittedAt { get; set; } = DateTime.Now;
    }
}
