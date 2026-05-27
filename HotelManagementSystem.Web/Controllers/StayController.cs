using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;
using HotelManagementSystem.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

[Authorize]
public sealed class StayController(HotelDbContext context) : Controller
{
    public async Task<IActionResult> CheckIns()
    {
        var bookings = await context.Bookings.AsNoTracking()
            .Include(item => item.Customer)
            .Include(item => item.Room)
            .Where(item => item.Status == BookingStatus.Reserved)
            .OrderBy(item => item.CheckInDate)
            .ToListAsync();

        return View(bookings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(int id, bool printDeclaration = false)
    {
        var booking = await context.Bookings.Include(item => item.Room).FirstOrDefaultAsync(item => item.Id == id);
        if (booking is null)
        {
            return NotFound();
        }

        booking.Status = BookingStatus.CheckedIn;
        booking.Room!.Status = RoomStatus.Occupied;
        var checkIn = new CheckIn { BookingId = booking.Id, CheckedInAt = DateTime.UtcNow };
        context.CheckIns.Add(checkIn);
        await context.SaveChangesAsync();

        if (printDeclaration)
        {
            TempData["DeclarationUrl"] = Url.Action(nameof(CustomerDeclaration), new { id = checkIn.Id });
        }

        return RedirectToAction(nameof(CheckIns));
    }

    public async Task<IActionResult> CustomerDeclaration(int id)
    {
        var checkIn = await context.CheckIns.AsNoTracking()
            .Include(item => item.Booking!)
                .ThenInclude(item => item.Customer)
            .Include(item => item.Booking!)
                .ThenInclude(item => item.Room)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (checkIn?.Booking?.Customer is null)
        {
            return NotFound();
        }

        return View(checkIn);
    }

    public async Task<IActionResult> CheckOuts()
    {
        await Task.CompletedTask;
        return RedirectToAction("Invoices", "Billing");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut(int id)
    {
        var booking = await context.Bookings
            .Include(item => item.Room)
            .FirstOrDefaultAsync(item => item.Id == id);

        if (booking is null)
        {
            return NotFound();
        }

        var nights = Math.Max(1, booking.CheckOutDate.DayNumber - booking.CheckInDate.DayNumber);
        var subTotal = nights * booking.Room!.RatePerNight;
        var tax = decimal.Round(subTotal * 0.12m, 2);
        var total = subTotal + tax - booking.AdvanceAmount;
        var todayStart = DateTime.Today;
        var tomorrowStart = todayStart.AddDays(1);
        var dailySequence = await context.Invoices.CountAsync(item => item.IssuedAt >= todayStart && item.IssuedAt < tomorrowStart) + 1;

        context.Invoices.Add(new Invoice
        {
            BookingId = booking.Id,
            InvoiceNumber = $"INV{DateTime.Now:ddMMyy}{dailySequence:0000}",
            SubTotal = subTotal,
            TaxAmount = tax,
            RestaurantAmount = 0,
            AmenitiesAmount = 0,
            PaymentMode = "Card",
            TotalAmount = total
        });
        context.CheckOuts.Add(new CheckOut
        {
            BookingId = booking.Id,
            FinalAmount = total
        });

        booking.Status = BookingStatus.CheckedOut;
        booking.Room.Status = RoomStatus.Cleaning;

        await context.SaveChangesAsync();
        return RedirectToAction("Invoices", "Billing");
    }
}
