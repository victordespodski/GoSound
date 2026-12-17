using System.ComponentModel.DataAnnotations;
namespace GoSound.Data.Entities;

public class Episode
{
    public int Id
    {
        get; set;
    }
    public int PodcastId
    {
        get; set;
    }
    public Podcast Podcast { get; set; } = null!;
    [Required, MaxLength(DataConstants.EpisodeTitleLength)] public string Title { get; set; } = "";
    [MaxLength(DataConstants.EpisodeDescriptionLength)] public string Description { get; set; } = "";
    [MaxLength(200)]
    public string? AudioKey
    {
        get; set;
    }
    public int? DurationSeconds
    {
        get; set;
    }
    public bool IsPublished
    {
        get; set;
    }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
