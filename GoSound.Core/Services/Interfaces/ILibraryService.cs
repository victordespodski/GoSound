namespace GoSound.Core.Services.Interfaces;

public interface ILibraryService
{
    Task<List<FollowDto>> GetFollowsAsync(string userId);
    Task<ServiceStatus> FollowAsync(string userId, int podcastId);
    Task UnfollowAsync(string userId, int podcastId);
    Task<ServiceStatus> SaveProgressAsync(string userId, int episodeId, int seconds);
}
