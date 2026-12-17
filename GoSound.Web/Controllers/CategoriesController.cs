using GoSound.Core.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GoSound.Web.Controllers;

public class CategoriesController(ICategoryService categories) : Controller
{
    public async Task<IActionResult> Index() => View(await categories.GetAllAsync());
}
