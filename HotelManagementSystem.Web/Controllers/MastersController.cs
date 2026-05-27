using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Infrastructure.Data;
using HotelManagementSystem.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

[Authorize]
public sealed class MastersController(HotelDbContext context) : Controller
{
    public async Task<IActionResult> RoomTypes(string? q)
    {
        await EnsureDefaultMasterDataAsync();

        var query = context.RoomTypes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(item => item.Name.Contains(q) ||
                                        (item.Description != null && item.Description.Contains(q)));
        }

        var model = new MasterListViewModel
        {
            Title = "Room Type Master",
            CreateAction = nameof(CreateRoomType),
            EditAction = nameof(EditRoomType),
            DeleteAction = nameof(DeleteRoomType),
            Query = q,
            ShowBaseRate = true,
            ShowDescription = true,
            Items = await query
                .OrderBy(item => item.Name)
                .Select(item => new MasterListItemViewModel
                {
                    Id = item.Id,
                    Name = item.Name,
                    Description = item.Description,
                    BaseRate = item.BaseRate
                })
                .ToListAsync()
        };

        return View("MasterList", model);
    }

    public async Task<IActionResult> BedTypes(string? q)
    {
        await EnsureDefaultMasterDataAsync();

        var query = context.BedTypes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(item => item.Name.Contains(q));
        }

        return View("MasterList", new MasterListViewModel
        {
            Title = "BedType Master",
            CreateAction = nameof(CreateBedType),
            EditAction = nameof(EditBedType),
            DeleteAction = nameof(DeleteBedType),
            Query = q,
            Items = await query
                .OrderBy(item => item.Name)
                .Select(item => new MasterListItemViewModel { Id = item.Id, Name = item.Name })
                .ToListAsync()
        });
    }

    public async Task<IActionResult> Nationalities(string? q)
    {
        await EnsureDefaultMasterDataAsync();

        var query = context.Nationalities.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(item => item.Name.Contains(q));
        }

        return View("MasterList", new MasterListViewModel
        {
            Title = "Nationality Master",
            CreateAction = nameof(CreateNationality),
            EditAction = nameof(EditNationality),
            DeleteAction = nameof(DeleteNationality),
            Query = q,
            Items = await query
                .OrderBy(item => item.Name)
                .Select(item => new MasterListItemViewModel { Id = item.Id, Name = item.Name })
                .ToListAsync()
        });
    }

    public async Task<IActionResult> IdProofTypes(string? q)
    {
        await EnsureDefaultMasterDataAsync();

        var query = context.IdProofTypes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(item => item.Name.Contains(q));
        }

        return View("MasterList", new MasterListViewModel
        {
            Title = "ID Type Master",
            CreateAction = nameof(CreateIdProofType),
            EditAction = nameof(EditIdProofType),
            DeleteAction = nameof(DeleteIdProofType),
            Query = q,
            Items = await query
                .OrderBy(item => item.Name)
                .Select(item => new MasterListItemViewModel { Id = item.Id, Name = item.Name })
                .ToListAsync()
        });
    }

    public async Task<IActionResult> GstTaxes(string? q)
    {
        await EnsureDefaultMasterDataAsync();

        var query = context.GstTaxSettings.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(item => item.Name.Contains(q) || item.ValueType.Contains(q));
        }

        return View("MasterList", new MasterListViewModel
        {
            Title = "GST Master",
            CreateAction = nameof(CreateGstTax),
            EditAction = nameof(EditGstTax),
            DeleteAction = nameof(DeleteGstTax),
            Query = q,
            ShowTaxFields = true,
            Items = await query
                .OrderBy(item => item.Name)
                .Select(item => new MasterListItemViewModel
                {
                    Id = item.Id,
                    Name = item.Name,
                    ValueType = item.ValueType,
                    Value = item.Value
                })
                .ToListAsync()
        });
    }

    [HttpGet]
    public async Task<IActionResult> NationalityOptions(string? term)
    {
        await EnsureDefaultMasterDataAsync();

        var query = context.Nationalities.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(term))
        {
            query = query.Where(item => item.Name.Contains(term));
        }

        var options = await query
            .OrderByDescending(item => !string.IsNullOrWhiteSpace(term) && item.Name.StartsWith(term))
            .ThenBy(item => item.Name)
            .Take(5)
            .Select(item => item.Name)
            .ToListAsync();

        return Json(options);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRoomType(string name, string? description, decimal? baseRate)
    {
        name = NormalizeName(name);
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Room type name is required.";
            return RedirectToAction(nameof(RoomTypes));
        }

        if (await context.RoomTypes.AnyAsync(item => item.Name == name))
        {
            TempData["Error"] = "Room type already exists.";
            return RedirectToAction(nameof(RoomTypes));
        }

        context.RoomTypes.Add(new RoomType { Name = name, Description = description?.Trim(), BaseRate = baseRate ?? 0 });
        await context.SaveChangesAsync();
        TempData["Success"] = "Room type created successfully.";
        return RedirectToAction(nameof(RoomTypes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRoomType(int id, string name, string? description, decimal? baseRate)
    {
        var roomType = await context.RoomTypes.FindAsync(id);
        if (roomType is null)
        {
            return NotFound();
        }

        name = NormalizeName(name);
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Room type name is required.";
            return RedirectToAction(nameof(RoomTypes));
        }

        if (await context.RoomTypes.AnyAsync(item => item.Id != id && item.Name == name))
        {
            TempData["Error"] = "Room type already exists.";
            return RedirectToAction(nameof(RoomTypes));
        }

        roomType.Name = name;
        roomType.Description = description?.Trim();
        roomType.BaseRate = baseRate ?? 0;
        await context.SaveChangesAsync();
        TempData["Success"] = "Room type updated successfully.";
        return RedirectToAction(nameof(RoomTypes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRoomType(int id)
    {
        var roomType = await context.RoomTypes.FindAsync(id);
        if (roomType is not null)
        {
            if (await context.Rooms.AnyAsync(item => item.RoomTypeId == id))
            {
                TempData["Error"] = "Room type is used by rooms and cannot be deleted.";
                return RedirectToAction(nameof(RoomTypes));
            }

            context.RoomTypes.Remove(roomType);
            await context.SaveChangesAsync();
            TempData["Success"] = "Room type deleted successfully.";
        }

        return RedirectToAction(nameof(RoomTypes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> CreateBedType(string name) =>
        CreateSimpleMasterAsync(context.BedTypes, name, nameof(BedTypes), value => new BedType { Name = value }, "Bed type");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> EditBedType(int id, string name) =>
        EditSimpleMasterAsync(context.BedTypes, id, name, nameof(BedTypes), "Bed type");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteBedType(int id) =>
        DeleteSimpleMasterAsync(context.BedTypes, id, nameof(BedTypes), "Bed type", async name => await context.Rooms.AnyAsync(room => room.BedType == name));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> CreateNationality(string name) =>
        CreateSimpleMasterAsync(context.Nationalities, name, nameof(Nationalities), value => new Nationality { Name = value }, "Nationality");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> EditNationality(int id, string name) =>
        EditSimpleMasterAsync(context.Nationalities, id, name, nameof(Nationalities), "Nationality");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteNationality(int id) =>
        DeleteSimpleMasterAsync(context.Nationalities, id, nameof(Nationalities), "Nationality", async name => await context.Customers.AnyAsync(customer => customer.Nationality == name));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> CreateIdProofType(string name) =>
        CreateSimpleMasterAsync(context.IdProofTypes, name, nameof(IdProofTypes), value => new IdProofType { Name = value }, "ID type");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> EditIdProofType(int id, string name) =>
        EditSimpleMasterAsync(context.IdProofTypes, id, name, nameof(IdProofTypes), "ID type");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteIdProofType(int id) =>
        DeleteSimpleMasterAsync(context.IdProofTypes, id, nameof(IdProofTypes), "ID type", async name => await context.Customers.AnyAsync(customer => customer.IdProofType == name));

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateGstTax(string name, string valueType, decimal value)
    {
        name = NormalizeName(name);
        valueType = NormalizeTaxValueType(valueType);
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "GST name is required.";
            return RedirectToAction(nameof(GstTaxes));
        }

        if (value < 0)
        {
            TempData["Error"] = "GST value must be zero or greater.";
            return RedirectToAction(nameof(GstTaxes));
        }

        if (await context.GstTaxSettings.AnyAsync(item => item.Name == name))
        {
            TempData["Error"] = "GST setting already exists.";
            return RedirectToAction(nameof(GstTaxes));
        }

        context.GstTaxSettings.Add(new GstTaxSetting { Name = name, ValueType = valueType, Value = value });
        await context.SaveChangesAsync();
        TempData["Success"] = "GST setting created successfully.";
        return RedirectToAction(nameof(GstTaxes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditGstTax(int id, string name, string valueType, decimal value)
    {
        var tax = await context.GstTaxSettings.FindAsync(id);
        if (tax is null)
        {
            return NotFound();
        }

        name = NormalizeName(name);
        valueType = NormalizeTaxValueType(valueType);
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "GST name is required.";
            return RedirectToAction(nameof(GstTaxes));
        }

        if (value < 0)
        {
            TempData["Error"] = "GST value must be zero or greater.";
            return RedirectToAction(nameof(GstTaxes));
        }

        if (await context.GstTaxSettings.AnyAsync(item => item.Id != id && item.Name == name))
        {
            TempData["Error"] = "GST setting already exists.";
            return RedirectToAction(nameof(GstTaxes));
        }

        tax.Name = name;
        tax.ValueType = valueType;
        tax.Value = value;
        await context.SaveChangesAsync();
        TempData["Success"] = "GST setting updated successfully.";
        return RedirectToAction(nameof(GstTaxes));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeleteGstTax(int id) =>
        DeleteSimpleMasterAsync(context.GstTaxSettings, id, nameof(GstTaxes), "GST setting", _ => Task.FromResult(false));

    private async Task<IActionResult> CreateSimpleMasterAsync<T>(
        DbSet<T> set,
        string name,
        string returnAction,
        Func<string, T> factory,
        string label)
        where T : class
    {
        name = NormalizeName(name);
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = $"{label} name is required.";
            return RedirectToAction(returnAction);
        }

        if (await set.AnyAsync(item => EF.Property<string>(item, nameof(BedType.Name)) == name))
        {
            TempData["Error"] = $"{label} already exists.";
            return RedirectToAction(returnAction);
        }

        set.Add(factory(name));
        await context.SaveChangesAsync();
        TempData["Success"] = $"{label} created successfully.";
        return RedirectToAction(returnAction);
    }

    private async Task<IActionResult> EditSimpleMasterAsync<T>(DbSet<T> set, int id, string name, string returnAction, string label)
        where T : class
    {
        var item = await set.FindAsync(id);
        if (item is null)
        {
            return NotFound();
        }

        name = NormalizeName(name);
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = $"{label} name is required.";
            return RedirectToAction(returnAction);
        }

        if (await set.AnyAsync(entity => EF.Property<int>(entity, nameof(BedType.Id)) != id &&
                                         EF.Property<string>(entity, nameof(BedType.Name)) == name))
        {
            TempData["Error"] = $"{label} already exists.";
            return RedirectToAction(returnAction);
        }

        context.Entry(item).Property(nameof(BedType.Name)).CurrentValue = name;
        await context.SaveChangesAsync();
        TempData["Success"] = $"{label} updated successfully.";
        return RedirectToAction(returnAction);
    }

    private async Task<IActionResult> DeleteSimpleMasterAsync<T>(
        DbSet<T> set,
        int id,
        string returnAction,
        string label,
        Func<string, Task<bool>> isInUse)
        where T : class
    {
        var item = await set.FindAsync(id);
        if (item is null)
        {
            return RedirectToAction(returnAction);
        }

        var name = (string)(context.Entry(item).Property(nameof(BedType.Name)).CurrentValue ?? string.Empty);
        if (await isInUse(name))
        {
            TempData["Error"] = $"{label} is in use and cannot be deleted.";
            return RedirectToAction(returnAction);
        }

        set.Remove(item);
        await context.SaveChangesAsync();
        TempData["Success"] = $"{label} deleted successfully.";
        return RedirectToAction(returnAction);
    }

    private async Task EnsureDefaultMasterDataAsync()
    {
        await EnsureDefaultRoomTypesAsync();
        await EnsureSimpleDefaultsAsync(context.BedTypes, ["Single", "Double", "Twin", "Queen", "King"], value => new BedType { Name = value });
        await EnsureSimpleDefaultsAsync(context.Nationalities, ["Indian", "American", "British", "Canadian", "Australian"], value => new Nationality { Name = value });
        await EnsureSimpleDefaultsAsync(context.IdProofTypes, ["Aadhar", "PAN", "Voter Id", "Passport"], value => new IdProofType { Name = value });
        await EnsureDefaultGstTaxesAsync();
    }

    private async Task EnsureDefaultRoomTypesAsync()
    {
        if (await context.RoomTypes.AnyAsync())
        {
            return;
        }

        var existingNames = await context.RoomTypes
            .AsNoTracking()
            .Select(item => item.Name)
            .ToListAsync();

        var missingRoomTypes = new List<RoomType>();
        if (!existingNames.Any(item => string.Equals(item, "AC", StringComparison.OrdinalIgnoreCase)))
        {
            missingRoomTypes.Add(new RoomType { Name = "AC", Description = "Air Conditioned", BaseRate = 0 });
        }

        if (!existingNames.Any(item => string.Equals(item, "NonAC", StringComparison.OrdinalIgnoreCase) ||
                                       string.Equals(item, "Non AC", StringComparison.OrdinalIgnoreCase)))
        {
            missingRoomTypes.Add(new RoomType { Name = "NonAC", Description = "Non Air Conditioned", BaseRate = 0 });
        }

        if (missingRoomTypes.Count > 0)
        {
            context.RoomTypes.AddRange(missingRoomTypes);
            await context.SaveChangesAsync();
        }
    }

    private async Task EnsureSimpleDefaultsAsync<T>(DbSet<T> set, IReadOnlyList<string> defaults, Func<string, T> factory)
        where T : class
    {
        var existingNames = await set
            .AsNoTracking()
            .Select(item => EF.Property<string>(item, nameof(BedType.Name)))
            .ToListAsync();

        if (existingNames.Count > 0)
        {
            return;
        }

        set.AddRange(defaults.Select(factory));
        await context.SaveChangesAsync();
    }

    private async Task EnsureDefaultGstTaxesAsync()
    {
        if (await context.GstTaxSettings.AnyAsync())
        {
            return;
        }

        var defaults = new[]
        {
            new GstTaxSetting { Name = "Room", ValueType = "Percent", Value = 18 },
            new GstTaxSetting { Name = "Restaurant Amount", ValueType = "Percent", Value = 18 },
            new GstTaxSetting { Name = "Amenities Amount", ValueType = "Percent", Value = 18 },
            new GstTaxSetting { Name = "Advanced Amount", ValueType = "Percent", Value = 0 },
            new GstTaxSetting { Name = "SGST", ValueType = "Percent", Value = 9 },
            new GstTaxSetting { Name = "CGST", ValueType = "Percent", Value = 9 }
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

    private static string NormalizeTaxValueType(string? valueType)
    {
        return string.Equals(valueType, "INR", StringComparison.OrdinalIgnoreCase) ? "INR" : "Percent";
    }

    private static string NormalizeName(string? name) => (name ?? string.Empty).Trim();
}
