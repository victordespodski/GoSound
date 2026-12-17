using Microsoft.AspNetCore.Identity;

namespace GoSound.Core.Services.Accounts;

public class RegistrationService(UserManager<ApplicationUser> users) : IRegistrationService
{
    public async Task<RegistrationResult> RegisterAsync(RegistrationInput form)
    {
        var user = new ApplicationUser
        {
            UserName = form.Email,
            Email = form.Email,
            DisplayName = form.DisplayName.Trim()
        };
        var created = await users.CreateAsync(user, form.Password);
        if (!created.Succeeded)
            return new(null, created.Errors.Select(e => e.Description));

        // Public registration can never grant Admin.
        var role = form.IsCreator ? RoleNames.Creator : RoleNames.Listener;
        var assigned = await users.AddToRoleAsync(user, role);
        if (assigned.Succeeded)
            return new(user.Id, Array.Empty<string>());

        var rollback = await users.DeleteAsync(user);
        if (!rollback.Succeeded)
            throw new InvalidOperationException("Failed to remove a newly created account after role assignment failed.");
        return new(null, new[] { "Ролите не са подготвени. Изпълнете Setup-Database.ps1." });
    }
}
