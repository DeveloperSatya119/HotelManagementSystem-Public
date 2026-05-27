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

[Authorize]
public sealed class RoomsController(
    HotelDbContext context,
    IValidator<RoomFormViewModel> roomValidator,
    PermissionService permissionService) : Controller
{
    public async Task<IActionResult> Index(string? q, string? status)
    {
        await EnsureDefaultRoomTypesAsync();
        ViewBag.CanEdit = await permissionService.CanAsync(User, "Action:EditRooms");
        ViewBag.CanUpdate = await permissionService.CanAsync(User, "Action:UpdateRooms");
        ViewBag.CanDelete = await permissionService.CanAsync(User, "Action:DeleteRooms");
        ViewBag.RoomTypes = await context.RoomTypes.AsNoTracking().OrderBy(item => item.Name).ToListAsync();
        ViewBag.BedTypes = await EnsureDefaultBedTypesAsync();
        var query = context.Rooms.AsNoTracking().Include(item => item.RoomType).AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            query = query.Where(room =>
                room.RoomNumber.Contains(q) ||
                room.RoomType!.Name.Contains(q) ||
                room.BedType.Contains(q) ||
                (room.DoorLockCode != null && room.DoorLockCode.Contains(q)));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<HotelManagementSystem.Domain.Enums.RoomStatus>(status, out var roomStatus))
        {
            query = query.Where(room => room.Status == roomStatus);
        }

        ViewBag.Query = q;
        ViewBag.Status = status;
        var rooms = await query.OrderBy(item => item.RoomNumber).ToListAsync();

        return View(rooms);
    }

    public IActionResult Create()
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoomFormViewModel model)
    {
        var validation = await roomValidator.ValidateAsync(model);
        validation.AddToModelState(ModelState);

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Room details are invalid.";
            return RedirectToAction(nameof(Index));
        }

        context.Rooms.Add(new Room
        {
            RoomNumber = model.RoomNumber.Trim(),
            Floor = model.Floor,
            RatePerNight = model.RatePerNight,
            MaxOccupancy = model.MaxOccupancy,
            BedType = model.BedType.Trim(),
            DoorLockCode = model.DoorLockCode?.Trim(),
            Description = model.Description?.Trim(),
            RoomTypeId = model.RoomTypeId,
            Status = model.Status
        });

        await context.SaveChangesAsync();
        TempData["Success"] = "Room created successfully.";
        return RedirectToAction(nameof(Index));
    }

    public IActionResult Edit(int id)
    {
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RoomFormViewModel model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateRooms"))
        {
            TempData["Error"] = "You do not have permission to update rooms.";
            return RedirectToAction(nameof(Index));
        }

        if (id != model.Id)
        {
            return BadRequest();
        }

        var validation = await roomValidator.ValidateAsync(model);
        validation.AddToModelState(ModelState);

        if (!ModelState.IsValid)
        {
            TempData["Message"] = "Room details are invalid.";
            return RedirectToAction(nameof(Index));
        }

        var room = await context.Rooms.FindAsync(id);
        if (room is null)
        {
            return NotFound();
        }

        room.RoomNumber = model.RoomNumber.Trim();
        room.Floor = model.Floor;
        room.RatePerNight = model.RatePerNight;
        room.MaxOccupancy = model.MaxOccupancy;
        room.BedType = model.BedType.Trim();
        room.DoorLockCode = model.DoorLockCode?.Trim();
        room.Description = model.Description?.Trim();
        room.RoomTypeId = model.RoomTypeId;
        room.Status = model.Status;

        await context.SaveChangesAsync();
        TempData["Success"] = "Room updated successfully.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        if (!await permissionService.CanAsync(User, "Action:DeleteRooms"))
        {
            TempData["Error"] = "You do not have permission to delete rooms.";
            return RedirectToAction(nameof(Index));
        }

        var room = await context.Rooms.FindAsync(id);
        if (room is not null)
        {
            context.Rooms.Remove(room);
            await context.SaveChangesAsync();
        TempData["Success"] = "Room deleted successfully.";
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task EnsureDefaultRoomTypesAsync()
    {
        if (await context.RoomTypes.AnyAsync())
        {
            return;
        }

        var missingRoomTypes = new List<RoomType>();
        missingRoomTypes.Add(new RoomType
        {
            Name = "AC",
            Description = "Air Conditioned",
            BaseRate = 0
        });
        missingRoomTypes.Add(new RoomType
        {
            Name = "NonAC",
            Description = "Non Air Conditioned",
            BaseRate = 0
        });

        context.RoomTypes.AddRange(missingRoomTypes);
        await context.SaveChangesAsync();
    }

    private async Task<IReadOnlyList<BedType>> EnsureDefaultBedTypesAsync()
    {
        var existingNames = await context.BedTypes
            .AsNoTracking()
            .Select(item => item.Name)
            .ToListAsync();

        if (existingNames.Count > 0)
        {
            return await context.BedTypes.AsNoTracking().OrderBy(item => item.Name).ToListAsync();
        }

        var defaultNames = new[] { "Single", "Double", "Twin", "Queen", "King" };
        context.BedTypes.AddRange(defaultNames.Select(defaultName => new BedType { Name = defaultName }));
        await context.SaveChangesAsync();

        return await context.BedTypes.AsNoTracking().OrderBy(item => item.Name).ToListAsync();
    }
}
