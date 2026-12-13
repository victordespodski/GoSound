using System.Security.Claims;
using GoSound.Data;
using GoSound.Models;
using GoSound.ViewModels;
using GoSound.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
namespace GoSound.Controllers;
/// <summary>Manages the authenticated author's own shows and episodes.</summary>
[Authorize(Roles="Creator,Admin")]
public class StudioController(GoSoundDbContext db, AudioStore audio) : Controller {
 string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
 // Role access alone is insufficient: every content mutation also checks this owner ID.
 Task<Podcast?> Own(int id) => db.Podcasts.Include(p=>p.Episodes).FirstOrDefaultAsync(p=>p.Id==id && p.OwnerId==UserId);
 async Task Categories(PodcastForm f) => f.Categories=await db.Categories.OrderBy(c=>c.Name).Select(c=>new SelectListItem(c.Name,c.Id.ToString())).ToListAsync();
 async Task ValidateCategory(PodcastForm f) {if(!await db.Categories.AnyAsync(c=>c.Id==f.CategoryId)) ModelState.AddModelError(nameof(f.CategoryId),"Изберете съществуваща категория.");}
 public async Task<IActionResult> Index() => View(await db.Podcasts.AsNoTracking().Include(p=>p.Episodes).Where(p=>p.OwnerId==UserId).OrderBy(p=>p.Title).ToListAsync());
 [HttpGet] public async Task<IActionResult> Create() {var f=new PodcastForm();await Categories(f);return View("PodcastForm",f);}
 [HttpPost] public async Task<IActionResult> Create(PodcastForm form) {
  await ValidateCategory(form);
  if(!ModelState.IsValid){await Categories(form);return View("PodcastForm",form);}
  var p=new Podcast {Title=form.Title.Trim(),Description=form.Description.Trim(),CategoryId=form.CategoryId,Language=form.Language,IsPublished=form.IsPublished,OwnerId=UserId};
  db.Podcasts.Add(p);await db.SaveChangesAsync();TempData["Success"]="Предаването е създадено.";return RedirectToAction(nameof(Edit),new{id=p.Id});
 }
 [HttpGet] public async Task<IActionResult> Edit(int id) {
  var p=await Own(id);if(p is null)return NotFound();
  var f=new PodcastForm {Title=p.Title,Description=p.Description,CategoryId=p.CategoryId,Language=p.Language,IsPublished=p.IsPublished};
  await Categories(f);ViewBag.Podcast=p;return View("PodcastForm",f);
 }
 [HttpPost] public async Task<IActionResult> Edit(int id,PodcastForm form) {
  var p=await Own(id);if(p is null)return NotFound();await ValidateCategory(form);
  if(!ModelState.IsValid){await Categories(form);ViewBag.Podcast=p;return View("PodcastForm",form);}
  p.Title=form.Title.Trim();p.Description=form.Description.Trim();p.CategoryId=form.CategoryId;p.Language=form.Language;p.IsPublished=form.IsPublished;
  await db.SaveChangesAsync();TempData["Success"]="Промените са запазени.";return RedirectToAction(nameof(Edit),new{id});
 }
 [HttpGet] public async Task<IActionResult> Delete(int id) {var p=await Own(id);return p is null ? NotFound() : View(p);}
 // Remove dependent rows in one database save, then remove the corresponding files.
 [HttpPost, ActionName("Delete")] public async Task<IActionResult> DeleteConfirmed(int id) {
  var p=await Own(id);if(p is null)return NotFound();var ids=p.Episodes.Select(e=>e.Id).ToList();var keys=p.Episodes.Select(e=>e.AudioKey).ToList();
  db.ListeningProgresses.RemoveRange(await db.ListeningProgresses.Where(x=>ids.Contains(x.EpisodeId)).ToListAsync());
  db.Follows.RemoveRange(await db.Follows.Where(x=>x.PodcastId==id).ToListAsync());
  db.Episodes.RemoveRange(p.Episodes);db.Podcasts.Remove(p);await db.SaveChangesAsync();foreach(var key in keys)audio.Delete(key);
  TempData["Success"]="Предаването е изтрито.";return RedirectToAction(nameof(Index));
 }
 [HttpGet] public async Task<IActionResult> AddEpisode(int podcastId) {
  if(await Own(podcastId) is null)return NotFound();return View("EpisodeForm",new EpisodeForm {PodcastId=podcastId});
 }
 [HttpPost, RequestSizeLimit(11*1024*1024)] public async Task<IActionResult> AddEpisode(EpisodeForm form) {
  if(await Own(form.PodcastId) is null)return NotFound();
  if(form.IsPublished && form.Audio is null)ModelState.AddModelError(nameof(form.Audio),"За публикуване е необходим аудио файл.");
  if(!ModelState.IsValid)return View("EpisodeForm",form);
  string? key=null;
  try {if(form.Audio is not null)key=await audio.SaveAsync(form.Audio);}
  catch(InvalidDataException e){ModelState.AddModelError(nameof(form.Audio),e.Message);return View("EpisodeForm",form);}
  db.Episodes.Add(new Episode {PodcastId=form.PodcastId,Title=form.Title.Trim(),Description=form.Description.Trim(),AudioKey=key,DurationSeconds=form.DurationSeconds,IsPublished=form.IsPublished});
  try{await db.SaveChangesAsync();}catch{audio.Delete(key);throw;}
  TempData["Success"]="Епизодът е добавен.";return RedirectToAction(nameof(Edit),new{id=form.PodcastId});
 }
 [HttpGet] public async Task<IActionResult> EditEpisode(int id) {
  var e=await db.Episodes.Include(e=>e.Podcast).FirstOrDefaultAsync(e=>e.Id==id && e.Podcast.OwnerId==UserId);if(e is null)return NotFound();
  return View("EpisodeForm",new EpisodeForm {PodcastId=e.PodcastId,Title=e.Title,Description=e.Description,DurationSeconds=e.DurationSeconds,IsPublished=e.IsPublished,HasAudio=e.AudioKey is not null});
 }
 [HttpPost, RequestSizeLimit(11*1024*1024)] public async Task<IActionResult> EditEpisode(int id,EpisodeForm form) {
  var e=await db.Episodes.Include(e=>e.Podcast).FirstOrDefaultAsync(e=>e.Id==id && e.Podcast.OwnerId==UserId);if(e is null)return NotFound();
  form.PodcastId=e.PodcastId;form.HasAudio=e.AudioKey is not null;
  if(form.IsPublished && form.Audio is null && e.AudioKey is null)ModelState.AddModelError(nameof(form.Audio),"За публикуване е необходим аудио файл.");
  if(!ModelState.IsValid)return View("EpisodeForm",form);
  string? key=null;try{if(form.Audio is not null)key=await audio.SaveAsync(form.Audio);}catch(InvalidDataException ex){ModelState.AddModelError(nameof(form.Audio),ex.Message);return View("EpisodeForm",form);}
  var old=e.AudioKey;e.Title=form.Title.Trim();e.Description=form.Description.Trim();e.DurationSeconds=form.DurationSeconds;e.IsPublished=form.IsPublished;if(key is not null)e.AudioKey=key;
  try{await db.SaveChangesAsync();}catch{audio.Delete(key);throw;}
  if(key is not null)audio.Delete(old);TempData["Success"]="Епизодът е обновен.";return RedirectToAction(nameof(Edit),new{id=e.PodcastId});
 }
 [HttpGet] public async Task<IActionResult> DeleteEpisode(int id) {var e=await db.Episodes.Include(e=>e.Podcast).FirstOrDefaultAsync(e=>e.Id==id && e.Podcast.OwnerId==UserId);return e is null ? NotFound() : View(e);}
 [HttpPost, ActionName("DeleteEpisode")] public async Task<IActionResult> DeleteEpisodeConfirmed(int id) {
  var e=await db.Episodes.Include(e=>e.Podcast).FirstOrDefaultAsync(e=>e.Id==id && e.Podcast.OwnerId==UserId);if(e is null)return NotFound();
  db.ListeningProgresses.RemoveRange(await db.ListeningProgresses.Where(x=>x.EpisodeId==id).ToListAsync());db.Episodes.Remove(e);await db.SaveChangesAsync();audio.Delete(e.AudioKey);
  return RedirectToAction(nameof(Edit),new{id=e.PodcastId});
 }
}
