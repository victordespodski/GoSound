using System.Security.Claims;
using GoSound.Data;
using GoSound.Models;
using GoSound.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GoSound.Controllers;
/// <summary>Serves published episodes, authorized audio and explicit progress saves.</summary>
public class EpisodesController(GoSoundDbContext db,AudioStore audio) : Controller {
 public async Task<IActionResult> Details(int id) {
  var e=await db.Episodes.AsNoTracking().Include(e=>e.Podcast).FirstOrDefaultAsync(e=>e.Id==id && e.IsPublished && e.Podcast.IsPublished);
  if(e is null)return NotFound();var uid=User.FindFirstValue(ClaimTypes.NameIdentifier);
  ViewBag.Position=uid is null ? 0 : await db.ListeningProgresses.Where(x=>x.UserId==uid && x.EpisodeId==id).Select(x=>x.PositionSeconds).FirstOrDefaultAsync();return View(e);
 }
 // Guests need both published flags; owners can preview their own stored recording.
 public async Task<IActionResult> Audio(int id) {
  var uid=User.FindFirstValue(ClaimTypes.NameIdentifier);
  var e=await db.Episodes.AsNoTracking().FirstOrDefaultAsync(e=>e.Id==id && ((e.IsPublished && e.Podcast.IsPublished)||e.Podcast.OwnerId==uid));
  if(e?.AudioKey is null)return NotFound();var path=audio.GetPath(e.AudioKey);
  if(path is null || !System.IO.File.Exists(path))return NotFound();return PhysicalFile(path,AudioStore.ContentType(e.AudioKey),enableRangeProcessing:true);
 }
 [Authorize,HttpPost] public async Task<IActionResult> Progress(int id,int seconds) {
  if(seconds<0 || seconds>86400)return BadRequest();
  if(!await db.Episodes.AnyAsync(e=>e.Id==id && e.IsPublished && e.Podcast.IsPublished))return NotFound();
  var uid=User.FindFirstValue(ClaimTypes.NameIdentifier)!;
  var progress=await db.ListeningProgresses.FindAsync(uid,id);
  if(progress is null){progress=new ListeningProgress {UserId=uid,EpisodeId=id};db.ListeningProgresses.Add(progress);}
  progress.PositionSeconds=seconds;progress.UpdatedAtUtc=DateTime.UtcNow;await db.SaveChangesAsync();TempData["Success"]="Позицията за слушане е запазена.";return RedirectToAction(nameof(Details),new{id});
 }
}
