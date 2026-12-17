using GoSound.Core.DTOs.Accounts;
using GoSound.Core.Services.Accounts;
using GoSound.Data;
using GoSound.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Moq;
using NUnit.Framework;

namespace GoSound.UnitTests;

public class RegistrationServiceTests
{
    private static Mock<UserManager<ApplicationUser>> CreateManager() =>
        new(Mock.Of<IUserStore<ApplicationUser>>(),
            Microsoft.Extensions.Options.Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(), Array.Empty<IUserValidator<ApplicationUser>>(),
            Array.Empty<IPasswordValidator<ApplicationUser>>(), new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(), Mock.Of<IServiceProvider>(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<UserManager<ApplicationUser>>.Instance);

    private static RegistrationInput Input(bool creator) =>
        new("  Sample User  ", "user@example.test", "Test!Password82", creator);

    [TestCase(true, RoleNames.Creator)]
    [TestCase(false, RoleNames.Listener)]
    public async Task AssignsOnlyTheSelectedPublicRole(bool creator, string role)
    {
        var users = CreateManager();
        var input = Input(creator);
        users.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), input.Password))
            .ReturnsAsync(IdentityResult.Success);
        users.Setup(x => x.AddToRoleAsync(It.IsAny<ApplicationUser>(), role))
            .ReturnsAsync(IdentityResult.Success);

        var result = await new RegistrationService(users.Object).RegisterAsync(input);

        Assert.That(result.UserId, Is.Not.Null);
        Assert.That(result.Errors, Is.Empty);
        users.Verify(x => x.AddToRoleAsync(It.Is<ApplicationUser>(u =>
            u.Id == result.UserId && u.Email == input.Email && u.DisplayName == "Sample User"), role), Times.Once);
        users.Verify(x => x.AddToRoleAsync(It.IsAny<ApplicationUser>(), RoleNames.Admin), Times.Never);
    }

    [Test]
    public async Task IdentityRejectionDoesNotAssignARoleOrDeleteAnExistingAccount()
    {
        var users = CreateManager();
        users.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Duplicate email" }));

        var result = await new RegistrationService(users.Object).RegisterAsync(Input(false));

        Assert.That(result.UserId, Is.Null);
        Assert.That(result.Errors, Is.EqualTo(new[] { "Duplicate email" }));
        users.Verify(x => x.AddToRoleAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
        users.Verify(x => x.DeleteAsync(It.IsAny<ApplicationUser>()), Times.Never);
    }

    [Test]
    public async Task RoleAssignmentFailureRollsBackNewUser()
    {
        var users = CreateManager();
        users.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        users.Setup(x => x.AddToRoleAsync(It.IsAny<ApplicationUser>(), RoleNames.Creator))
            .ReturnsAsync(IdentityResult.Failed());
        users.Setup(x => x.DeleteAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Success);

        var result = await new RegistrationService(users.Object).RegisterAsync(Input(true));

        Assert.That(result.UserId, Is.Null);
        Assert.That(result.Errors, Is.Not.Empty);
        users.Verify(x => x.DeleteAsync(It.Is<ApplicationUser>(u => u.Email == "user@example.test")), Times.Once);
    }

    [Test]
    public void RollbackFailureIsReported()
    {
        var users = CreateManager();
        users.Setup(x => x.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        users.Setup(x => x.AddToRoleAsync(It.IsAny<ApplicationUser>(), RoleNames.Listener))
            .ReturnsAsync(IdentityResult.Failed());
        users.Setup(x => x.DeleteAsync(It.IsAny<ApplicationUser>())).ReturnsAsync(IdentityResult.Failed());

        Assert.ThrowsAsync<InvalidOperationException>(() =>
            new RegistrationService(users.Object).RegisterAsync(Input(false)));
    }
}
