using System.Security.Claims;
using HotelManagementSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Infrastructure;

public sealed class PermissionService(HotelDbContext context)
{
    public async Task<bool> CanAsync(ClaimsPrincipal user, string permissionKey)
    {
        if (user.IsInRole("Admin"))
        {
            return true;
        }

        var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdClaim, out var userId))
        {
            return false;
        }

        var permission = await context.UserMenuPermissions
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.UserId == userId && item.MenuKey == permissionKey);

        return permission?.IsVisible ?? true;
    }
}
