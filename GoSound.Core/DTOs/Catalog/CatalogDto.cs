namespace GoSound.Core.DTOs.Catalog;

public record CategoryDto(int Id, string Name);

public record PodcastSummary(int Id, string Title, string Description, string CategoryName, string OwnerName);

public record CatalogDto(string? Search, int? CategoryId, IReadOnlyList<CategoryDto> Categories,
    IReadOnlyList<PodcastSummary> Podcasts);

public record PodcastDetails(int Id, string Title, string Description, string CategoryName,
    string OwnerName, IReadOnlyList<EpisodeSummary> Episodes);

public record StudioPodcast(int Id, string Title, bool IsPublished, int EpisodeCount);
public record PodcastEditor(int Id, PodcastInput Input, IReadOnlyList<EpisodeSummary> Episodes);

public class PodcastInput
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public int CategoryId
    {
        get; set;
    }
    public string Language { get; set; } = "bg";
    public bool IsPublished
    {
        get; set;
    }
}
