using GoSound.Core.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GoSound.Web.Controllers;

public class PodcastsController(IPodcastService podcasts) : Controller
{
    public async Task<IActionResult> Index(string? search, int? categoryId)
    {
        var catalog = await podcasts.GetCatalogAsync(search, categoryId);
        return catalog is null ? BadRequest("Търсенето е прекалено дълго.") : View(catalog);
    }

    public async Task<IActionResult> Details(int id)
    {
        var podcast = await podcasts.GetPublishedAsync(id);
        return podcast is null ? NotFound() : View(podcast);
    }
}
