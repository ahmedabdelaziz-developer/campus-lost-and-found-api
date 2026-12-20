using CampusLostFoundAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusLostFoundAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<Admin> Admins { get; set; }
        public DbSet<FoundItem> FoundItems { get; set; }
        public DbSet<ItemClaim> ItemClaims { get; set; }
        public DbSet<LostItemReport> LostItemReports { get; set; }
    }
}
