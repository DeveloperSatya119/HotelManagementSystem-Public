using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

[Authorize]
public sealed class BusinessDayController(HotelDbContext context) : Controller
{
    public async Task<IActionResult> Index()
    {
        var days = await context.BusinessDays.AsNoTracking()
            .OrderByDescending(day => day.BusinessDate)
            .Take(30)
            .ToListAsync();

        ViewBag.Today = DateOnly.FromDateTime(DateTime.Today);
        ViewBag.OpenDay = await context.BusinessDays.AsNoTracking().FirstOrDefaultAsync(day => !day.IsClosed);

        return View(days);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> StartDay()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var hasOpenDay = await context.BusinessDays.AnyAsync(day => !day.IsClosed);
        if (!hasOpenDay && !await context.BusinessDays.AnyAsync(day => day.BusinessDate == today))
        {
            context.BusinessDays.Add(new BusinessDay
            {
                BusinessDate = today,
                StartedBy = User.Identity?.Name ?? "System"
            });
            await context.SaveChangesAsync();
            TempData["Success"] = "Start of day completed.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseDay(int id)
    {
        var day = await context.BusinessDays.FindAsync(id);
        if (day is not null && !day.IsClosed)
        {
            day.IsClosed = true;
            day.ClosedBy = User.Identity?.Name ?? "System";
            day.ClosedAt = DateTime.Now;
            await context.SaveChangesAsync();
            TempData["Success"] = "Close of day completed.";
        }

        return RedirectToAction(nameof(Index));
    }
}
