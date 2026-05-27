using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Domain.Enums;
using HotelManagementSystem.Infrastructure.Data;
using HotelManagementSystem.Web.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

[Authorize]
public sealed class CustomersController(
    HotelDbContext context,
    IWebHostEnvironment environment,
    PermissionService permissionService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> FindByPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return Json(new { found = false });
        }

        var normalizedInput = NormalizePhone(phone);
        Customer? customer = await context.Customers
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.PhoneNumber == phone || item.AlternatePhoneNumber == phone);

        if (customer is null && !string.IsNullOrWhiteSpace(normalizedInput))
        {
            var customers = await context.Customers.AsNoTracking().ToListAsync();
            customer = customers.FirstOrDefault(item =>
                NormalizePhone(item.PhoneNumber) == normalizedInput ||
                NormalizePhone(item.AlternatePhoneNumber) == normalizedInput);
        }

        if (customer is null)
        {
            return Json(new { found = false });
        }

        var isCurrentlyCheckedIn = await context.Bookings
            .AsNoTracking()
            .AnyAsync(item => item.CustomerId == customer.Id && item.Status == BookingStatus.CheckedIn);

        if (isCurrentlyCheckedIn)
        {
            return Json(new { found = false, checkedIn = true });
        }

        return Json(new
        {
            found = true,
            customer = new
            {
                customer.Id,
                customer.CustomerUniqueId,
                customer.FullName,
                customer.PhoneNumber,
                customer.Email,
                customer.AlternatePhoneNumber,
                customer.DateOfBirth,
                customer.Gender,
                customer.Address,
                customer.Age,
                customer.Nationality,
                customer.GuestType,
                customer.CompanyName,
                customer.CustomerGst,
                customer.EmergencyContactName,
                customer.EmergencyContactNumber,
                customer.IdProofType,
                customer.IdProofNumber,
                customer.DiscountAmount,
                customer.PhotoPath,
                customer.IdProofFilePath,
                customer.SignaturePath,
                customer.Preferences,
                customer.Notes
            }
        });
    }

    public async Task<IActionResult> Index(string? q)
    {
        ViewBag.IdProofTypes = await EnsureDefaultIdProofTypesAsync();
        ViewBag.CanEdit = await permissionService.CanAsync(User, "Action:EditCustomers");
        ViewBag.CanUpdate = await permissionService.CanAsync(User, "Action:UpdateCustomers");
        var declarationCheckIns = await context.CheckIns
            .AsNoTracking()
            .Include(item => item.Booking)
            .Where(item => item.Booking != null)
            .OrderByDescending(item => item.CheckedInAt)
            .Select(item => new
            {
                item.Id,
                item.Booking!.CustomerId
            })
            .ToListAsync();
        ViewBag.CustomerDeclarationCheckIns = declarationCheckIns
            .GroupBy(item => item.CustomerId)
            .ToDictionary(group => group.Key, group => group.First().Id);

        var query = context.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(customer =>
                customer.FullName.Contains(q) ||
                (customer.Address != null && customer.Address.Contains(q)) ||
                customer.PhoneNumber.Contains(q) ||
                (customer.AlternatePhoneNumber != null && customer.AlternatePhoneNumber.Contains(q)) ||
                (customer.Email != null && customer.Email.Contains(q)) ||
                (customer.Nationality != null && customer.Nationality.Contains(q)) ||
                (customer.GuestType != null && customer.GuestType.Contains(q)) ||
                (customer.CompanyName != null && customer.CompanyName.Contains(q)) ||
                (customer.CustomerGst != null && customer.CustomerGst.Contains(q)) ||
                (customer.IdProofNumber != null && customer.IdProofNumber.Contains(q)));
        }

        ViewBag.Query = q;
        var customers = await query.OrderBy(item => item.FullName).ToListAsync();
        return View(customers);
    }

    public async Task<IActionResult> Details(int id)
    {
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Create()
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        Customer customer,
        IFormFile? photoFile,
        IFormFile? idProofFile,
        string? photoCaptureData,
        string? idProofCaptureData,
        string? signatureCaptureData)
    {
        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Customer details are invalid.";
            return RedirectToAction(nameof(Index));
        }

        customer.CustomerUniqueId = await GenerateCustomerUniqueIdAsync();
        customer.Age = CalculateAge(customer.DateOfBirth) ?? customer.Age;
        await SaveCustomerFilesAsync(customer, photoFile, idProofFile, photoCaptureData, idProofCaptureData, signatureCaptureData);
        context.Customers.Add(customer);
        await context.SaveChangesAsync();
        TempData["Success"] = "Customer created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        Customer customer,
        IFormFile? photoFile,
        IFormFile? idProofFile,
        string? photoCaptureData,
        string? idProofCaptureData,
        string? signatureCaptureData)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateCustomers"))
        {
            TempData["Error"] = "You do not have permission to update customers.";
            return RedirectToAction(nameof(Index));
        }

        if (id != customer.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Customer details are invalid.";
            return RedirectToAction(nameof(Index));
        }

        var existingCustomer = await context.Customers.AsNoTracking().FirstOrDefaultAsync(item => item.Id == id);
        if (existingCustomer is null)
        {
            return NotFound();
        }

        customer.Age = CalculateAge(customer.DateOfBirth) ?? customer.Age;
        customer.CustomerUniqueId = existingCustomer.CustomerUniqueId;
        customer.PhotoPath = existingCustomer.PhotoPath;
        customer.IdProofFilePath = existingCustomer.IdProofFilePath;
        customer.SignaturePath = existingCustomer.SignaturePath;
        await SaveCustomerFilesAsync(customer, photoFile, idProofFile, photoCaptureData, idProofCaptureData, signatureCaptureData);
        context.Customers.Update(customer);
        await context.SaveChangesAsync();
        TempData["Success"] = "Customer updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    private async Task SaveCustomerFilesAsync(
        Customer customer,
        IFormFile? photoFile,
        IFormFile? idProofFile,
        string? photoCaptureData,
        string? idProofCaptureData,
        string? signatureCaptureData)
    {
        customer.PhotoPath = await SaveBase64ImageAsync(photoCaptureData, "photos")
            ?? await SaveFileAsync(photoFile, "photos")
            ?? customer.PhotoPath;
        customer.IdProofFilePath = await SaveBase64FileAsync(idProofCaptureData, "id-proofs")
            ?? await SaveFileAsync(idProofFile, "id-proofs")
            ?? customer.IdProofFilePath;
        customer.SignaturePath = await SaveBase64ImageAsync(signatureCaptureData, "signatures")
            ?? customer.SignaturePath;
    }

    private async Task<string?> SaveFileAsync(IFormFile? file, string folderName)
    {
        if (file is null || file.Length == 0)
        {
            return null;
        }

        var uploadsRoot = Path.Combine(environment.ContentRootPath, "App_Data", "uploads", folderName);
        Directory.CreateDirectory(uploadsRoot);

        var extension = Path.GetExtension(file.FileName);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(uploadsRoot, fileName);

        await using var stream = System.IO.File.Create(fullPath);
        await file.CopyToAsync(stream);

        return $"/uploads/{folderName}/{fileName}";
    }

    private async Task<string?> SaveBase64ImageAsync(string? dataUrl, string folderName)
    {
        if (string.IsNullOrWhiteSpace(dataUrl) || !dataUrl.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var commaIndex = dataUrl.IndexOf(',');
        if (commaIndex < 0 || commaIndex == dataUrl.Length - 1)
        {
            return null;
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(dataUrl[(commaIndex + 1)..]);
        }
        catch (FormatException)
        {
            return null;
        }

        var uploadsRoot = Path.Combine(environment.ContentRootPath, "App_Data", "uploads", folderName);
        Directory.CreateDirectory(uploadsRoot);

        var fileName = $"{Guid.NewGuid():N}.png";
        var fullPath = Path.Combine(uploadsRoot, fileName);
        await System.IO.File.WriteAllBytesAsync(fullPath, bytes);

        return $"/uploads/{folderName}/{fileName}";
    }

    private async Task<string?> SaveBase64FileAsync(string? dataUrl, string folderName)
    {
        if (string.IsNullOrWhiteSpace(dataUrl) || !dataUrl.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var commaIndex = dataUrl.IndexOf(',');
        var semicolonIndex = dataUrl.IndexOf(';');
        if (commaIndex < 0 || semicolonIndex < 0 || semicolonIndex > commaIndex || commaIndex == dataUrl.Length - 1)
        {
            return null;
        }

        var contentType = dataUrl[5..semicolonIndex].ToLowerInvariant();
        var extension = contentType switch
        {
            "image/png" => ".png",
            "image/jpeg" => ".jpg",
            "image/jpg" => ".jpg",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            "application/pdf" => ".pdf",
            _ => null
        };

        if (extension is null)
        {
            return null;
        }

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(dataUrl[(commaIndex + 1)..]);
        }
        catch (FormatException)
        {
            return null;
        }

        var uploadsRoot = Path.Combine(environment.ContentRootPath, "App_Data", "uploads", folderName);
        Directory.CreateDirectory(uploadsRoot);

        var fileName = $"{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(uploadsRoot, fileName);
        await System.IO.File.WriteAllBytesAsync(fullPath, bytes);

        return $"/uploads/{folderName}/{fileName}";
    }

    private static string NormalizePhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return new string(value.Where(char.IsDigit).ToArray());
    }

    private async Task<IReadOnlyList<IdProofType>> EnsureDefaultIdProofTypesAsync()
    {
        var existingNames = await context.IdProofTypes
            .AsNoTracking()
            .Select(item => item.Name)
            .ToListAsync();

        if (existingNames.Count > 0)
        {
            return await context.IdProofTypes.AsNoTracking().OrderBy(item => item.Name).ToListAsync();
        }

        var defaultNames = new[] { "Aadhar", "PAN", "Voter Id", "Passport" };
        context.IdProofTypes.AddRange(defaultNames.Select(defaultName => new IdProofType { Name = defaultName }));
        await context.SaveChangesAsync();

        return await context.IdProofTypes.AsNoTracking().OrderBy(item => item.Name).ToListAsync();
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

    private static int? CalculateAge(DateTime? dateOfBirth)
    {
        if (dateOfBirth is null)
        {
            return null;
        }

        var today = DateTime.Today;
        var birthDate = dateOfBirth.Value.Date;
        var age = today.Year - birthDate.Year;
        if (birthDate.Date > today.AddYears(-age))
        {
            age--;
        }

        return age >= 0 ? age : null;
    }
}
