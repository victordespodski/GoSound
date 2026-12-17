using GoSound.Core.Services.Interfaces;
using GoSound.Data.Seeding;
using GoSound.Web.Extensions;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddGoSound();
var app = builder.Build();
if (!app.Environment.IsDevelopment()) { app.UseExceptionHandler("/Error/ServerError"); app.UseHsts(); }
app.UseStatusCodePagesWithReExecute("/Error/Status/{0}");
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Demo:Enabled"))
{
    using var scope = app.Services.CreateScope();
    var audio = scope.ServiceProvider.GetRequiredService<IAudioStore>();
    await DemoData.InitializeAsync(scope.ServiceProvider, audio.Root);
}
app.Run();
public partial class Program
{
}
