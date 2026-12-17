namespace GoSound.Core.Services.Interfaces;

public interface IEpisodeService
{
    Task<EpisodeDetails?> GetDetailsAsync(int id, string? userId);
    Task<AudioFile?> GetAudioAsync(int id, string? userId);
    Task<EpisodeInput?> GetCreateFormAsync(string userId, int podcastId);
    Task<EpisodeInput?> GetEditFormAsync(string userId, int id);
    Task<SaveResult> SaveAsync(string userId, int? id, EpisodeInput form, bool inputValid);
    Task<SaveResult> DeleteAsync(string userId, int id);
}
