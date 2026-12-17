using GoSound.Core.DTOs;
using GoSound.Core.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GoSound.Web.Controllers;

public class EpisodesController(IEpisodeService episodes, ILibraryService library) : Controller
{
    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    public async Task<IActionResult> Details(int id)
    {
        var details = await episodes.GetDetailsAsync(id, UserId);
        if (details is null)
            return NotFound();

        return View(details);
    }

    public async Task<IActionResult> Audio(int id)
    {
        var file = await episodes.GetAudioAsync(id, UserId);
        return file is null ? NotFound() : PhysicalFile(file.Path, file.ContentType, enableRangeProcessing: true);
    }

    [Authorize, HttpPost]
    public async Task<IActionResult> Progress(int id, int seconds)
    {
        if (!ModelState.IsValid)
            return BadRequest();
        var status = await library.SaveProgressAsync(UserId!, id, seconds);
        if (status == ServiceStatus.Invalid)
            return BadRequest();
        if (status == ServiceStatus.NotFound)
            return NotFound();

        TempData["Success"] = "Позицията за слушане е запазена.";
        return RedirectToAction(nameof(Details), new
        {
            id
        });
    }
}
