using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;
using HotelManagementSystem.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QRCoder;
using System.Net;
using System.Net.Mail;
using System.Text.Json;

namespace HotelManagementSystem.Web.Controllers;

[Authorize]
public sealed class BillingController(HotelDbContext context, IWebHostEnvironment environment) : Controller
{
    private const string RoomTaxName = "Room";
    private const string RestaurantTaxName = "Restaurant Amount";
    private const string AmenitiesTaxName = "Amenities Amount";
    private const string AdvanceTaxName = "Advanced Amount";
    private const string SgstTaxName = "SGST";
    private const string CgstTaxName = "CGST";
    private const string SmtpServerKey = "PasswordEmail:SmtpServer";
    private const string SmtpPortKey = "PasswordEmail:Port";
    private const string SmtpSenderEmailKey = "PasswordEmail:SenderEmail";
    private const string SmtpSenderPasswordKey = "PasswordEmail:SenderPassword";
    private const string SmtpEnableSslKey = "PasswordEmail:EnableSsl";
    private const string InvoiceSubjectKey = "PasswordEmail:InvoiceSubject";
    private const string InvoiceBodyKey = "PasswordEmail:InvoiceBody";
    private const string DefaultInvoiceBody = """
        Dear {FullName},

        Please find attached your invoice copy.

        Invoice No: {InvoiceNo}
        Customer ID: {CustomerId}
        Room No: {RoomNo}
        Check-In Date: {CheckInDate}
        Check-Out Date: {CheckOutDate}
        Restaurant Amount: {RestaurantAmount}
        Amenities Amount: {AmenitiesAmount}
        Tax Amount: {TaxAmount}
        Total Amount: {TotalAmount}
        Payment Mode: {PaymentMode}

        Thank you for staying with us.
        """;

