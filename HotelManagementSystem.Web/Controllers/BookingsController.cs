using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;
using HotelManagementSystem.Infrastructure.Data;
using HotelManagementSystem.Web.Infrastructure;
using HotelManagementSystem.Web.ViewModels;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

[Authorize]
public sealed class BookingsController(
    HotelDbContext context,
    IValidator<BookingFormViewModel> bookingValidator,
    PermissionService permissionService) : Controller
{
    public async Task<IActionResult> Index(string? q, string? status)
    {
        ViewBag.CanEdit = await permissionService.CanAsync(User, "Action:EditBookings");
        ViewBag.CanUpdate = await permissionService.CanAsync(User, "Action:UpdateBookings");
        ViewBag.Customers = await context.Customers.AsNoTracking().OrderBy(item => item.FullName).ToListAsync();
        ViewBag.Rooms = await context.Rooms.AsNoTracking().Include(item => item.RoomType).OrderBy(item => item.RoomNumber).ToListAsync();
        var maxBookingId = await context.Bookings.AsNoTracking().MaxAsync(item => (int?)item.Id) ?? 0;
        var nextBookingNumber = maxBookingId + 1;
        ViewBag.NextBookingCode = $"PR{DateTime.Now:ddMMyy}{nextBookingNumber:D5}";
        var query = context.Bookings
            .AsNoTracking()
            .Include(item => item.Customer)
            .Include(item => item.Guests).ThenInclude(item => item.Customer)
            .Include(item => item.Room).ThenInclude(item => item!.RoomType)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(booking =>
                booking.Customer!.FullName.Contains(q) ||
                booking.Room!.RoomNumber.Contains(q));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BookingStatus>(status, out var bookingStatus))
        {
            query = query.Where(booking => booking.Status == bookingStatus);
        }

        ViewBag.Query = q;
        ViewBag.Status = status;
        var bookings = await query
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync();

        var checkedOutBookingIds = await context.Invoices
            .AsNoTracking()
            .Where(item => item.IsBillingDone)
            .Select(item => item.BookingId)
            .Distinct()
            .ToListAsync();

        var checkedOutBookingIdSet = checkedOutBookingIds.ToHashSet();
        foreach (var booking in bookings.Where(item => checkedOutBookingIdSet.Contains(item.Id)))
        {
            booking.Status = BookingStatus.CheckedOut;
        }

        return View(bookings);
    }

    public IActionResult Details(int id)
    {
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Create()
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingFormViewModel model)
    {
        if (model.CheckInDateTime != default)
        {
            model.CheckInDate = DateOnly.FromDateTime(model.CheckInDateTime);
        }

        if (model.CheckOutDateTime != default)
        {
            model.CheckOutDate = DateOnly.FromDateTime(model.CheckOutDateTime);
        }

        var validation = await bookingValidator.ValidateAsync(model);
        validation.AddToModelState(ModelState);

        if (model.CheckInDateTime < DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.CheckInDateTime), "Check-in date time cannot be earlier than today.");
        }

        var overlaps = await context.Bookings.AnyAsync(booking =>
            booking.RoomId == model.RoomId &&
            booking.Status != BookingStatus.Cancelled &&
            booking.Status != BookingStatus.CheckedOut &&
            booking.CheckInDate < model.CheckOutDate &&
            model.CheckInDate < booking.CheckOutDate);

        if (overlaps)
        {
            ModelState.AddModelError(nameof(model.RoomId), "Selected room is not available for the selected dates.");
        }

        var bookingGuests = await ResolveGuestCustomersAsync(model);
        if (bookingGuests.Count == 0)
        {
            ModelState.AddModelError(nameof(model.Guests), "At least one guest is required.");
        }

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Booking details are invalid.";
            return RedirectToAction(nameof(Index));
        }

        var primaryCustomerId = bookingGuests[0].Customer.Id;
        var booking = new Booking
        {
            CustomerId = primaryCustomerId,
            RoomId = model.RoomId,
            CheckInDate = model.CheckInDate,
            CheckOutDate = model.CheckOutDate,
            AdvanceAmount = model.AdvanceAmount,
            Status = BookingStatus.Reserved
        };

        for (var index = 0; index < bookingGuests.Count; index++)
        {
            var guest = bookingGuests[index];
            booking.Guests.Add(new BookingGuest
            {
                CustomerId = guest.Customer.Id,
                IsPrimary = index == 0,
                RelationshipToPrimary = index == 0 ? "Self" : guest.Relationship
            });
        }

        context.Bookings.Add(booking);

        await context.SaveChangesAsync();
        TempData["Success"] = "Booking created successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<List<ResolvedBookingGuest>> ResolveGuestCustomersAsync(BookingFormViewModel model)
    {
        var customers = new List<ResolvedBookingGuest>();

        foreach (var guest in model.Guests)
        {
            Customer? customer = null;
            if (guest.ExistingCustomerId is > 0)
            {
                customer = await context.Customers.FindAsync(guest.ExistingCustomerId.Value);
            }

            if (customer is null && !string.IsNullOrWhiteSpace(guest.FullName))
            {
                customer = new Customer
                {
                    CustomerUniqueId = await GenerateCustomerUniqueIdAsync(),
                    FullName = guest.FullName.Trim(),
                    PhoneNumber = guest.PhoneNumber.Trim(),
                    Email = guest.Email,
                    Address = guest.Address,
                    Age = guest.Age,
                    IdProofType = guest.IdProofType,
                    IdProofNumber = guest.IdProofNumber,
                    DiscountAmount = guest.DiscountAmount
                };
                context.Customers.Add(customer);
                await context.SaveChangesAsync();
            }

            if (customer is not null && customers.All(item => item.Customer.Id != customer.Id))
            {
                customers.Add(new ResolvedBookingGuest(
                    customer,
                    string.IsNullOrWhiteSpace(guest.RelationshipToPrimary) ? "Guest" : guest.RelationshipToPrimary.Trim()));
            }
        }

        return customers;
    }

    private async Task<string> GenerateCustomerUniqueIdAsync()
    {
        var prefix = $"PRUI{DateTime.Today:ddMMyyyy}";
        var latestId = await context.Customers
            .AsNoTracking()
            .Where(customer => customer.CustomerUniqueId != null && customer.CustomerUniqueId.StartsWith(prefix))
            .OrderByDescending(customer => customer.CustomerUniqueId)
            .Select(customer => customer.CustomerUniqueId)
            .FirstOrDefaultAsync();

        var nextSequence = 1;
        if (!string.IsNullOrWhiteSpace(latestId) &&
            latestId.Length >= prefix.Length + 5 &&
            int.TryParse(latestId[^5..], out var currentSequence))
        {
            nextSequence = currentSequence + 1;
        }

        return $"{prefix}{nextSequence:00000}";
    }

    private sealed record ResolvedBookingGuest(Customer Customer, string Relationship);

    public IActionResult Edit(int id)
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, BookingFormViewModel model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateBookings"))
        {
            TempData["Error"] = "You do not have permission to update bookings.";
            return RedirectToAction(nameof(Index));
        }

        if (id != model.Id)
        {
            return BadRequest();
        }

        var validation = await bookingValidator.ValidateAsync(model);
        validation.AddToModelState(ModelState);

        var overlaps = await context.Bookings.AnyAsync(booking =>
            booking.Id != model.Id &&
            booking.RoomId == model.RoomId &&
            booking.Status != BookingStatus.Cancelled &&
            booking.Status != BookingStatus.CheckedOut &&
            booking.CheckInDate < model.CheckOutDate &&
            model.CheckInDate < booking.CheckOutDate);

        if (overlaps)
        {
            ModelState.AddModelError(nameof(model.RoomId), "Selected room is not available for the selected dates.");
        }

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Booking details are invalid.";
            return RedirectToAction(nameof(Index));
        }

        var bookingToUpdate = await context.Bookings.FindAsync(id);
        if (bookingToUpdate is null)
        {
            return NotFound();
        }

        bookingToUpdate.CustomerId = model.CustomerId;
        bookingToUpdate.RoomId = model.RoomId;
        bookingToUpdate.CheckInDate = model.CheckInDate;
        bookingToUpdate.CheckOutDate = model.CheckOutDate;
        bookingToUpdate.AdvanceAmount = model.AdvanceAmount;

        await context.SaveChangesAsync();
        TempData["Success"] = "Booking updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var booking = await context.Bookings.FindAsync(id);
        if (booking is null)
        {
            return NotFound();
        }

        booking.Status = BookingStatus.Cancelled;
        await context.SaveChangesAsync();
        TempData["Success"] = "Booking cancelled successfully.";
        return RedirectToAction(nameof(Index));
    }
}
