using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace GoSound.ViewModels;
public class PodcastForm {
 [Required, StringLength(120, MinimumLength=2), Display(Name="Заглавие")] public string Title {get;set;} = "";
 [Required, StringLength(2000), Display(Name="Описание")] public string Description {get;set;} = "";
 [Range(1,int.MaxValue), Display(Name="Категория")] public int CategoryId {get;set;}
 [Required, RegularExpression("bg|en"), Display(Name="Език")] public string Language {get;set;}="bg";
 [Display(Name="Публикувано")] public bool IsPublished {get;set;}
 [ValidateNever] public List<SelectListItem> Categories {get;set;} = new();
}
public class EpisodeForm {
 public int PodcastId {get;set;}
 [Required, StringLength(160, MinimumLength=2), Display(Name="Заглавие")] public string Title {get;set;}="";
 [StringLength(4000), Display(Name="Описание")] public string Description {get;set;}="";
 [Display(Name="Аудио файл (WAV, MP3, OGG; до 10 MB)")] public IFormFile? Audio {get;set;}
 [Range(1,86400), Display(Name="Продължителност в секунди (по желание)")] public int? DurationSeconds {get;set;}
 [Display(Name="Публикуван епизод")] public bool IsPublished {get;set;}
 [ValidateNever] public bool HasAudio {get;set;}
}
