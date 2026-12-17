namespace GoSound.Core.Services.Episodes;

public class EpisodeService(ApplicationDbContext db, IAudioStore audio) : IEpisodeService
{
    public async Task<EpisodeDetails?> GetDetailsAsync(int id, string? userId)
    {
        var episode = await db.Episodes.AsNoTracking().Include(e => e.Podcast)
            .FirstOrDefaultAsync(e => e.Id == id && e.IsPublished && e.Podcast.IsPublished);
        if (episode is null)
            return null;

        var position = userId is null ? 0 : await db.ListeningProgresses
            .Where(x => x.UserId == userId && x.EpisodeId == id)
            .Select(x => x.PositionSeconds).FirstOrDefaultAsync();
        return new EpisodeDetails(episode.Id, episode.PodcastId, episode.Podcast.Title,
            episode.Title, episode.Description, position);
    }

    public async Task<AudioFile?> GetAudioAsync(int id, string? userId)
    {
        var key = await db.Episodes.Where(e => e.Id == id &&
                ((e.IsPublished && e.Podcast.IsPublished) || (userId != null && e.Podcast.OwnerId == userId)))
            .Select(e => e.AudioKey).FirstOrDefaultAsync();
        if (key is null)
            return null;

        var path = audio.GetPath(key);
        return path is not null && File.Exists(path) ? new AudioFile(path, audio.ContentType(key)) : null;
    }

    private IQueryable<Episode> Owned(string userId) =>
        db.Episodes.Where(e => e.Podcast.OwnerId == userId);

    private Task<bool> OwnsPodcastAsync(string userId, int podcastId) =>
        db.Podcasts.AnyAsync(p => p.Id == podcastId && p.OwnerId == userId);

    public async Task<EpisodeInput?> GetCreateFormAsync(string userId, int podcastId) =>
        await OwnsPodcastAsync(userId, podcastId) ? new EpisodeInput { PodcastId = podcastId } : null;

    public async Task<EpisodeInput?> GetEditFormAsync(string userId, int id)
    {
        var episode = await Owned(userId).AsNoTracking().FirstOrDefaultAsync(e => e.Id == id);
        if (episode is null)
            return null;

        return new EpisodeInput
        {
            PodcastId = episode.PodcastId,
            Title = episode.Title,
            Description = episode.Description,
            DurationSeconds = episode.DurationSeconds,
            IsPublished = episode.IsPublished,
            HasAudio = episode.AudioKey is not null
        };
    }

    public async Task<SaveResult> SaveAsync(string userId, int? id, EpisodeInput form, bool inputValid)
    {
        Episode episode;
        if (id.HasValue)
        {
            var existing = await Owned(userId).FirstOrDefaultAsync(e => e.Id == id.Value);
            if (existing is null)
                return new(ServiceStatus.NotFound);
            episode = existing;
        }
        else
        {
            if (!await OwnsPodcastAsync(userId, form.PodcastId))
                return new(ServiceStatus.NotFound);
            episode = new Episode { PodcastId = form.PodcastId };
        }

        var oldKey = episode.AudioKey;
        form.PodcastId = episode.PodcastId;
        form.HasAudio = oldKey is not null;
        if (form.IsPublished && form.Audio is null && oldKey is null)
            return new(ServiceStatus.Invalid, Error: "За публикуване е необходим аудио файл.");
        if (!inputValid)
            return new(ServiceStatus.Invalid);

        string? newKey = null;
        if (form.Audio is not null)
        {
            try
            {
                newKey = await audio.SaveAsync(form.Audio);
            }
            catch (InvalidDataException ex)
            {
                return new(ServiceStatus.Invalid, Error: ex.Message);
            }
        }

        // Keep the old recording until the database points to the new one.
        try
        {
            episode.Title = form.Title.Trim();
            episode.Description = form.Description.Trim();
            episode.DurationSeconds = form.DurationSeconds;
            episode.IsPublished = form.IsPublished;
            episode.AudioKey = newKey ?? oldKey;
            if (!id.HasValue)
                db.Episodes.Add(episode);
            await db.SaveChangesAsync();
        }
        catch
        {
            audio.Delete(newKey);
            throw;
        }

        if (newKey is not null)
            audio.Delete(oldKey);
        return new(ServiceStatus.Success, episode.PodcastId);
    }

    public async Task<SaveResult> DeleteAsync(string userId, int id)
    {
        var episode = await Owned(userId).FirstOrDefaultAsync(e => e.Id == id);
        if (episode is null)
            return new(ServiceStatus.NotFound);

        db.ListeningProgresses.RemoveRange(await db.ListeningProgresses
            .Where(x => x.EpisodeId == id).ToListAsync());
        db.Episodes.Remove(episode);
        await db.SaveChangesAsync();
        audio.Delete(episode.AudioKey);
        return new(ServiceStatus.Success, episode.PodcastId);
    }
}
