using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

[Authorize(Roles = "Admin")]
public sealed class MenuSettingsController(HotelDbContext context) : Controller
{
    public static readonly IReadOnlyDictionary<string, string> SidebarMenus = new Dictionary<string, string>
    {
        ["Menu:Rooms"] = "Rooms",
        ["Menu:Customers"] = "Customers",
        ["Menu:RoomTypeMaster"] = "Room Type Master",
        ["Menu:BedTypeMaster"] = "BedType Master",
        ["Menu:NationalityMaster"] = "Nationality Master",
        ["Menu:IdTypeMaster"] = "ID Type Master",
        ["Menu:GstMaster"] = "GST Master",
        ["Menu:Bookings"] = "Bookings",
        ["Menu:CheckIn"] = "Check-In",
        ["Menu:CheckOut"] = "Check-Out",
        ["Menu:Billing"] = "Billing",
        ["Menu:RoomsReport"] = "Rooms Reports",
        ["Menu:CustomersReport"] = "Customers Report",
        ["Menu:BookingReport"] = "Booking Report",
        ["Menu:CheckInReport"] = "Checkin Report",
        ["Menu:CheckOutReport"] = "CheckOut Report",
        ["Menu:InventoryDashboard"] = "Inventory Overview",
        ["Menu:InventoryItems"] = "Inventory Items",
        ["Menu:InventoryStock"] = "Inventory Stock",
        ["Menu:InventoryInward"] = "Stock In",
        ["Menu:InventoryOutward"] = "Stock Out",
        ["Menu:InventorySuppliers"] = "Suppliers",
        ["Menu:InventoryPurchaseOrders"] = "Purchase Orders",
        ["Menu:InventoryLowStock"] = "Low Stock Alerts",
        ["Menu:InventoryReports"] = "Inventory Reports",
        ["Menu:RoleMaster"] = "Role Master",
        ["Menu:Users"] = "Users",
        ["Menu:AuditLogs"] = "Audit Logs",
        ["Menu:ExceptionLogs"] = "Exception Logs",
        ["Menu:Database"] = "Database",
        ["Menu:EmailSettings"] = "Email Settings",
        ["Menu:BusinessDay"] = "SOD / COD"
    };

    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> SidebarMenuGroups = new Dictionary<string, IReadOnlyList<string>>
    {
        ["Master"] = ["Menu:RoomTypeMaster", "Menu:BedTypeMaster", "Menu:NationalityMaster", "Menu:IdTypeMaster", "Menu:GstMaster", "Menu:RoleMaster"],
        ["Management"] = ["Menu:Rooms", "Menu:Customers"],
        ["Operations"] = ["Menu:Bookings", "Menu:CheckIn", "Menu:Billing", "Menu:CheckOut", "Menu:BusinessDay"],
        ["Reports"] = ["Menu:RoomsReport", "Menu:CustomersReport", "Menu:BookingReport", "Menu:CheckInReport", "Menu:CheckOutReport"],
        ["Inventory"] =
        [
            "Menu:InventoryDashboard",
            "Menu:InventoryItems",
            "Menu:InventoryStock",
            "Menu:InventoryInward",
            "Menu:InventoryOutward",
            "Menu:InventorySuppliers",
            "Menu:InventoryPurchaseOrders",
            "Menu:InventoryLowStock",
            "Menu:InventoryReports"
        ],
        ["Administration"] = ["Menu:Users", "Menu:AuditLogs", "Menu:ExceptionLogs", "Menu:Database", "Menu:EmailSettings"]
    };

    public static readonly IReadOnlyDictionary<string, string> EditButtons = new Dictionary<string, string>
    {
        ["Action:EditRooms"] = "Edit Rooms",
        ["Action:EditCustomers"] = "Edit Customers",
        ["Action:EditBookings"] = "Edit Bookings",
        ["Action:EditInventory"] = "Edit Inventory",
        ["Action:EditRoles"] = "Edit Roles"
    };

    public static readonly IReadOnlyDictionary<string, string> UpdateButtons = new Dictionary<string, string>
    {
        ["Action:UpdateRooms"] = "Update Rooms",
        ["Action:UpdateCustomers"] = "Update Customers",
        ["Action:UpdateBookings"] = "Update Bookings",
        ["Action:UpdateInventory"] = "Update Inventory",
        ["Action:UpdateRoles"] = "Update Roles"
    };

    public static readonly IReadOnlyDictionary<string, string> DeleteButtons = new Dictionary<string, string>
    {
        ["Action:DeleteRooms"] = "Delete Rooms",
        ["Action:DeleteInventory"] = "Delete Inventory",
        ["Action:DeleteRoles"] = "Delete Roles"
    };

    private static IEnumerable<string> AllPermissionKeys => SidebarMenus.Keys
        .Concat(EditButtons.Keys)
        .Concat(UpdateButtons.Keys)
        .Concat(DeleteButtons.Keys);

    public async Task<IActionResult> Index(int? userId)
    {
        var users = await context.Users.AsNoTracking()
            .Where(user => user.Role != "Admin" && user.IsActive)
            .OrderBy(user => user.FullName)
            .ToListAsync();

        var selectedUserId = userId ?? users.FirstOrDefault()?.Id;
        var permissions = selectedUserId is null
            ? []
            : await context.UserMenuPermissions
                .AsNoTracking()
                .Where(permission => permission.UserId == selectedUserId)
                .ToListAsync();

        ViewBag.Users = users;
        ViewBag.SelectedUserId = selectedUserId;
        ViewBag.Permissions = permissions.ToDictionary(permission => permission.MenuKey, permission => permission.IsVisible);
        ViewBag.SidebarMenus = SidebarMenus;
        ViewBag.SidebarMenuGroups = SidebarMenuGroups;
        ViewBag.EditButtons = EditButtons;
        ViewBag.UpdateButtons = UpdateButtons;
        ViewBag.DeleteButtons = DeleteButtons;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(int userId, string[] visibleMenus)
    {
        var existingPermissions = await context.UserMenuPermissions
            .Where(permission => permission.UserId == userId)
            .ToListAsync();

        foreach (var menu in AllPermissionKeys)
        {
            var permission = existingPermissions.FirstOrDefault(item => item.MenuKey == menu);
            if (permission is null)
            {
                context.UserMenuPermissions.Add(new UserMenuPermission
                {
                    UserId = userId,
                    MenuKey = menu,
                    IsVisible = visibleMenus.Contains(menu)
                });
            }
            else
            {
                permission.IsVisible = visibleMenus.Contains(menu);
            }
        }

        await context.SaveChangesAsync();
        TempData["Success"] = "Permissions updated successfully.";
        return RedirectToAction(nameof(Index), new { userId });
    }
}
