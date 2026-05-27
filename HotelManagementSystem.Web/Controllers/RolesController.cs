using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Infrastructure.Data;
using HotelManagementSystem.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class RolesController(HotelDbContext context, PermissionService permissionService) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        ViewBag.CanEdit = await permissionService.CanAsync(User, "Action:EditRoles");
        ViewBag.CanUpdate = await permissionService.CanAsync(User, "Action:UpdateRoles");
        ViewBag.CanDelete = await permissionService.CanAsync(User, "Action:DeleteRoles");

        var query = context.Roles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(role => role.Name.Contains(q));
        }

        ViewBag.Query = q;
        return View(await query.OrderBy(role => role.Name).ToListAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Role model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateRoles"))
        {
            return Forbid();
        }

        model.Name = model.Name.Trim();
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            TempData["Error"] = "Role name is required.";
            return RedirectToAction(nameof(Index));
        }

        if (await context.Roles.AnyAsync(role => role.Name == model.Name))
        {
            TempData["Error"] = "Role already exists.";
            return RedirectToAction(nameof(Index));
        }

        context.Roles.Add(model);
        await context.SaveChangesAsync();
        TempData["Success"] = "Role added successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Role model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateRoles"))
        {
            return Forbid();
        }

        var role = await context.Roles.FindAsync(model.Id);
        if (role is null)
        {
            TempData["Error"] = "Role not found.";
            return RedirectToAction(nameof(Index));
        }

        var oldName = role.Name;
        var newName = model.Name.Trim();
        if (string.IsNullOrWhiteSpace(newName))
        {
            TempData["Error"] = "Role name is required.";
            return RedirectToAction(nameof(Index));
        }

        if (await context.Roles.AnyAsync(item => item.Id != model.Id && item.Name == newName))
        {
            TempData["Error"] = "Role already exists.";
            return RedirectToAction(nameof(Index));
        }

        role.Name = newName;
        var users = await context.Users.Where(user => user.Role == oldName).ToListAsync();
        foreach (var user in users)
        {
            user.Role = newName;
        }

        await context.SaveChangesAsync();
        TempData["Success"] = "Role updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await permissionService.CanAsync(User, "Action:DeleteRoles"))
        {
            return Forbid();
        }

        var role = await context.Roles.FindAsync(id);
        if (role is null)
        {
            return RedirectToAction(nameof(Index));
        }

        if (role.Name == "Admin")
        {
            TempData["Error"] = "Admin role cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        var assignedUserCount = await context.Users.CountAsync(user => user.Role == role.Name);
        if (assignedUserCount > 0)
        {
            TempData["Message"] = $"Role cannot be deleted because it is assigned to {assignedUserCount} user(s).";
            return RedirectToAction(nameof(Index));
        }

        context.Roles.Remove(role);
        await context.SaveChangesAsync();
        TempData["Success"] = "Role deleted successfully.";
        return RedirectToAction(nameof(Index));
    }
}
