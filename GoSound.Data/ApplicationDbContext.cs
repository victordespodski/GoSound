using GoSound.Data.Configurations;
using GoSound.Data.Seeding;
using GoSound.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace GoSound.Data;
/// <summary>Maps Identity users and the podcast domain to a relational database.</summary>
/// <remarks>Restricted deletes require explicit cleanup of dependent domain records.</remarks>
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Podcast> Podcasts => Set<Podcast>();
    public DbSet<Episode> Episodes => Set<Episode>();
    public DbSet<Follow> Follows => Set<Follow>();
    public DbSet<ListeningProgress> ListeningProgresses => Set<ListeningProgress>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.ConfigureDomain();
        b.SeedInitialData();
    }
}
