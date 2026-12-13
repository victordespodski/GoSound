using GoSound.Models;
using GoSound.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace GoSound.Controllers;
/// <summary>Handles Identity registration, sign-in and protected sign-out.</summary>
public class AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : Controller {
 // Registration exposes Listener/Creator only; Admin is never selected from user input.
 [HttpGet] public IActionResult Register() => View(new RegisterForm());
 [HttpPost] public async Task<IActionResult> Register(RegisterForm form) {
  if (!ModelState.IsValid) return View(form);
  var user = new ApplicationUser {UserName=form.Email, Email=form.Email, DisplayName=form.DisplayName.Trim()};
  var result = await users.CreateAsync(user, form.Password);
  if (result.Succeeded) {
   // Only these two public roles may be selected; registration never grants Admin.
   var role = form.IsCreator ? "Creator" : "Listener";
   var roleResult = await users.AddToRoleAsync(user,role);
   if (!roleResult.Succeeded) { await users.DeleteAsync(user); ModelState.AddModelError("", "Ролите не са подготвени. Изпълнете Setup-Database.ps1."); return View(form); }
   await signIn.SignInAsync(user,false);
   return RedirectToAction("Index", form.IsCreator ? "Studio" : "Podcasts");
  }
  foreach(var error in result.Errors) ModelState.AddModelError("",error.Description);
  return View(form);
 }
 // Only local return URLs are used after successful password verification.
 [HttpGet] public IActionResult Login(string? returnUrl) => View(new LoginForm {ReturnUrl=returnUrl});
 [HttpPost] public async Task<IActionResult> Login(LoginForm form) {
  if (!ModelState.IsValid) return View(form);
  var result = await signIn.PasswordSignInAsync(form.Email,form.Password,false,true);
  if(result.Succeeded) return Url.IsLocalUrl(form.ReturnUrl) ? LocalRedirect(form.ReturnUrl!) : RedirectToAction("Index","Podcasts");
  ModelState.AddModelError("",result.IsLockedOut ? "Входът е временно блокиран. Опитайте след няколко минути." : "Невалиден имейл или парола.");
  return View(form);
 }
 [Authorize, HttpPost] public async Task<IActionResult> Logout() {await signIn.SignOutAsync();return RedirectToAction("Index","Home");}
 public IActionResult Denied() {Response.StatusCode=403;return View();}
}
