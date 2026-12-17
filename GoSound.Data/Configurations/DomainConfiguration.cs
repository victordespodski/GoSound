using GoSound.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GoSound.Data.Configurations;

internal static class DomainConfiguration
{
    public static void ConfigureDomain(this ModelBuilder b)
    {
        b.Entity<Category>().HasIndex(c => c.Name).IsUnique();
        b.Entity<Podcast>().HasOne(p => p.Owner).WithMany().HasForeignKey(p => p.OwnerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Podcast>().HasOne(p => p.Category).WithMany(c => c.Podcasts).HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Episode>().HasOne(e => e.Podcast).WithMany(p => p.Episodes).HasForeignKey(e => e.PodcastId).OnDelete(DeleteBehavior.Restrict);
        // Composite keys prevent duplicate follows and multiple progress records per user/item.
        b.Entity<Follow>().HasKey(f => new { f.UserId, f.PodcastId });
        b.Entity<Follow>().HasOne(f => f.User).WithMany().HasForeignKey(f => f.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Follow>().HasOne(f => f.Podcast).WithMany().HasForeignKey(f => f.PodcastId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ListeningProgress>().HasKey(p => new { p.UserId, p.EpisodeId });
        b.Entity<ListeningProgress>().HasOne(p => p.User).WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ListeningProgress>().HasOne(p => p.Episode).WithMany().HasForeignKey(p => p.EpisodeId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<ListeningProgress>().ToTable(t => t.HasCheckConstraint("CK_Progress_Position", "[PositionSeconds] >= 0"));
    }
}
