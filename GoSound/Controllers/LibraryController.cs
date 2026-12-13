using System.Security.Claims;
using GoSound.Data;
using GoSound.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace GoSound.Controllers;
/// <summary>Maintains follows belonging to the signed-in user.</summary>
[Authorize]
public class LibraryController(GoSoundDbContext db) : Controller {
 string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
 public async Task<IActionResult> Index() => View(await db.Follows.AsNoTracking().Include(f=>f.Podcast).ThenInclude(p=>p.Category).Where(f=>f.UserId==UserId && f.Podcast.IsPublished).ToListAsync());
 [HttpPost] public async Task<IActionResult> Follow(int id) {
  if(!await db.Podcasts.AnyAsync(p=>p.Id==id && p.IsPublished))return NotFound();
  if(await db.Follows.FindAsync(UserId,id) is null){db.Follows.Add(new Follow {UserId=UserId,PodcastId=id});await db.SaveChangesAsync();}
  return RedirectToAction(nameof(Index));
 }
 [HttpPost] public async Task<IActionResult> Unfollow(int id) {var f=await db.Follows.FindAsync(UserId,id);if(f is not null){db.Follows.Remove(f);await db.SaveChangesAsync();}return RedirectToAction(nameof(Index));}
}
