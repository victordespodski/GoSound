using GoSound.Data.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace GoSound.Data.Seeding;
/// <summary>Initializes an optional Development demo using a locally supplied password.</summary>
/// <remarks>Program.cs guards invocation; existing demo passwords are not overwritten.</remarks>
public static class DemoData
{
    public static async Task InitializeAsync(IServiceProvider services, string audioRoot)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Enum.GetNames<Enums.UserRole>())
        {
            if (await roles.RoleExistsAsync(role))
                continue;
            var result = await roles.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
                throw new InvalidOperationException("Role setup failed.");
        }
        var config = services.GetRequiredService<IConfiguration>();
        var password = config["Demo:Password"];
        if (string.IsNullOrWhiteSpace(password))
            return; // Roles may be prepared without creating a demo account.
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync("creator@example.test");
        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = "creator@example.test",
                Email = "creator@example.test",
                DisplayName = "GoSound Demo"
            };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
                throw new InvalidOperationException(string.Join("; ", created.Errors.Select(e => e.Description)));
        }
        if (!await users.IsInRoleAsync(user, RoleNames.Creator))
        {
            var assigned = await users.AddToRoleAsync(user, RoleNames.Creator);
            if (!assigned.Succeeded)
                throw new InvalidOperationException("Demo role assignment failed.");
        }
        if (await db.Podcasts.AnyAsync(p => p.OwnerId == user.Id))
            return;
        Directory.CreateDirectory(audioRoot);
        var key = Guid.NewGuid().ToString("N") + ".wav";
        // Original synthetic tone for demonstrating playback; no third-party media.
        var path = Path.Combine(audioRoot, key);
        try
        {
            WriteDemoAudio(path);
            db.Podcasts.Add(new Podcast
            {
                Title = "GoSound — първи стъпки",
                Description = "Демонстрационно предаване за етап 2.",
                OwnerId = user.Id,
                CategoryId = 1,
                Language = "bg",
                IsPublished = true,
                Episodes = new List<Episode>
                {
                    new Episode
                    {
                        Title = "Тест на аудио плеъра",
                        Description = "Трисекунден синтезиран тон за проверка на възпроизвеждането.",
                        AudioKey = key,
                        DurationSeconds = 3,
                        IsPublished = true
                    }
                }
            });
            await db.SaveChangesAsync();
        }
        catch
        {
            File.Delete(path);
            throw;
        }
    }

    private static void WriteDemoAudio(string path)
    {
        using (var w = new BinaryWriter(File.Create(path)))
        {
            const int rate = 8000, samples = rate * 3;
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + samples * 2);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(rate);
            w.Write(rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(samples * 2);
            for (int i = 0; i < samples; i++)
                w.Write((short)(Math.Sin(2 * Math.PI * 440 * i / rate) * 1200));
        }
    }
}
