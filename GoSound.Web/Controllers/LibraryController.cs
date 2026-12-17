using GoSound.Core.DTOs;
using GoSound.Core.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GoSound.Web.Controllers;

[Authorize]
public class LibraryController(ILibraryService library) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await library.GetFollowsAsync(UserId));

    [HttpPost]
    public async Task<IActionResult> Follow(int id)
    {
        var status = await library.FollowAsync(UserId, id);
        return status == ServiceStatus.NotFound ? NotFound() : RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Unfollow(int id)
    {
        await library.UnfollowAsync(UserId, id);
        return RedirectToAction(nameof(Index));
    }
}
