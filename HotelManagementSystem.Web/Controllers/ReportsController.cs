using ClosedXML.Excel;
using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;
using HotelManagementSystem.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

[Authorize]
public sealed class ReportsController(HotelDbContext context) : Controller
{
    public async Task<IActionResult> RoomsReport(string? status, int? floor, bool export = false)
    {
        var query = context.Rooms.AsNoTracking()
            .Include(item => item.RoomType)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<RoomStatus>(status, out var roomStatus))
        {
            query = query.Where(item => item.Status == roomStatus);
        }

        if (floor is not null)
        {
            query = query.Where(item => item.Floor == floor.Value);
        }

        var rooms = await query
            .OrderBy(item => item.Floor)
            .ThenBy(item => item.RoomNumber)
            .ToListAsync();

        if (export)
        {
            var rows = rooms.Select(item => new[]
            {
                item.RoomNumber,
                item.RoomType?.Name ?? "-",
                item.Floor.ToString(),
                item.Status.ToString(),
                item.RatePerNight.ToString("F2"),
                item.MaxOccupancy.ToString(),
                string.IsNullOrWhiteSpace(item.BedType) ? "-" : item.BedType
            }).ToList();

            return ExportExcel(
                "Rooms Report",
                ["Room Number", "Room Type", "Floor", "Status", "Rate/Night", "Max Occupancy", "Bed Type"],
                rows,
                $"rooms-report-{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        }

        ViewBag.Status = status;
        ViewBag.Floor = floor;
        return View(rooms);
    }

    public async Task<IActionResult> CustomersReport(string? q, string? guestType, bool export = false)
    {
        var query = context.Customers.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(item =>
                item.FullName.Contains(q) ||
                item.PhoneNumber.Contains(q) ||
                (item.Email ?? "").Contains(q));
        }

        if (!string.IsNullOrWhiteSpace(guestType))
        {
            query = query.Where(item => (item.GuestType ?? "") == guestType);
        }

        var customers = await query
            .OrderBy(item => item.FullName)
            .ToListAsync();

        if (export)
        {
            var rows = customers.Select(item => new[]
            {
                item.FullName,
                item.PhoneNumber,
                item.Email ?? "-",
                item.GuestType ?? "-",
                item.IdProofType ?? "-",
                item.IdProofNumber ?? "-",
                item.Address ?? "-"
            }).ToList();

            return ExportExcel(
                "Customers Report",
                ["Full Name", "Phone", "Email", "Guest Type", "ID Type", "ID Number", "Address"],
                rows,
                $"customers-report-{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        }

        ViewBag.Query = q;
        ViewBag.GuestType = guestType;
        ViewBag.GuestTypes = customers
            .Select(item => item.GuestType)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct()
            .OrderBy(item => item)
            .ToList();
        return View(customers);
    }

    public async Task<IActionResult> BookingReport(DateTime? fromDate, DateTime? toDate, string? status, int? roomId, bool export = false)
    {
        var query = context.Bookings.AsNoTracking()
            .Include(item => item.Customer)
            .Include(item => item.Room)!.ThenInclude(item => item!.RoomType)
            .AsQueryable();

        if (fromDate is not null)
        {
            query = query.Where(item => item.CreatedAt >= fromDate.Value.Date);
        }

        if (toDate is not null)
        {
            var toExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(item => item.CreatedAt < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<BookingStatus>(status, out var bookingStatus))
        {
            query = query.Where(item => item.Status == bookingStatus);
        }

        if (roomId is not null)
        {
            query = query.Where(item => item.RoomId == roomId.Value);
        }

        var bookings = await query
            .OrderByDescending(item => item.CreatedAt)
            .ToListAsync();

        if (export)
        {
            var rows = bookings.Select(item => new[]
            {
                item.CreatedAt.ToString("yyyy-MM-dd HH:mm"),
                item.Customer?.FullName ?? "-",
                item.Room?.RoomNumber ?? "-",
                item.Room?.RoomType?.Name ?? "-",
                item.CheckInDate.ToString("yyyy-MM-dd"),
                item.CheckOutDate.ToString("yyyy-MM-dd"),
                item.AdvanceAmount.ToString("F2"),
                item.Status.ToString()
            }).ToList();

            return ExportExcel(
                "Booking Report",
                ["Booked At", "Customer", "Room", "Room Type", "Check-In", "Check-Out", "Advance", "Status"],
                rows,
                $"booking-report-{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        }

        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Status = status;
        ViewBag.RoomId = roomId;
        ViewBag.Rooms = await context.Rooms.AsNoTracking().OrderBy(item => item.RoomNumber).ToListAsync();
        return View(bookings);
    }

    public async Task<IActionResult> CheckInReport(DateTime? fromDate, DateTime? toDate, int? roomId, string? q, bool export = false)
    {
        var query = context.CheckIns.AsNoTracking()
            .Include(item => item.Booking)!.ThenInclude(item => item!.Customer)
            .Include(item => item.Booking)!.ThenInclude(item => item!.Room)
            .AsQueryable();

        if (fromDate is not null)
        {
            query = query.Where(item => item.CheckedInAt >= fromDate.Value.Date);
        }

        if (toDate is not null)
        {
            var toExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(item => item.CheckedInAt < toExclusive);
        }

        if (roomId is not null)
        {
            query = query.Where(item => item.Booking!.RoomId == roomId.Value);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(item =>
                item.Booking!.Customer!.FullName.Contains(q) ||
                item.Booking.Room!.RoomNumber.Contains(q));
        }

        var checkIns = await query
            .OrderByDescending(item => item.CheckedInAt)
            .ToListAsync();

        if (export)
        {
            var rows = checkIns.Select(item => new[]
            {
                item.CheckedInAt.ToString("yyyy-MM-dd HH:mm"),
                item.Booking?.Customer?.FullName ?? "-",
                item.Booking?.Room?.RoomNumber ?? "-",
                item.Booking?.CheckInDate.ToString("yyyy-MM-dd") ?? "-",
                item.Booking?.CheckOutDate.ToString("yyyy-MM-dd") ?? "-",
                item.Notes ?? "-"
            }).ToList();

            return ExportExcel(
                "Check-In Report",
                ["Checked-In At", "Customer", "Room", "Booking Check-In", "Booking Check-Out", "Notes"],
                rows,
                $"checkin-report-{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        }

        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.RoomId = roomId;
        ViewBag.Query = q;
        ViewBag.Rooms = await context.Rooms.AsNoTracking().OrderBy(item => item.RoomNumber).ToListAsync();
        return View(checkIns);
    }

    public async Task<IActionResult> CheckOutReport(DateTime? fromDate, DateTime? toDate, string? q, bool export = false)
    {
        var query = context.Invoices.AsNoTracking()
            .Include(item => item.Booking)!.ThenInclude(item => item!.Customer)
            .Include(item => item.Booking)!.ThenInclude(item => item!.Room)
            .Where(item => item.IsBillingDone)
            .AsQueryable();

        if (fromDate is not null)
        {
            query = query.Where(item => item.IssuedAt >= fromDate.Value.Date);
        }

        if (toDate is not null)
        {
            var toExclusive = toDate.Value.Date.AddDays(1);
            query = query.Where(item => item.IssuedAt < toExclusive);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(item =>
                (item.Booking != null && item.Booking.Customer != null && item.Booking.Customer.FullName.Contains(q)) ||
                (item.Booking != null && item.Booking.Room != null && item.Booking.Room.RoomNumber.Contains(q)));
        }

        var checkOuts = await query
            .OrderByDescending(item => item.IssuedAt)
            .ToListAsync();

        if (export)
        {
            var rows = checkOuts.Select(item => new[]
            {
                item.IssuedAt.ToString("yyyy-MM-dd HH:mm"),
                item.Booking?.Customer?.FullName ?? "-",
                item.Booking?.Room?.RoomNumber ?? "-",
                item.TotalAmount.ToString("F2"),
                string.IsNullOrWhiteSpace(item.PaymentMode) ? "-" : item.PaymentMode
            }).ToList();

            return ExportExcel(
                "Check-Out Report",
                ["Checked-Out At", "Customer", "Room", "Final Amount", "Payment Mode"],
                rows,
                $"checkout-report-{DateTime.Now:yyyyMMddHHmmss}.xlsx");
        }

        ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
        ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");
        ViewBag.Query = q;
        return View(checkOuts);
    }

    private FileContentResult ExportExcel(string sheetName, IReadOnlyList<string> headers, IReadOnlyList<string[]> rows, string fileName)
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add(sheetName);

        for (var col = 0; col < headers.Count; col++)
        {
            worksheet.Cell(1, col + 1).Value = headers[col];
        }

        for (var row = 0; row < rows.Count; row++)
        {
            for (var col = 0; col < headers.Count; col++)
            {
                worksheet.Cell(row + 2, col + 1).Value = rows[row][col];
            }
        }

        var headerRange = worksheet.Range(1, 1, 1, headers.Count);
        headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#0d6efd");
        headerRange.Style.Font.FontColor = XLColor.White;
        headerRange.Style.Font.Bold = true;
        headerRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;

        var usedRange = worksheet.RangeUsed();
        if (usedRange is not null)
        {
            usedRange.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
            usedRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
        }

        worksheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            fileName);
    }
}