    public async Task<IActionResult> Invoices()
    {
        var gstSettings = await LoadGstTaxSettingsAsync();
        await EnsureDraftInvoicesForCheckedInBookingsAsync(gstSettings);

        ViewBag.IsAdmin = User.IsInRole("Admin");
        ViewBag.GstSettings = gstSettings;

        var paymentModes = await context.Invoices
            .AsNoTracking()
            .GroupBy(invoice => invoice.BookingId)
            .Select(group => new
            {
                BookingId = group.Key,
                PaymentMode = group
                    .OrderByDescending(invoice => invoice.IssuedAt)
                    .Select(invoice => invoice.PaymentMode)
                    .FirstOrDefault() ?? "Cash"
            })
            .ToDictionaryAsync(item => item.BookingId, item => item.PaymentMode);

        ViewBag.PaidBookingIds = await context.Payments
            .AsNoTracking()
            .Select(payment => payment.BookingId)
            .Distinct()
            .ToListAsync();
        ViewBag.PaymentModes = paymentModes;

        var invoices = await context.Invoices.AsNoTracking()
            .Include(item => item.Booking)!.ThenInclude(item => item!.Customer)
            .Include(item => item.Booking)!.ThenInclude(item => item!.Room)!.ThenInclude(item => item!.RoomType)
            .Include(item => item.Booking)!.ThenInclude(item => item!.Guests)
            .Include(item => item.LineItems)
            .OrderByDescending(item => item.IssuedAt)
            .ToListAsync();
        ViewBag.InvoiceQrCodes = invoices.ToDictionary(item => item.Id, BuildCustomerQrCodeDataUrl);

        return View(invoices);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UndoCheckIn(int bookingId)
    {
        if (!User.IsInRole("Admin"))
        {
            TempData["Error"] = "Only admin users can undo check-in.";
            return RedirectToAction(nameof(Invoices));
        }

        var booking = await context.Bookings
            .Include(item => item.Room)
            .FirstOrDefaultAsync(item => item.Id == bookingId);
        if (booking is null)
        {
            return NotFound();
        }

        if (booking.Status != BookingStatus.CheckedIn)
        {
            TempData["Error"] = "Only checked-in bookings can be undone.";
            return RedirectToAction(nameof(Invoices));
        }

        var hasPayment = await context.Payments.AnyAsync(item => item.BookingId == bookingId);
        var hasClosedInvoice = await context.Invoices.AnyAsync(item => item.BookingId == bookingId && item.IsBillingDone);
        if (hasPayment || hasClosedInvoice)
        {
            TempData["Error"] = "Check-in cannot be undone after billing or payment is completed.";
            return RedirectToAction(nameof(Invoices));
        }

        var invoices = await context.Invoices
            .Include(item => item.LineItems)
            .Where(item => item.BookingId == bookingId)
            .ToListAsync();
        context.InvoiceLineItems.RemoveRange(invoices.SelectMany(item => item.LineItems));
        context.Invoices.RemoveRange(invoices);

        var checkIns = await context.CheckIns
            .Where(item => item.BookingId == bookingId)
            .ToListAsync();
        context.CheckIns.RemoveRange(checkIns);

        booking.Status = BookingStatus.Reserved;
        if (booking.Room is not null)
        {
            booking.Room.Status = RoomStatus.Available;
        }

        await context.SaveChangesAsync();
        TempData["Success"] = "Check-in undone successfully.";
        return RedirectToAction(nameof(Invoices));
    }

    private async Task EnsureDraftInvoicesForCheckedInBookingsAsync(IReadOnlyList<GstTaxSetting> gstSettings)
    {
        var checkedInBookings = await context.Bookings
            .Include(item => item.Room)
            .Where(item => item.Status == BookingStatus.CheckedIn)
            .ToListAsync();

        if (checkedInBookings.Count == 0)
        {
            return;
        }

        var checkedInBookingIds = checkedInBookings.Select(item => item.Id).ToList();
        var existingInvoiceBookingIds = await context.Invoices
            .Where(item => checkedInBookingIds.Contains(item.BookingId))
            .Select(item => item.BookingId)
            .ToListAsync();

        var newInvoices = new List<Invoice>();
        foreach (var booking in checkedInBookings.Where(item => !existingInvoiceBookingIds.Contains(item.Id)))
        {
            var nights = Math.Max(1, booking.CheckOutDate.DayNumber - booking.CheckInDate.DayNumber);
            var subTotal = nights * (booking.Room?.RatePerNight ?? 0m);
            var tax = CalculateTax(subTotal, FindTaxSetting(gstSettings, RoomTaxName));
            var total = subTotal + tax - booking.AdvanceAmount;

            newInvoices.Add(new Invoice
            {
                BookingId = booking.Id,
                InvoiceNumber = $"TEMP-{booking.Id}",
                SubTotal = subTotal,
                TaxAmount = tax,
                RestaurantAmount = 0,
                AmenitiesAmount = 0,
                PaymentMode = "Card",
                IsBillingDone = false,
                TotalAmount = total
            });
        }

        if (newInvoices.Count > 0)
        {
            context.Invoices.AddRange(newInvoices);
            await context.SaveChangesAsync();
        }
    }

    public async Task<IActionResult> Payments()
    {
        var payments = await context.Payments.AsNoTracking()
            .Include(item => item.Booking)!.ThenInclude(item => item!.Customer)
            .OrderByDescending(item => item.PaidAt)
            .ToListAsync();

        return View(payments);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateInvoiceExtras(
        int invoiceId,
        decimal restaurantAmount,
        decimal amenitiesAmount,
        RoomStatus roomStatus = RoomStatus.Cleaning,
        string paymentMode = "Card",
        bool generateInvoice = false,
        string? restaurantItemsJson = null,
        string? amenitiesItemsJson = null)
    {
        if (restaurantAmount < 0 || amenitiesAmount < 0)
        {
            TempData["Error"] = "Restaurant and amenities amount must be zero or greater.";
            return RedirectToAction(nameof(Invoices));
        }

        var gstSettings = await LoadGstTaxSettingsAsync();
        var invoice = await context.Invoices.FirstOrDefaultAsync(item => item.Id == invoiceId);
        if (invoice is null)
        {
            return NotFound();
        }

        var booking = await context.Bookings
            .Include(item => item.Room)
            .FirstOrDefaultAsync(item => item.Id == invoice.BookingId);
        if (booking?.Room is not null)
        {
            booking.Room.Status = roomStatus;
        }

        if (generateInvoice && !invoice.IsBillingDone)
        {
            TempData["Error"] = "Save billing details before generating invoice.";
            return RedirectToAction(nameof(Invoices));
        }

        if (generateInvoice || !IsInvoiceInNewFormat(invoice.InvoiceNumber))
        {
            invoice.InvoiceNumber = BuildInvoiceNumber(invoice.IssuedAt, invoice.Id);
        }

        var existingLineItems = await context.InvoiceLineItems
            .Where(item => item.InvoiceId == invoice.Id)
            .ToListAsync();
        context.InvoiceLineItems.RemoveRange(existingLineItems);

        var restaurantItems = ParseLineItems(invoice.Id, "Restaurant", restaurantItemsJson, FindTaxSetting(gstSettings, RestaurantTaxName));
        var amenitiesItems = ParseLineItems(invoice.Id, "Amenities", amenitiesItemsJson, FindTaxSetting(gstSettings, AmenitiesTaxName));
        var roomTax = CalculateTax(invoice.SubTotal, FindTaxSetting(gstSettings, RoomTaxName));
        var restaurantBaseAmount = restaurantItems.Count > 0 ? restaurantItems.Sum(item => item.Amount) : restaurantAmount;
        var amenitiesBaseAmount = amenitiesItems.Count > 0 ? amenitiesItems.Sum(item => item.Amount) : amenitiesAmount;
        var restaurantTax = restaurantItems.Sum(item => item.TaxAmount);
        var amenitiesTax = amenitiesItems.Sum(item => item.TaxAmount);

        invoice.RestaurantAmount = decimal.Round(restaurantBaseAmount, 2);
        invoice.AmenitiesAmount = decimal.Round(amenitiesBaseAmount, 2);
        invoice.TaxAmount = decimal.Round(roomTax + restaurantTax + amenitiesTax, 2);
        invoice.TotalAmount = decimal.Round(invoice.SubTotal + invoice.TaxAmount + invoice.RestaurantAmount + invoice.AmenitiesAmount - (booking?.AdvanceAmount ?? 0m), 2);
        invoice.PaymentMode = string.IsNullOrWhiteSpace(paymentMode) ? "Card" : paymentMode.Trim();
        if (!generateInvoice)
        {
            invoice.IsBillingDone = true;
            if (booking is not null)
            {
                booking.Status = BookingStatus.CheckedOut;
            }
        }

        var payment = await context.Payments.FirstOrDefaultAsync(item => item.BookingId == invoice.BookingId);
        if (payment is not null)
        {
            payment.Amount = invoice.TotalAmount;
            payment.PaymentMode = invoice.PaymentMode;
        }
        else if (!generateInvoice)
        {
            context.Payments.Add(new Payment
            {
                BookingId = invoice.BookingId,
                Amount = invoice.TotalAmount,
                PaymentMode = invoice.PaymentMode
            });
        }

        if (restaurantItems.Count > 0 || amenitiesItems.Count > 0)
        {
            context.InvoiceLineItems.AddRange(restaurantItems);
            context.InvoiceLineItems.AddRange(amenitiesItems);
        }

        await context.SaveChangesAsync();

        if (generateInvoice)
        {
            return RedirectToAction(nameof(InvoicePreview), new { id = invoice.Id });
        }

        TempData["Success"] = generateInvoice ? "Invoice generated successfully." : "Invoice extras updated successfully.";
        return RedirectToAction(nameof(Invoices));
    }

    public async Task<IActionResult> InvoicePreview(int id)
    {
        var invoice = await LoadInvoiceForOutputAsync(id);
        if (invoice is null)
        {
            return NotFound();
        }

        ViewBag.CustomerQrCodeDataUrl = BuildCustomerQrCodeDataUrl(invoice);
        return View(invoice);
    }

    public async Task<IActionResult> InvoicePdfPreview(int id)
    {
        var invoice = await LoadInvoiceForOutputAsync(id);
        if (invoice is null)
        {
            return NotFound();
        }

        var invoiceNumber = IsInvoiceInNewFormat(invoice.InvoiceNumber)
            ? invoice.InvoiceNumber
            : BuildInvoiceNumber(invoice.IssuedAt, invoice.Id);
        var gstSettings = await LoadGstTaxSettingsAsync();
        var pdfBytes = BuildInvoicePdf(invoice, LoadHotelLogoBytes(), gstSettings, GetCurrentUserFullName());
        Response.Headers["Content-Disposition"] = $"inline; filename=\"{invoiceNumber}.pdf\"";
        return File(pdfBytes, "application/pdf");
    }

    public async Task<IActionResult> DownloadInvoice(int id)
    {
        var invoice = await LoadInvoiceForOutputAsync(id);
        if (invoice is null)
        {
            return NotFound();
        }

        var invoiceNumber = IsInvoiceInNewFormat(invoice.InvoiceNumber)
            ? invoice.InvoiceNumber
            : BuildInvoiceNumber(invoice.IssuedAt, invoice.Id);
        var gstSettings = await LoadGstTaxSettingsAsync();
        var pdfBytes = BuildInvoicePdf(invoice, LoadHotelLogoBytes(), gstSettings, GetCurrentUserFullName());
        return File(pdfBytes, "application/pdf", $"{invoiceNumber}.pdf");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendInvoiceEmail(int id, bool returnToPreview = false)
    {
        var invoice = await LoadInvoiceForOutputAsync(id);
        if (invoice is null)
        {
            return NotFound();
        }

        if (!invoice.IsBillingDone)
        {
            TempData["Error"] = "Invoice email can be sent only after checkout billing is saved.";
            return RedirectAfterInvoiceEmail(id, returnToPreview);
        }

        var customer = invoice.Booking?.Customer;
        if (string.IsNullOrWhiteSpace(customer?.Email))
        {
            TempData["Error"] = "Customer email address is not available.";
            return RedirectAfterInvoiceEmail(id, returnToPreview);
        }

        var settings = await LoadSenderEmailSettingsAsync();
        if (!settings.IsConfigured)
        {
            TempData["Error"] = "Email settings are not configured. Update Administration > Email Settings.";
            return RedirectAfterInvoiceEmail(id, returnToPreview);
        }

        var invoiceNumber = IsInvoiceInNewFormat(invoice.InvoiceNumber)
            ? invoice.InvoiceNumber
            : BuildInvoiceNumber(invoice.IssuedAt, invoice.Id);
        var gstSettings = await LoadGstTaxSettingsAsync();
        var pdfBytes = BuildInvoicePdf(invoice, LoadHotelLogoBytes(), gstSettings, GetCurrentUserFullName());

        try
        {
            await SendInvoiceEmailAsync(settings, invoice, customer.Email, invoiceNumber, pdfBytes);
            TempData["Success"] = $"Invoice email sent to {customer.Email}.";
        }
        catch (Exception ex) when (ex is SmtpException or InvalidOperationException)
        {
            TempData["Error"] = $"Unable to send invoice email: {ex.Message}";
        }

        return RedirectAfterInvoiceEmail(id, returnToPreview);
    }

    private IActionResult RedirectAfterInvoiceEmail(int id, bool returnToPreview)
    {
        return returnToPreview
            ? RedirectToAction(nameof(InvoicePreview), new { id })
            : RedirectToAction(nameof(Invoices));
    }

    private string GetCurrentUserFullName()
    {
        return User.FindFirst(System.Security.Claims.ClaimTypes.GivenName)?.Value
               ?? User.Identity?.Name
               ?? "ADMIN";
    }

    private async Task<Invoice?> LoadInvoiceForOutputAsync(int id)
    {
        return await context.Invoices
            .AsNoTracking()
            .Include(item => item.Booking)!.ThenInclude(item => item!.Customer)
            .Include(item => item.Booking)!.ThenInclude(item => item!.Room)!.ThenInclude(item => item!.RoomType)
            .Include(item => item.Booking)!.ThenInclude(item => item!.Guests)
            .Include(item => item.LineItems)
            .FirstOrDefaultAsync(item => item.Id == id);
    }

    private static string BuildInvoiceNumber(DateTime issuedAt, int invoiceId)
    {
        return $"INV{issuedAt:ddMMyy}{invoiceId:0000}";
    }

    private static bool IsInvoiceInNewFormat(string invoiceNumber)
    {
        return !string.IsNullOrWhiteSpace(invoiceNumber) &&
               System.Text.RegularExpressions.Regex.IsMatch(invoiceNumber, "^INV\\d{10}$");
    }

    private static List<InvoiceLineItem> ParseLineItems(int invoiceId, string category, string? itemsJson, GstTaxSetting? taxSetting)
    {
        if (string.IsNullOrWhiteSpace(itemsJson))
        {
            return [];
        }

        try
        {
            var items = JsonSerializer.Deserialize<List<InvoiceLineItemInput>>(itemsJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? [];
            return items
                .Where(item => !string.IsNullOrWhiteSpace(item.Name) && item.Qty > 0 && item.Price >= 0)
                .Select(item =>
                {
                    var serviceDate = DateOnly.FromDateTime(DateTime.Today);
                    if (!string.IsNullOrWhiteSpace(item.Date) && DateOnly.TryParse(item.Date, out var parsed))
                    {
                        serviceDate = parsed;
                    }

                    var amount = item.Amount > 0 ? item.Amount : decimal.Round(item.Qty * item.Price, 2);
                    var taxAmount = CalculateTax(amount, taxSetting);
                    var totalAmount = decimal.Round(amount + taxAmount, 2);
                    return new InvoiceLineItem
                    {
                        InvoiceId = invoiceId,
                        Category = category,
                        ItemName = item.Name.Trim(),
                        ServiceDate = serviceDate,
                        Quantity = item.Qty,
                        Price = item.Price,
                        Amount = amount,
                        TaxRate = taxSetting?.Value ?? 0,
                        TaxAmount = taxAmount,
                        TotalAmount = totalAmount
                    };
                })
                .ToList();
        }
        catch
        {
            return [];
        }
    }

    private sealed class InvoiceLineItemInput
    {
        public string Name { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public decimal Qty { get; set; }
        public decimal Price { get; set; }
        public decimal Amount { get; set; }
        public decimal TaxAmount { get; set; }
        public decimal TotalAmount { get; set; }
    }

    private byte[]? LoadHotelLogoBytes()
    {
        try
        {
            var logoPath = Path.Combine(environment.WebRootPath, "images", "invoice-logo.png");
            return System.IO.File.Exists(logoPath) ? System.IO.File.ReadAllBytes(logoPath) : null;
        }
        catch
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<GstTaxSetting>> LoadGstTaxSettingsAsync()
    {
        await EnsureDefaultGstTaxesAsync();
        return await context.GstTaxSettings.AsNoTracking().OrderBy(item => item.Name).ToListAsync();
    }

    private async Task EnsureDefaultGstTaxesAsync()
    {
        if (await context.GstTaxSettings.AnyAsync())
        {
            return;
        }

        var defaults = new[]
        {
            new GstTaxSetting { Name = RoomTaxName, ValueType = "Percent", Value = 18 },
            new GstTaxSetting { Name = RestaurantTaxName, ValueType = "Percent", Value = 18 },
            new GstTaxSetting { Name = AmenitiesTaxName, ValueType = "Percent", Value = 18 },
            new GstTaxSetting { Name = AdvanceTaxName, ValueType = "Percent", Value = 0 },
            new GstTaxSetting { Name = SgstTaxName, ValueType = "Percent", Value = 9 },
            new GstTaxSetting { Name = CgstTaxName, ValueType = "Percent", Value = 9 }
        };

        var existingNames = await context.GstTaxSettings.AsNoTracking().Select(item => item.Name).ToListAsync();
        var missing = defaults
            .Where(item => !existingNames.Any(existing => string.Equals(existing, item.Name, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (missing.Count == 0)
        {
            return;
        }

        context.GstTaxSettings.AddRange(missing);
        await context.SaveChangesAsync();
    }

    private static GstTaxSetting? FindTaxSetting(IReadOnlyList<GstTaxSetting> settings, string name)
    {
        return settings.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
    }

    private static decimal CalculateTax(decimal amount, GstTaxSetting? setting)
    {
        if (setting is null || amount <= 0)
        {
            return 0m;
        }

        return string.Equals(setting.ValueType, "INR", StringComparison.OrdinalIgnoreCase)
            ? decimal.Round(setting.Value, 2)
            : decimal.Round(amount * setting.Value / 100m, 2);
    }

    private async Task<SenderEmailSettings> LoadSenderEmailSettingsAsync()
    {
        var values = await context.ApplicationSettings
            .AsNoTracking()
            .Where(setting => setting.Key.StartsWith("PasswordEmail:"))
            .ToDictionaryAsync(setting => setting.Key, setting => setting.Value);

        return new SenderEmailSettings(
            values.GetValueOrDefault(SmtpServerKey) ?? string.Empty,
            int.TryParse(values.GetValueOrDefault(SmtpPortKey), out var port) ? port : 587,
            values.GetValueOrDefault(SmtpSenderEmailKey) ?? string.Empty,
            values.GetValueOrDefault(SmtpSenderPasswordKey) ?? string.Empty,
            !bool.TryParse(values.GetValueOrDefault(SmtpEnableSslKey), out var enableSsl) || enableSsl,
            values.GetValueOrDefault(InvoiceSubjectKey) ?? "Invoice {InvoiceNo}",
            values.GetValueOrDefault(InvoiceBodyKey) ?? DefaultInvoiceBody);
    }

    private static async Task SendInvoiceEmailAsync(
        SenderEmailSettings settings,
        Invoice invoice,
        string recipientEmail,
        string invoiceNumber,
        byte[] pdfBytes)
    {
        var booking = invoice.Booking;
        var customer = booking?.Customer;
        var room = booking?.Room;
        var checkIn = booking is null ? "-" : booking.CheckInDate.ToString("dd/MM/yyyy");
        var checkOut = booking is null ? "-" : booking.CheckOutDate.ToString("dd/MM/yyyy");
        var roomNumber = room?.RoomNumber ?? "-";
        var paymentMode = string.IsNullOrWhiteSpace(invoice.PaymentMode) ? "Card" : invoice.PaymentMode;

        using var message = new MailMessage
        {
            From = new MailAddress(settings.SenderEmail),
            Subject = BuildInvoiceEmailText(settings.InvoiceSubject, invoice, invoiceNumber),
            Body = BuildInvoiceEmailText(settings.InvoiceBody, invoice, invoiceNumber),
            IsBodyHtml = false
        };
        message.To.Add(recipientEmail);

        var attachmentStream = new MemoryStream(pdfBytes);
        message.Attachments.Add(new Attachment(attachmentStream, $"{invoiceNumber}.pdf", "application/pdf"));

        using var client = new SmtpClient(settings.SmtpServer, settings.Port)
        {
            EnableSsl = settings.EnableSsl,
            Credentials = new NetworkCredential(settings.SenderEmail, settings.SenderPassword)
        };
        await client.SendMailAsync(message);
    }

    private static string BuildInvoiceEmailText(string template, Invoice invoice, string invoiceNumber)
    {
        var booking = invoice.Booking;
        var customer = booking?.Customer;
        var room = booking?.Room;
        var checkIn = booking is null ? "-" : booking.CheckInDate.ToString("dd/MM/yyyy");
        var checkOut = booking is null ? "-" : booking.CheckOutDate.ToString("dd/MM/yyyy");
        var roomNumber = room?.RoomNumber ?? "-";
        var paymentMode = string.IsNullOrWhiteSpace(invoice.PaymentMode) ? "Card" : invoice.PaymentMode;
        var fullName = customer?.FullName ?? "Guest";

        return template
            .Replace("{FullName}", fullName, StringComparison.OrdinalIgnoreCase)
            .Replace("{CustomerName}", fullName, StringComparison.OrdinalIgnoreCase)
            .Replace("{CustomerId}", customer?.CustomerUniqueId ?? "-", StringComparison.OrdinalIgnoreCase)
            .Replace("{CustomerEmail}", customer?.Email ?? "-", StringComparison.OrdinalIgnoreCase)
            .Replace("{InvoiceNo}", invoiceNumber, StringComparison.OrdinalIgnoreCase)
            .Replace("{RoomNo}", roomNumber, StringComparison.OrdinalIgnoreCase)
            .Replace("{CheckInDate}", checkIn, StringComparison.OrdinalIgnoreCase)
            .Replace("{CheckOutDate}", checkOut, StringComparison.OrdinalIgnoreCase)
            .Replace("{RestaurantAmount}", invoice.RestaurantAmount.ToString("N2"), StringComparison.OrdinalIgnoreCase)
            .Replace("{AmenitiesAmount}", invoice.AmenitiesAmount.ToString("N2"), StringComparison.OrdinalIgnoreCase)
            .Replace("{TaxAmount}", invoice.TaxAmount.ToString("N2"), StringComparison.OrdinalIgnoreCase)
            .Replace("{TotalAmount}", invoice.TotalAmount.ToString("N2"), StringComparison.OrdinalIgnoreCase)
            .Replace("{PaymentMode}", paymentMode, StringComparison.OrdinalIgnoreCase);
    }

    private static byte[] BuildInvoicePdf(Invoice invoice, byte[]? logoBytes, IReadOnlyList<GstTaxSetting> gstSettings, string userFullName)
    {
        var booking = invoice.Booking;
        var customer = booking?.Customer;
        var room = booking?.Room;
        var customerQrCodeBytes = BuildCustomerQrCodeBytes(invoice);
        var invoiceNumber = IsInvoiceInNewFormat(invoice.InvoiceNumber) ? invoice.InvoiceNumber : BuildInvoiceNumber(invoice.IssuedAt, invoice.Id);
        var billDate = invoice.IssuedAt.ToString("dd/MM/yyyy");
        var roomNumber = room?.RoomNumber ?? "-";
        var roomType = room?.RoomType?.Name ?? "-";
        var roomCost = room?.RatePerNight ?? 0m;
        var nights = booking is null ? 1 : Math.Max(1, booking.CheckOutDate.DayNumber - booking.CheckInDate.DayNumber);
        var checkIn = booking is null ? "-" : booking.CheckInDate.ToDateTime(new TimeOnly(12, 0)).ToString("dd/MM/yyyy hh:mm tt");
        var checkOut = booking is null ? "-" : booking.CheckOutDate.ToDateTime(new TimeOnly(11, 0)).ToString("dd/MM/yyyy hh:mm tt");
        var guestCount = booking?.Guests?.Count > 0 ? booking.Guests.Count : 1;
        var advanceAmount = booking?.AdvanceAmount ?? 0m;
        var sgstRate = FindTaxSetting(gstSettings, SgstTaxName)?.Value ?? 9m;
        var cgstRate = FindTaxSetting(gstSettings, CgstTaxName)?.Value ?? 9m;
        var roomTaxSetting = FindTaxSetting(gstSettings, RoomTaxName);
        var paymentMode = string.IsNullOrWhiteSpace(invoice.PaymentMode) ? "Card" : invoice.PaymentMode;

        var restaurantItems = invoice.LineItems
            .Where(item => item.Category == "Restaurant")
            .OrderBy(item => item.ServiceDate)
            .ThenBy(item => item.Id)
            .ToList();
        var amenitiesItems = invoice.LineItems
            .Where(item => item.Category == "Amenities")
            .OrderBy(item => item.ServiceDate)
            .ThenBy(item => item.Id)
            .ToList();

        var ledgerRows = new List<InvoiceLedgerRow>();
        var roomRent = decimal.Round(roomCost * nights, 2);
        var roomTax = CalculateTax(roomRent, roomTaxSetting);
        if (roomRent > 0)
        {
            ledgerRows.Add(new InvoiceLedgerRow(billDate, "ROOM RENT", FormatTaxRate(roomTaxSetting), nights, 0m, roomRent, 0m));
        }

        foreach (var item in restaurantItems)
        {
            ledgerRows.Add(new InvoiceLedgerRow(
                item.ServiceDate.ToString("dd/MM/yyyy"),
                $"RESTAURANT - {item.ItemName}",
                FormatPercent(item.TaxRate),
                item.Quantity,
                0m,
                item.Amount,
                0m));
        }

        if (restaurantItems.Count == 0 && invoice.RestaurantAmount > 0)
        {
            ledgerRows.Add(new InvoiceLedgerRow(billDate, "RESTAURANT CHARGES", FormatTaxRate(FindTaxSetting(gstSettings, RestaurantTaxName)), 1m, 0m, invoice.RestaurantAmount, 0m));
        }

        foreach (var item in amenitiesItems)
        {
            ledgerRows.Add(new InvoiceLedgerRow(
                item.ServiceDate.ToString("dd/MM/yyyy"),
                $"AMENITIES - {item.ItemName}",
                FormatPercent(item.TaxRate),
                item.Quantity,
                0m,
                item.Amount,
                0m));
        }

        if (amenitiesItems.Count == 0 && invoice.AmenitiesAmount > 0)
        {
            ledgerRows.Add(new InvoiceLedgerRow(billDate, "AMENITIES CHARGES", FormatTaxRate(FindTaxSetting(gstSettings, AmenitiesTaxName)), 1m, 0m, invoice.AmenitiesAmount, 0m));
        }

        AddSplitTaxRows(ledgerRows, billDate, invoice.TaxAmount, sgstRate, cgstRate);

        if (advanceAmount > 0)
        {
            ledgerRows.Add(new InvoiceLedgerRow(billDate, $"ADVANCE RECEIVED ({paymentMode})", string.Empty, 0m, 0m, 0m, advanceAmount));
        }

        var totalDebit = ledgerRows.Sum(item => item.Debit);
        var totalCredit = ledgerRows.Sum(item => item.Credit);
        var grossAmount = decimal.Round(totalDebit - totalCredit, 2);
        var roundedAmount = Math.Round(grossAmount, 0, MidpointRounding.AwayFromZero);
        var roundOff = decimal.Round(roundedAmount - grossAmount, 2);
        var refundAmount = grossAmount < 0 ? Math.Abs(grossAmount) : 0m;
        var amountInWords = NumberToWords((long)Math.Abs(roundedAmount));

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(14);
                page.DefaultTextStyle(text => text.FontSize(8.8f));

                page.Content().Border(1).Column(column =>
                {
                    column.Item().Padding(8).Column(header =>
                    {
                        header.Item().Row(row =>
                        {
                            row.ConstantItem(65).Height(65).Border(1).AlignCenter().AlignMiddle().Element(cell =>
                            {
                                if (logoBytes is not null && logoBytes.Length > 0)
                                {
                                    cell.Padding(1).Image(logoBytes).FitArea();
                                }
                                else
                                {
                                    cell.Text("PR").Bold().FontSize(18).FontColor(Colors.Grey.Darken2);
                                }
                            });
                            row.RelativeItem().PaddingLeft(10).Column(text =>
                            {
                                text.Item().Text("PARADISE REGENCY").Bold().FontSize(16);
                                text.Item().Text("HAPPY HOME GUEST HOUSE").SemiBold().FontSize(7.5f);
                                text.Item().Text("20, Prachi Enclave, Phase-1, Chandrasekharpur, Bhubaneswar - 751016").FontSize(7.5f);
                                text.Item().Text("Email: paradiseregency.bhubaneswar@gmail.com   Web: www.paradiseregency.com").FontSize(7.5f);
                                text.Item().Text("GST NO: 29AKGPA2235P1Z5").FontSize(7.5f);
                                text.Item().Text("TEL: 0674 3551041   MOB: 9437841756 / 9437503960").FontSize(7.5f);
                            });
                        });

                        header.Item().PaddingTop(6).AlignCenter().Text("Tax Invoice").Bold().FontSize(12);
                    });

                    column.Item().BorderTop(1).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(2.1f);
                            columns.RelativeColumn(2.7f);
                        });

                        table.Cell().BorderRight(1).Padding(6).Column(c =>
                        {
                            c.Item().Text($"NAME : {(customer?.FullName ?? "-").ToUpperInvariant()}").Bold().FontSize(8.5f);
                            c.Item().PaddingTop(2).Text(customer?.Address ?? "-");
                            c.Item().Text($"PHONE : {customer?.PhoneNumber ?? "-"}");
                            if (!string.IsNullOrWhiteSpace(customer?.CustomerGst))
                            {
                                c.Item().Text($"CUSTOMER GST : {customer.CustomerGst}");
                            }
                            c.Item().PaddingTop(4).Text("CUSTOMER QR").SemiBold().FontSize(7.2f);
                            c.Item().PaddingTop(2).Width(76).Height(76).Image(customerQrCodeBytes).FitArea();
                        });

                        table.Cell().BorderRight(1).Padding(6).Table(t =>
                        {
                            t.ColumnsDefinition(x =>
                            {
                                x.RelativeColumn(1.3f);
                                x.RelativeColumn(1);
                            });

                            AddCellPair(t, "ROOM NO :", roomNumber);
                            AddCellPair(t, "SCOPE :", roomCost.ToString("F2"));
                            AddCellPair(t, "PAX :", guestCount.ToString());
                            AddCellPair(t, "OTA / REF NO :", booking?.Id.ToString() ?? "-");
                            AddCellPair(t, "USER :", userFullName);
                            AddCellPair(t, "REG. NO :", "1");
                        });

                        table.Cell().Padding(0).Column(c =>
                        {
                            c.Item().Padding(6).BorderBottom(1).Table(t =>
                            {
                                t.ColumnsDefinition(x =>
                                {
                                    x.RelativeColumn(1);
                                    x.RelativeColumn(1);
                                });
                                AddCellPair(t, "BILL DATE :", billDate);
                                AddCellPair(t, "BILL NO :", invoiceNumber);
                            });

                            c.Item().Padding(6).BorderBottom(1).Column(ck =>
                            {
                                ck.Item().AlignCenter().Text("Arrival Date & Time               Departure Date & Time").SemiBold().FontSize(7.5f);
                                ck.Item().PaddingTop(4).Table(t =>
                                {
                                    t.ColumnsDefinition(x =>
                                    {
                                        x.RelativeColumn(1);
                                        x.RelativeColumn(1);
                                    });
                                    t.Cell().Text(checkIn).FontSize(7.3f);
                                    t.Cell().AlignRight().Text(checkOut).FontSize(7.3f);
                                });
                            });

                            c.Item().Padding(6).Row(r =>
                            {
                                r.RelativeItem().Text("No. Of Days :").SemiBold();
                                r.ConstantItem(30).AlignRight().Text(nights.ToString()).SemiBold();
                            });
                        });
                    });

                    column.Item().BorderTop(1).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(1.25f);
                            columns.RelativeColumn(3.35f);
                            columns.RelativeColumn(1.05f);
                            columns.RelativeColumn(1.05f);
                            columns.RelativeColumn(0.95f);
                            columns.RelativeColumn(1.5f);
                            columns.RelativeColumn(1.5f);
                        });

                        void HeaderCell(string text) => table.Cell().BorderRight(1).BorderBottom(1).Padding(4).Text(text).SemiBold().FontSize(7.7f);
                        HeaderCell("Date");
                        HeaderCell("Particulars");
                        HeaderCell("GST Rate");
                        HeaderCell("Quantity");
                        HeaderCell("Disc %");
                        HeaderCell("Debits");
                        table.Cell().BorderBottom(1).Padding(4).Text("Credits").SemiBold().FontSize(7.7f);

                        foreach (var row in ledgerRows)
                        {
                            table.Cell().BorderRight(1).Padding(3).Text(row.Date).FontSize(7.5f);
                            table.Cell().BorderRight(1).Padding(3).Text(row.Particulars).FontSize(7.5f);
                            table.Cell().BorderRight(1).Padding(3).AlignRight().Text(row.GstRate).FontSize(7.5f);
                            table.Cell().BorderRight(1).Padding(3).AlignRight().Text(row.Quantity <= 0 ? string.Empty : row.Quantity.ToString("N2")).FontSize(7.5f);
                            table.Cell().BorderRight(1).Padding(3).AlignRight().Text(row.DiscountPercent <= 0 ? string.Empty : row.DiscountPercent.ToString("N2")).FontSize(7.5f);
                            table.Cell().BorderRight(1).Padding(3).AlignRight().Text(row.Debit == 0 ? "0.00" : row.Debit.ToString("N2")).FontSize(7.5f);
                            table.Cell().Padding(3).AlignRight().Text(row.Credit == 0 ? "0.00" : row.Credit.ToString("N2")).FontSize(7.5f);
                        }

                        for (var i = ledgerRows.Count; i < 10; i++)
                        {
                            table.Cell().BorderRight(1).Padding(3).Text("");
                            table.Cell().BorderRight(1).Padding(3).Text("");
                            table.Cell().BorderRight(1).Padding(3).Text("");
                            table.Cell().BorderRight(1).Padding(3).Text("");
                            table.Cell().BorderRight(1).Padding(3).Text("");
                            table.Cell().BorderRight(1).Padding(3).Text("");
                            table.Cell().Padding(3).Text("");
                        }

                        table.Cell().ColumnSpan(5).BorderTop(1).BorderRight(1).BorderBottom(1).Padding(4).AlignRight().Text("Total ->").SemiBold();
                        table.Cell().BorderTop(1).BorderRight(1).BorderBottom(1).Padding(4).AlignRight().Text(totalDebit.ToString("N2")).SemiBold();
                        table.Cell().BorderTop(1).BorderBottom(1).Padding(4).AlignRight().Text(totalCredit.ToString("N2")).SemiBold();
                    });

                    column.Item().BorderTop(1).Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3.8f);
                            columns.RelativeColumn(2.2f);
                        });

                        table.Cell().BorderRight(1).Padding(6).Column(c =>
                        {
                            c.Item().Text($"{amountInWords} ONLY").SemiBold().FontSize(7.7f);
                            c.Item().PaddingTop(4).Text("*Cheque to be made in favour of HOTEL ROYAL RESIDENCY.").FontSize(7.2f);
                            c.Item().Text("*Outstanding cheques are not accepted.").FontSize(7.2f);
                            c.Item().Text("*Guests are requested to obtain official receipt of all payments.").FontSize(7.2f);
                            c.Item().Text("*Check-out time: 12:00 Noon.").FontSize(7.2f);
                            c.Item().Text("*All disputes are subject to Bangalore jurisdiction.").FontSize(7.2f);
                            c.Item().PaddingTop(6).Text("PLEASE REMEMBER TO DROP YOUR KEYS AT FRONT DESK.").Underline().SemiBold().FontSize(7.2f);
                        });

                        table.Cell().Padding(0).Column(c =>
                        {
                            c.Item().Padding(6).BorderBottom(1).Table(t =>
                            {
                                t.ColumnsDefinition(x =>
                                {
                                    x.RelativeColumn(1.2f);
                                    x.RelativeColumn(1);
                                });
                                AddCellPair(t, "Gross Amt :", grossAmount.ToString("N2"));
                                AddCellPair(t, "Round Off :", roundOff.ToString("N2"));
                                AddCellPair(t, "GST :", invoice.TaxAmount.ToString("N2"));
                            });

                            c.Item().Padding(6).AlignMiddle().Height(66).Row(r =>
                            {
                                r.RelativeItem().Text("Refund Amt :-").Bold().FontSize(12);
                                r.ConstantItem(70).AlignRight().Text($"({refundAmount:N2})").Bold().FontSize(12);
                            });
                        });
                    });

                    column.Item().BorderTop(1).Padding(8).Row(row =>
                    {
                        row.RelativeItem().Text("FRONT OFFICE MANAGER").SemiBold().FontSize(7.5f);
                        row.RelativeItem().AlignRight().Text("GUEST SIGNATURE").SemiBold().FontSize(7.5f);
                    });

                    column.Item().BorderTop(1).PaddingVertical(5).AlignCenter().Text("Thank You & Visit Again").SemiBold().FontSize(8);
                });
            });
        }).GeneratePdf();
    }

    private static void AddCellPair(TableDescriptor table, string label, string value)
    {
        table.Cell().PaddingVertical(2).Text(label).SemiBold().FontSize(7.5f);
        table.Cell().PaddingVertical(2).AlignRight().Text(value).FontSize(7.5f);
    }

    private static void AddSplitTaxRows(
        List<InvoiceLedgerRow> rows,
        string date,
        decimal taxAmount,
        decimal sgstRate,
        decimal cgstRate)
    {
        if (taxAmount <= 0)
        {
            return;
        }

        var totalRate = sgstRate + cgstRate;
        var cgst = totalRate <= 0 ? decimal.Round(taxAmount / 2m, 2) : decimal.Round(taxAmount * cgstRate / totalRate, 2);
        var sgst = decimal.Round(taxAmount - cgst, 2);
        if (cgst > 0)
        {
            rows.Add(new InvoiceLedgerRow(date, "OUTPUT CGST", FormatPercent(cgstRate), 0m, 0m, cgst, 0m));
        }

        if (sgst > 0)
        {
            rows.Add(new InvoiceLedgerRow(date, "OUTPUT SGST", FormatPercent(sgstRate), 0m, 0m, sgst, 0m));
        }
    }

    private static string FormatTaxRate(GstTaxSetting? setting)
    {
        if (setting is null || setting.Value <= 0)
        {
            return string.Empty;
        }

        return string.Equals(setting.ValueType, "INR", StringComparison.OrdinalIgnoreCase)
            ? $"INR {setting.Value:N2}"
            : FormatPercent(setting.Value);
    }

    private static string FormatPercent(decimal value)
    {
        return value <= 0 ? string.Empty : $"{value:N2}%";
    }

    private static string BuildCustomerQrCodeDataUrl(Invoice invoice)
    {
        return $"data:image/png;base64,{Convert.ToBase64String(BuildCustomerQrCodeBytes(invoice))}";
    }

    private static byte[] BuildCustomerQrCodeBytes(Invoice invoice)
    {
        return PngByteQRCodeHelper.GetQRCode(BuildCustomerQrPayload(invoice), QRCodeGenerator.ECCLevel.M, 8);
    }

    private static string BuildCustomerQrPayload(Invoice invoice)
    {
        var booking = invoice.Booking;
        var customer = booking?.Customer;
        var room = booking?.Room;
        var lineItems = invoice.LineItems ?? [];
        var invoiceNumber = IsInvoiceInNewFormat(invoice.InvoiceNumber)
            ? invoice.InvoiceNumber
            : BuildInvoiceNumber(invoice.IssuedAt, invoice.Id);
        var days = booking is null ? 0 : Math.Max(1, booking.CheckOutDate.DayNumber - booking.CheckInDate.DayNumber);
        var restaurantTax = lineItems.Where(item => item.Category == "Restaurant").Sum(item => item.TaxAmount);
        var amenitiesTax = lineItems.Where(item => item.Category == "Amenities").Sum(item => item.TaxAmount);
        var roomTax = decimal.Round(invoice.TaxAmount - restaurantTax - amenitiesTax, 2);

        var values = new[]
        {
            "PARADISE REGENCY BILLING DETAILS",
            $"Customer ID: {customer?.CustomerUniqueId ?? "-"}",
            $"Name: {customer?.FullName ?? "-"}",
            $"Phone: {customer?.PhoneNumber ?? "-"}",
            $"Email: {customer?.Email ?? "-"}",
            $"Address: {customer?.Address ?? "-"}",
            $"Age: {customer?.Age?.ToString() ?? "-"}",
            $"DOB: {customer?.DateOfBirth?.ToString("dd/MM/yyyy") ?? "-"}",
            $"Gender: {customer?.Gender ?? "-"}",
            $"Nationality: {customer?.Nationality ?? "-"}",
            $"Alternate Phone: {customer?.AlternatePhoneNumber ?? "-"}",
            $"Emergency Contact: {customer?.EmergencyContactName ?? "-"} {customer?.EmergencyContactNumber ?? "-"}",
            $"Guest Type: {customer?.GuestType ?? "-"}",
            $"Company: {customer?.CompanyName ?? "-"}",
            $"Customer GST: {customer?.CustomerGst ?? "-"}",
            $"ID Proof: {customer?.IdProofType ?? "-"} {customer?.IdProofNumber ?? "-"}",
            $"Invoice No: {invoiceNumber}",
            $"Bill Date: {invoice.IssuedAt:dd/MM/yyyy}",
            $"Room No: {room?.RoomNumber ?? "-"}",
            $"Room Type: {room?.RoomType?.Name ?? "-"}",
            $"Check-In: {booking?.CheckInDate.ToString("dd/MM/yyyy") ?? "-"}",
            $"Check-Out: {booking?.CheckOutDate.ToString("dd/MM/yyyy") ?? "-"}",
            $"No Of Days: {days}",
            $"Room Amount: {invoice.SubTotal:N2}",
            $"Room Tax: {roomTax:N2}",
            $"Restaurant Amount: {invoice.RestaurantAmount:N2}",
            $"Restaurant Tax: {restaurantTax:N2}",
            $"Amenities Amount: {invoice.AmenitiesAmount:N2}",
            $"Amenities Tax: {amenitiesTax:N2}",
            $"Total GST: {invoice.TaxAmount:N2}",
            $"Advance Amount: {booking?.AdvanceAmount.ToString("N2") ?? "0.00"}",
            $"Final Amount: {invoice.TotalAmount:N2}",
            $"Payment Mode: {invoice.PaymentMode}"
        };

        return string.Join(Environment.NewLine, values);
    }

    private static string EscapeQrValue(string? value)
    {
        return (value ?? string.Empty)
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace(";", "\\;", StringComparison.Ordinal)
            .Replace(":", "\\:", StringComparison.Ordinal)
            .Replace(",", "\\,", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);
    }

    private static string NumberToWords(long value)
    {
        if (value == 0)
        {
            return "ZERO";
        }

        if (value < 0)
        {
            return $"MINUS {NumberToWords(Math.Abs(value))}";
        }

        var words = new List<string>();
        var units = new[]
        {
            (10000000L, "CRORE"),
            (100000L, "LAKH"),
            (1000L, "THOUSAND"),
            (100L, "HUNDRED")
        };

        foreach (var unit in units)
        {
            if (value >= unit.Item1)
            {
                words.Add(NumberToWords(value / unit.Item1));
                words.Add(unit.Item2);
                value %= unit.Item1;
            }
        }

        if (value > 0)
        {
            var underTwenty = new[]
            {
                "", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE",
                "TEN", "ELEVEN", "TWELVE", "THIRTEEN", "FOURTEEN", "FIFTEEN", "SIXTEEN", "SEVENTEEN", "EIGHTEEN", "NINETEEN"
            };

            var tens = new[]
            {
                "", "", "TWENTY", "THIRTY", "FORTY", "FIFTY", "SIXTY", "SEVENTY", "EIGHTY", "NINETY"
            };

            if (value < 20)
            {
                words.Add(underTwenty[value]);
            }
            else
            {
                words.Add(tens[value / 10]);
                if (value % 10 > 0)
                {
                    words.Add(underTwenty[value % 10]);
                }
            }
        }

        return string.Join(" ", words.Where(item => !string.IsNullOrWhiteSpace(item))).Trim();
    }

    private sealed record InvoiceLedgerRow(
        string Date,
        string Particulars,
        string GstRate,
        decimal Quantity,
        decimal DiscountPercent,
        decimal Debit,
        decimal Credit);

    private sealed record SenderEmailSettings(
        string SmtpServer,
        int Port,
        string SenderEmail,
        string SenderPassword,
        bool EnableSsl,
        string InvoiceSubject,
        string InvoiceBody)
    {
        public bool IsConfigured =>
            !string.IsNullOrWhiteSpace(SmtpServer) &&
            !string.IsNullOrWhiteSpace(SenderEmail) &&
            !string.IsNullOrWhiteSpace(SenderPassword);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordPayment(int bookingId, decimal amount, string paymentMode = "Cash")
    {
        if (await context.Payments.AnyAsync(payment => payment.BookingId == bookingId))
        {
            TempData["Message"] = "Payment is already recorded.";
            return RedirectToAction(nameof(Invoices));
        }

        if (amount <= 0)
        {
            return BadRequest("Payment amount must be greater than zero.");
        }

        context.Payments.Add(new Payment
        {
            BookingId = bookingId,
            Amount = amount,
            PaymentMode = paymentMode
        });

        await context.SaveChangesAsync();
        TempData["Success"] = "Payment recorded successfully.";
        return RedirectToAction(nameof(Payments));
    }
}
