using Microsoft.EntityFrameworkCore;
using Geo.Infrastructure.Entities;

namespace Geo.Infrastructure
{
    public class AppDbContext : DbContext
    {
        public DbSet<GeocodingRequest> GeocodingRequests { get; set; }

        public AppDbContext(DbContextOptions<AppDbContext> opts) : base(opts) { }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<GeocodingRequest>(e =>
            {
                e.HasKey(x => x.Id);
                e.Property(x => x.Calle).HasMaxLength(250);
                e.Property(x => x.Ciudad).HasMaxLength(150);
                e.Property(x => x.Estado).HasMaxLength(50);
            });
        }
    }
}
