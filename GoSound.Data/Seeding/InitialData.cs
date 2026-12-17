using GoSound.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GoSound.Data.Seeding;

internal static class InitialData
{
    public static void SeedInitialData(this ModelBuilder b)
    {
        b.Entity<Microsoft.AspNetCore.Identity.IdentityRole>().HasData(
         new Microsoft.AspNetCore.Identity.IdentityRole { Id = "role-listener", Name = RoleNames.Listener, NormalizedName = "LISTENER", ConcurrencyStamp = "role-listener" },
         new Microsoft.AspNetCore.Identity.IdentityRole { Id = "role-creator", Name = RoleNames.Creator, NormalizedName = "CREATOR", ConcurrencyStamp = "role-creator" },
         new Microsoft.AspNetCore.Identity.IdentityRole { Id = "role-admin", Name = RoleNames.Admin, NormalizedName = "ADMIN", ConcurrencyStamp = "role-admin" });
        b.Entity<Category>().HasData(new Category { Id = 1, Name = "Технологии" }, new Category { Id = 2, Name = "Бизнес" }, new Category { Id = 3, Name = "Образование" }, new Category { Id = 4, Name = "Култура" }, new Category { Id = 5, Name = "Спорт" });
    }
}
