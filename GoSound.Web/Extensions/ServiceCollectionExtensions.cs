using GoSound.Core.Services.Accounts;
using GoSound.Core.Services.Catalog;
using GoSound.Core.Services.Episodes;
using GoSound.Core.Services.Interfaces;
using GoSound.Core.Services.Library;
using GoSound.Data;
using GoSound.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GoSound.Web.Extensions;

public static class ServiceCollectionExtensions
{
    public static void AddGoSound(this IServiceCollection services)
    {
        services.AddDbContext<ApplicationDbContext>((provider, options) =>
        {
            var connection = provider.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connection))
                throw new InvalidOperationException("Configure ConnectionStrings:DefaultConnection using user-secrets or Start-GoSound.ps1.");
            options.UseSqlServer(connection);
        });
        services.AddIdentity<ApplicationUser, IdentityRole>(o =>
        {
            o.User.RequireUniqueEmail = true;
            o.Password.RequiredLength = 8;
            o.Lockout.MaxFailedAccessAttempts = 5;
        }).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
        services.ConfigureApplicationCookie(o =>
        {
            o.LoginPath = "/Account/Login";
            o.AccessDeniedPath = "/Account/Denied";
            o.Cookie.HttpOnly = true;
            o.Cookie.SameSite = SameSiteMode.Lax;
        });
        services.AddScoped<IAudioStore>(provider =>
        {
            var config = provider.GetRequiredService<IConfiguration>();
            var environment = provider.GetRequiredService<IWebHostEnvironment>();
            var root = config["Audio:Root"] ?? Path.Combine(environment.ContentRootPath, "App_Data", "audio");
            return new AudioStore(root);
        });
        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<ICategoryService, CategoryService>();
        services.AddScoped<IPodcastService, PodcastService>();
        services.AddScoped<IEpisodeService, EpisodeService>();
        services.AddScoped<ILibraryService, LibraryService>();
    }
}
