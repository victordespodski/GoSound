using System.ComponentModel.DataAnnotations;
namespace GoSound.Data.Entities;

public class Podcast
{
    public int Id
    {
        get; set;
    }
    [Required, MaxLength(DataConstants.PodcastTitleLength)] public string Title { get; set; } = "";
    [Required, MaxLength(DataConstants.PodcastDescriptionLength)] public string Description { get; set; } = "";
    [MaxLength(10)] public string Language { get; set; } = "bg";
    public int CategoryId
    {
        get; set;
    }
    public Category Category { get; set; } = null!;
    public string OwnerId { get; set; } = "";
    public ApplicationUser Owner { get; set; } = null!;
    public bool IsPublished
    {
        get; set;
    }
    public ICollection<Episode> Episodes { get; set; } = new List<Episode>();
}
