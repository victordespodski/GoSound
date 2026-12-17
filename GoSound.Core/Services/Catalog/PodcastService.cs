namespace GoSound.Core.Services.Catalog;

public class PodcastService(ApplicationDbContext db, ICategoryService categories, IAudioStore audio) : IPodcastService
{
    public async Task<CatalogDto?> GetCatalogAsync(string? search, int? categoryId)
    {
        if (search?.Length > DataConstants.PodcastTitleLength)
            return null;

        var query = db.Podcasts.AsNoTracking()
            .Where(p => p.IsPublished);
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p => p.Title.Contains(search));
        if (categoryId.HasValue)
            query = query.Where(p => p.CategoryId == categoryId.Value);

        var shows = await query.OrderBy(p => p.Title).Take(24)
            .Select(p => new PodcastSummary(p.Id, p.Title, p.Description, p.Category.Name, p.Owner.DisplayName))
            .ToListAsync();
        return new CatalogDto(search, categoryId, await categories.GetAllAsync(), shows);
    }

    public Task<PodcastDetails?> GetPublishedAsync(int id) =>
        db.Podcasts.AsNoTracking().Where(p => p.Id == id && p.IsPublished)
            .Select(p => new PodcastDetails(p.Id, p.Title, p.Description, p.Category.Name, p.Owner.DisplayName,
                p.Episodes.Where(e => e.IsPublished).OrderByDescending(e => e.CreatedAtUtc)
                    .Select(e => new EpisodeSummary(e.Id, e.Title, e.Description, e.IsPublished, e.CreatedAtUtc))
                    .ToList()))
            .FirstOrDefaultAsync();

    private IQueryable<Podcast> Owned(string userId) =>
        db.Podcasts.Where(p => p.OwnerId == userId);

    public Task<List<StudioPodcast>> GetStudioAsync(string userId) =>
        Owned(userId).AsNoTracking().OrderBy(p => p.Title)
            .Select(p => new StudioPodcast(p.Id, p.Title, p.IsPublished, p.Episodes.Count)).ToListAsync();

    public Task<PodcastEditor?> GetOwnedAsync(string userId, int id) =>
        Owned(userId).AsNoTracking().Where(p => p.Id == id)
            .Select(p => new PodcastEditor(p.Id, new PodcastInput
            {
                Title = p.Title,
                Description = p.Description,
                CategoryId = p.CategoryId,
                Language = p.Language,
                IsPublished = p.IsPublished
            }, p.Episodes.OrderBy(e => e.CreatedAtUtc)
                .Select(e => new EpisodeSummary(e.Id, e.Title, e.Description, e.IsPublished, e.CreatedAtUtc))
                .ToList()))
            .FirstOrDefaultAsync();

    public async Task<SaveResult> SaveAsync(string userId, int? id, PodcastInput form, bool inputValid)
    {
        Podcast podcast;
        if (id.HasValue)
        {
            var existing = await db.Podcasts.FirstOrDefaultAsync(p => p.Id == id.Value && p.OwnerId == userId);
            if (existing is null)
                return new(ServiceStatus.NotFound);
            podcast = existing;
        }
        else
        {
            podcast = new Podcast { OwnerId = userId };
        }

        if (!await categories.ExistsAsync(form.CategoryId))
            return new(ServiceStatus.Invalid, Error: "Изберете съществуваща категория.");
        if (!inputValid)
            return new(ServiceStatus.Invalid);

        podcast.Title = form.Title.Trim();
        podcast.Description = form.Description.Trim();
        podcast.CategoryId = form.CategoryId;
        podcast.Language = form.Language;
        podcast.IsPublished = form.IsPublished;
        if (!id.HasValue)
            db.Podcasts.Add(podcast);
        await db.SaveChangesAsync();
        return new(ServiceStatus.Success, podcast.Id);
    }

    public async Task<ServiceStatus> DeleteAsync(string userId, int id)
    {
        var podcast = await Owned(userId).Include(p => p.Episodes).FirstOrDefaultAsync(p => p.Id == id);
        if (podcast is null)
            return ServiceStatus.NotFound;

        var keys = podcast.Episodes.Select(e => e.AudioKey).ToList();
        db.ListeningProgresses.RemoveRange(await db.ListeningProgresses
            .Where(x => x.Episode.PodcastId == id).ToListAsync());
        db.Follows.RemoveRange(await db.Follows.Where(f => f.PodcastId == id).ToListAsync());
        db.Episodes.RemoveRange(podcast.Episodes);
        db.Podcasts.Remove(podcast);
        await db.SaveChangesAsync();

        foreach (var key in keys)
            audio.Delete(key);
        return ServiceStatus.Success;
    }
}
