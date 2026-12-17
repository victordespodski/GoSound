namespace GoSound.Core.Services.Library;

public class LibraryService(ApplicationDbContext db) : ILibraryService
{
    public Task<List<FollowDto>> GetFollowsAsync(string userId) =>
        db.Follows.AsNoTracking()
            .Where(f => f.UserId == userId && f.Podcast.IsPublished)
            .Select(f => new FollowDto(f.PodcastId, f.Podcast.Title, f.Podcast.Category.Name))
            .ToListAsync();

    public async Task<ServiceStatus> FollowAsync(string userId, int podcastId)
    {
        if (!await db.Podcasts.AnyAsync(p => p.Id == podcastId && p.IsPublished))
            return ServiceStatus.NotFound;

        if (await db.Follows.FindAsync(userId, podcastId) is null)
        {
            db.Follows.Add(new Follow { UserId = userId, PodcastId = podcastId });
            await db.SaveChangesAsync();
        }
        return ServiceStatus.Success;
    }

    public async Task UnfollowAsync(string userId, int podcastId)
    {
        var follow = await db.Follows.FindAsync(userId, podcastId);
        if (follow is null)
            return;

        db.Follows.Remove(follow);
        await db.SaveChangesAsync();
    }

    public async Task<ServiceStatus> SaveProgressAsync(string userId, int episodeId, int seconds)
    {
        if (seconds is < 0 or > DataConstants.MaxSeconds)
            return ServiceStatus.Invalid;
        if (!await db.Episodes.AnyAsync(e => e.Id == episodeId && e.IsPublished && e.Podcast.IsPublished))
            return ServiceStatus.NotFound;

        var progress = await db.ListeningProgresses.FindAsync(userId, episodeId);
        if (progress is null)
        {
            progress = new ListeningProgress { UserId = userId, EpisodeId = episodeId };
            db.ListeningProgresses.Add(progress);
        }
        progress.PositionSeconds = seconds;
        progress.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return ServiceStatus.Success;
    }
}
