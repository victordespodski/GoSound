using GoSound.Core.DTOs.Catalog;
using GoSound.Core.DTOs.Episodes;
using GoSound.Data;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace GoSound.Web.ViewModels;

public class PodcastForm
{
    [ValidateNever]
    public PodcastEditor? Podcast
    {
        get; private set;
    }
    public PodcastInput ToInput() => new()
    {
        Title = Title,
        Description = Description,
        Language = Language,
        CategoryId = CategoryId,
        IsPublished = IsPublished
    };

    public static PodcastForm From(PodcastInput input) => new()
    {
        Title = input.Title,
        Description = input.Description,
        Language = input.Language,
        CategoryId = input.CategoryId,
        IsPublished = input.IsPublished
    };

    public void Prepare(PodcastEditor? podcast, IEnumerable<CategoryDto> options)
    {
        Podcast = podcast;
        Categories = options.Select(c => new SelectListItem(c.Name, c.Id.ToString())).ToList();
    }

    [Required, StringLength(DataConstants.PodcastTitleLength, MinimumLength = 2), Display(Name = "Заглавие")] public string Title { get; set; } = "";
    [Required, StringLength(DataConstants.PodcastDescriptionLength), Display(Name = "Описание")] public string Description { get; set; } = "";
    [Range(1, int.MaxValue), Display(Name = "Категория")]
    public int CategoryId
    {
        get; set;
    }
    [Required, RegularExpression("bg|en"), Display(Name = "Език")] public string Language { get; set; } = "bg";
    [Display(Name = "Публикувано")]
    public bool IsPublished
    {
        get; set;
    }
    [ValidateNever] public List<SelectListItem> Categories { get; set; } = new();
}
public class EpisodeForm
{
    public EpisodeInput ToInput() => new()
    {
        PodcastId = PodcastId,
        Title = Title,
        Description = Description,
        DurationSeconds = DurationSeconds,
        IsPublished = IsPublished,
        Audio = Audio is null ? null : new AudioUpload(Audio.FileName, Audio.Length, Audio.OpenReadStream)
    };

    public static EpisodeForm From(EpisodeInput input) => new()
    {
        PodcastId = input.PodcastId,
        Title = input.Title,
        Description = input.Description,
        DurationSeconds = input.DurationSeconds,
        IsPublished = input.IsPublished,
        HasAudio = input.HasAudio
    };

    public int PodcastId
    {
        get; set;
    }
    [Required, StringLength(DataConstants.EpisodeTitleLength, MinimumLength = 2), Display(Name = "Заглавие")] public string Title { get; set; } = "";
    [StringLength(DataConstants.EpisodeDescriptionLength), Display(Name = "Описание")] public string Description { get; set; } = "";
    [Display(Name = "Аудио файл (WAV, MP3, OGG; до 10 MB)")]
    public IFormFile? Audio
    {
        get; set;
    }
    [Range(1, DataConstants.MaxSeconds), Display(Name = "Продължителност в секунди (по желание)")]
    public int? DurationSeconds
    {
        get; set;
    }
    [Display(Name = "Публикуван епизод")]
    public bool IsPublished
    {
        get; set;
    }
    [ValidateNever]
    public bool HasAudio
    {
        get; set;
    }
}
