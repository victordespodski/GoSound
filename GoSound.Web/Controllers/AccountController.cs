using GoSound.Core.Services.Interfaces;
using GoSound.Data.Entities;
using GoSound.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace GoSound.Web.Controllers;
/// <summary>Handles Identity registration, sign-in and protected sign-out.</summary>
public class AccountController(IRegistrationService registration, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller
{
    // Registration exposes Listener/Creator only; Admin is never selected from user input.
    [HttpGet] public IActionResult Register() => View(new RegisterForm());
    [HttpPost]
    public async Task<IActionResult> Register(RegisterForm form)
    {
        if (!ModelState.IsValid)
            return View(form);
        var result = await registration.RegisterAsync(form.ToInput());
        if (result.UserId is null)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError("", error);
            return View(form);
        }
        var user = await users.FindByIdAsync(result.UserId) ?? throw new InvalidOperationException("Registered user not found.");
        await signIn.SignInAsync(user, false);
        return RedirectToAction("Index", form.IsCreator ? "Studio" : "Podcasts");
    }
    // Only local return URLs are used after successful password verification.
    [HttpGet] public IActionResult Login(string? returnUrl) => View(new LoginForm { ReturnUrl = returnUrl });
    [HttpPost]
    public async Task<IActionResult> Login(LoginForm form)
    {
        if (!ModelState.IsValid)
            return View(form);
        var result = await signIn.PasswordSignInAsync(form.Email, form.Password, false, true);
        if (result.Succeeded)
            return Url.IsLocalUrl(form.ReturnUrl) ? LocalRedirect(form.ReturnUrl!) : RedirectToAction("Index", "Podcasts");
        ModelState.AddModelError("", result.IsLockedOut ? "Входът е временно блокиран. Опитайте след няколко минути." : "Невалиден имейл или парола.");
        return View(form);
    }
    [Authorize, HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
    public IActionResult Denied()
    {
        Response.StatusCode = 403;
        return View();
    }
}
