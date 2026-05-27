using HotelManagementSystem.Application.Security;
using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Infrastructure.Data;
using HotelManagementSystem.Web.Infrastructure;
using HotelManagementSystem.Web.ViewModels;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class UsersController(HotelDbContext context, IValidator<UserFormViewModel> userValidator) : Controller
{
    public async Task<IActionResult> Index(string? q)
    {
        ViewBag.Roles = await context.Roles.AsNoTracking().OrderBy(role => role.Name).ToListAsync();
        var query = context.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(user =>
                user.UserName.Contains(q) ||
                user.FullName.Contains(q) ||
                (user.Email != null && user.Email.Contains(q)) ||
                user.Role.Contains(q));
        }

        ViewBag.Query = q;
        return View(await query.OrderBy(user => user.UserName).ToListAsync());
    }

    public IActionResult Create()
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        var validation = await userValidator.ValidateAsync(model);
        validation.AddToModelState(ModelState);

        if (await context.Users.AnyAsync(user => user.UserName == model.UserName))
        {
            ModelState.AddModelError(nameof(model.UserName), "Username already exists.");
        }

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "User details are invalid.";
            return RedirectToAction(nameof(Index));
        }

        context.Users.Add(new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            UserName = model.UserName.Trim(),
            Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim(),
            PasswordHash = PasswordHashService.HashPassword(model.Password!),
            PasswordChangedAt = DateTime.UtcNow,
            Role = model.Role,
            IsActive = model.IsActive
        });

        await context.SaveChangesAsync();
        TempData["Success"] = "User created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UserFormViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var validation = await userValidator.ValidateAsync(model);
        validation.AddToModelState(ModelState);

        if (await context.Users.AnyAsync(user => user.Id != model.Id && user.UserName == model.UserName))
        {
            ModelState.AddModelError(nameof(model.UserName), "Username already exists.");
        }

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "User details are invalid.";
            return RedirectToAction(nameof(Index));
        }

        var user = await context.Users.FindAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        user.FullName = model.FullName.Trim();
        user.UserName = model.UserName.Trim();
        user.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
        user.Role = model.Role;
        user.IsActive = model.IsActive;

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            user.PasswordHash = PasswordHashService.HashPassword(model.Password);
            user.PasswordChangedAt = DateTime.UtcNow;
            user.PasswordResetOtpHash = null;
            user.PasswordResetOtpExpiresAt = null;
            user.PendingPasswordHash = null;
        }

        await context.SaveChangesAsync();
        TempData["Success"] = "User updated successfully.";
        return RedirectToAction(nameof(Index));
    }
}
