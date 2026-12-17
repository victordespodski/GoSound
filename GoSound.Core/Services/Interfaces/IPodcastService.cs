namespace GoSound.Core.Services.Interfaces;

public interface IPodcastService
{
    Task<CatalogDto?> GetCatalogAsync(string? search, int? categoryId);
    Task<PodcastDetails?> GetPublishedAsync(int id);
    Task<List<StudioPodcast>> GetStudioAsync(string userId);
    Task<PodcastEditor?> GetOwnedAsync(string userId, int id);
    Task<SaveResult> SaveAsync(string userId, int? id, PodcastInput form, bool inputValid);
    Task<ServiceStatus> DeleteAsync(string userId, int id);
}
