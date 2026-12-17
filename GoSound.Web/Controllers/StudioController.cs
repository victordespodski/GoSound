using GoSound.Core.DTOs;
using GoSound.Data;
using GoSound.Core.Services.Interfaces;
using GoSound.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace GoSound.Web.Controllers;

[Authorize(Roles = RoleNames.Studio)]
public class StudioController(IPodcastService podcasts, IEpisodeService episodes, ICategoryService categories) : Controller
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() => View(await podcasts.GetStudioAsync(UserId));

    [HttpGet]
    public Task<IActionResult> Create() => ShowPodcastForm(null);

    [HttpPost]
    public Task<IActionResult> Create(PodcastForm form) => SavePodcast(null, form);

    [HttpGet]
    public Task<IActionResult> Edit(int id) => ShowPodcastForm(id);

    [HttpPost]
    public Task<IActionResult> Edit(int id, PodcastForm form) => SavePodcast(id, form);

    private async Task<IActionResult> ShowPodcastForm(int? id, PodcastForm? submitted = null)
    {
        var podcast = id.HasValue ? await podcasts.GetOwnedAsync(UserId, id.Value) : null;
        if (id.HasValue && podcast is null)
            return NotFound();

        var form = submitted ?? (podcast is null ? new PodcastForm() : PodcastForm.From(podcast.Input));
        form.Prepare(podcast, await categories.GetAllAsync());
        return View("PodcastForm", form);
    }

    private async Task<IActionResult> SavePodcast(int? id, PodcastForm form)
    {
        var result = await podcasts.SaveAsync(UserId, id, form.ToInput(), ModelState.IsValid);
        if (result.Status == ServiceStatus.NotFound)
            return NotFound();
        if (result.Status == ServiceStatus.Invalid)
        {
            if (result.Error is not null)
                ModelState.AddModelError(nameof(form.CategoryId), result.Error);
            return await ShowPodcastForm(id, form);
        }

        TempData["Success"] = id.HasValue ? "Промените са запазени." : "Предаването е създадено.";
        return RedirectToAction(nameof(Edit), new
        {
            id = result.PodcastId
        });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var podcast = await podcasts.GetOwnedAsync(UserId, id);
        return podcast is null ? NotFound() : View(podcast);
    }

    [HttpPost, ActionName("Delete")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        if (await podcasts.DeleteAsync(UserId, id) == ServiceStatus.NotFound)
            return NotFound();

        TempData["Success"] = "Предаването е изтрито.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> AddEpisode(int podcastId)
    {
        var form = await episodes.GetCreateFormAsync(UserId, podcastId);
        return form is null ? NotFound() : View("EpisodeForm", EpisodeForm.From(form));
    }

    [HttpPost, RequestSizeLimit(11 * 1024 * 1024)]
    public Task<IActionResult> AddEpisode(EpisodeForm form) => SaveEpisode(null, form);

    [HttpGet]
    public async Task<IActionResult> EditEpisode(int id)
    {
        var form = await episodes.GetEditFormAsync(UserId, id);
        return form is null ? NotFound() : View("EpisodeForm", EpisodeForm.From(form));
    }

    [HttpPost, RequestSizeLimit(11 * 1024 * 1024)]
    public Task<IActionResult> EditEpisode(int id, EpisodeForm form) => SaveEpisode(id, form);

    private async Task<IActionResult> SaveEpisode(int? id, EpisodeForm form)
    {
        var input = form.ToInput();
        var result = await episodes.SaveAsync(UserId, id, input, ModelState.IsValid);
        if (result.Status == ServiceStatus.NotFound)
            return NotFound();
        if (result.Status == ServiceStatus.Invalid)
        {
            if (result.Error is not null)
                ModelState.AddModelError(nameof(form.Audio), result.Error);
            return View("EpisodeForm", EpisodeForm.From(input));
        }

        TempData["Success"] = id.HasValue ? "Епизодът е обновен." : "Епизодът е добавен.";
        return RedirectToAction(nameof(Edit), new
        {
            id = result.PodcastId
        });
    }

    [HttpGet]
    public async Task<IActionResult> DeleteEpisode(int id)
    {
        var episode = await episodes.GetEditFormAsync(UserId, id);
        return episode is null ? NotFound() : View(episode);
    }

    [HttpPost, ActionName("DeleteEpisode")]
    public async Task<IActionResult> DeleteEpisodeConfirmed(int id)
    {
        var result = await episodes.DeleteAsync(UserId, id);
        return result.Status == ServiceStatus.NotFound
            ? NotFound()
            : RedirectToAction(nameof(Edit), new
            {
                id = result.PodcastId
            });
    }
}
