namespace GoSound.Core.DTOs.Episodes;

public record EpisodeSummary(int Id, string Title, string Description, bool IsPublished, DateTime CreatedAtUtc);
public record EpisodeDetails(int Id, int PodcastId, string PodcastTitle, string Title, string Description, int Position);
public record AudioFile(string Path, string ContentType);
public record AudioUpload(string FileName, long Length, Func<Stream> OpenReadStream);

public class EpisodeInput
{
    public int PodcastId
    {
        get; set;
    }
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int? DurationSeconds
    {
        get; set;
    }
    public bool IsPublished
    {
        get; set;
    }
    public bool HasAudio
    {
        get; set;
    }
    public AudioUpload? Audio
    {
        get; set;
    }
}
