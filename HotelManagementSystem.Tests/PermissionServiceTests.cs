using System.Security.Claims;
using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Web.Infrastructure;

namespace HotelManagementSystem.Tests;

[TestClass]
public sealed class PermissionServiceTests
{
    [TestMethod]
    public async Task CanAsync_ReturnsTrue_ForAdmin()
    {
        await using var context = TestDbContextFactory.Create();
        var service = new PermissionService(context);
        var user = BuildUser(1, "Admin");

        var canAccess = await service.CanAsync(user, "Menu:Billing");

        Assert.IsTrue(canAccess);
    }

    [TestMethod]
    public async Task CanAsync_ReturnsFalse_WhenUserIdClaimIsMissing()
    {
        await using var context = TestDbContextFactory.Create();
        var service = new PermissionService(context);
        var user = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, "Receptionist")], "Test"));

        var canAccess = await service.CanAsync(user, "Menu:Billing");

        Assert.IsFalse(canAccess);
    }

    [TestMethod]
    public async Task CanAsync_ReturnsTrue_WhenNoExplicitPermissionExists()
    {
        await using var context = TestDbContextFactory.Create();
        var service = new PermissionService(context);

        var canAccess = await service.CanAsync(BuildUser(7), "Menu:Billing");

        Assert.IsTrue(canAccess);
    }

    [TestMethod]
    public async Task CanAsync_ReturnsStoredVisibility_WhenPermissionExists()
    {
        await using var context = TestDbContextFactory.Create();
        context.UserMenuPermissions.Add(new UserMenuPermission
        {
            UserId = 7,
            MenuKey = "Menu:Billing",
            IsVisible = false
        });
        await context.SaveChangesAsync();
        var service = new PermissionService(context);

        var canAccess = await service.CanAsync(BuildUser(7), "Menu:Billing");

        Assert.IsFalse(canAccess);
    }

    private static ClaimsPrincipal BuildUser(int userId, string role = "Receptionist")
    {
        return new ClaimsPrincipal(new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        ], "Test"));
    }
}
