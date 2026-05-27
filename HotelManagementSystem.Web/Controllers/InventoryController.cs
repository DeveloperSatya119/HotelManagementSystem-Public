using System.Text;
using HotelManagementSystem.Domain.Constants;
using HotelManagementSystem.Domain.Entities;
using HotelManagementSystem.Infrastructure.Data;
using HotelManagementSystem.Web.Infrastructure;
using HotelManagementSystem.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Controllers;

[Authorize]
public sealed class InventoryController(HotelDbContext context, PermissionService permissionService) : Controller
{
    public async Task<IActionResult> Dashboard()
    {
        var stock = await GetStockRowsAsync();
        await LoadInventoryLookupsAsync();

        return await InventoryView(new InventoryPageViewModel
        {
            PageKey = "Dashboard",
            Title = "Inventory Overview",
            Subtitle = "Stock position, low stock items, and recent inventory movement",
            SearchPlaceholder = "Search item, category, or status",
            Metrics =
            [
                Metric("Total Items", stock.Count.ToString(), "text-bg-primary"),
                Metric("Low Stock", stock.Count(item => item.Available <= item.ReorderLevel).ToString(), "text-bg-warning"),
                Metric("Out of Stock", stock.Count(item => item.Available <= 0).ToString(), "text-bg-danger"),
                Metric("Stock Value", FormatMoney(stock.Sum(item => item.Available * item.UnitCost)), "text-bg-success")
            ],
            TableHeaders = ["Item", "Category", "Available", "Reorder Level", "Status"],
            Rows = stock.Select(item => Row(item.Id, item.Name, item.Category, FormatQuantity(item.Available, item.Unit), FormatQuantity(item.ReorderLevel, item.Unit), StockStatus(item.Available, item.ReorderLevel))).ToList()
        });
    }

    public async Task<IActionResult> Items()
    {
        var items = await context.InventoryItems.AsNoTracking().Include(item => item.Category).OrderBy(item => item.Name).ToListAsync();
        await LoadInventoryLookupsAsync();
        ViewBag.ItemRecords = items;

        return await InventoryView(new InventoryPageViewModel
        {
            PageKey = "Items",
            Title = "Inventory Items",
            Subtitle = "Master list for consumables, assets, amenities, and maintenance materials",
            PrimaryAction = "Add Item",
            PrimaryActionModalId = "itemModal",
            SearchPlaceholder = "Search item name, SKU, category, or unit",
            Metrics =
            [
                Metric("Active Items", items.Count(item => item.IsActive).ToString(), "text-bg-primary"),
                Metric("Categories", items.Select(item => item.CategoryId).Distinct().Count().ToString(), "text-bg-success"),
                Metric("Inactive", items.Count(item => !item.IsActive).ToString(), "text-bg-warning")
            ],
            TableHeaders = ["SKU", "Item", "Category", "Unit", "Reorder Level", "Status"],
            Rows = items.Select(item => RowWithActions(item.Id, "EditItem", "DeleteItem", item.Sku, item.Name, item.Category?.Name ?? string.Empty, item.Unit, FormatNumber(item.ReorderLevel), item.IsActive ? "Active" : "Inactive")).ToList()
        });
    }

    public async Task<IActionResult> Stock()
    {
        var stock = await GetStockRowsAsync();
        await LoadInventoryLookupsAsync();
        ViewBag.StockRows = stock;

        return await InventoryView(new InventoryPageViewModel
        {
            PageKey = "Stock",
            Title = "Stock",
            Subtitle = "Current stock calculated from opening stock, stock in, and stock out",
            PrimaryAction = "Stock Check",
            PrimaryActionModalId = "stockCheckModal",
            ExportAction = nameof(ExportStock),
            SearchPlaceholder = "Search current stock",
            Metrics =
            [
                Metric("Available Items", stock.Count(item => item.Available > 0).ToString(), "text-bg-primary"),
                Metric("Total In", FormatNumber(stock.Sum(item => item.StockIn)), "text-bg-success"),
                Metric("Total Out", FormatNumber(stock.Sum(item => item.StockOut)), "text-bg-warning")
            ],
            TableHeaders = ["Item", "Category", "Opening", "In", "Out", "Available"],
            Rows = stock.Select(item => Row(item.Id, item.Name, item.Category, FormatQuantity(item.OpeningStock, item.Unit), FormatQuantity(item.StockIn, item.Unit), FormatQuantity(item.StockOut, item.Unit), FormatQuantity(item.Available, item.Unit))).ToList()
        });
    }

    public async Task<IActionResult> Inward()
    {
        var transactions = await GetTransactionsAsync(InventoryTransactionTypes.In);
        await LoadInventoryLookupsAsync();
        ViewBag.TransactionRecords = transactions;
        ViewBag.TransactionType = InventoryTransactionTypes.In;

        return await InventoryView(new InventoryPageViewModel
        {
            PageKey = "Inward",
            Title = "Stock In",
            Subtitle = "Goods received from suppliers, purchases, and stock returns",
            PrimaryAction = "New Stock In",
            PrimaryActionModalId = "stockInModal",
            SearchPlaceholder = "Search GRN, supplier, or item",
            Metrics =
            [
                Metric("Today Inward", transactions.Count(transaction => transaction.TransactionDate.Date == DateTime.UtcNow.Date).ToString(), "text-bg-success"),
                Metric("Receipts", transactions.Count.ToString(), "text-bg-primary"),
                Metric("Received Qty", FormatNumber(transactions.Sum(transaction => transaction.Quantity)), "text-bg-warning")
            ],
            TableHeaders = ["GRN No", "Supplier", "Item", "Quantity", "Received By", "Date"],
            Rows = transactions.Select(transaction => RowWithActions(transaction.Id, "EditTransaction", "DeleteTransaction", transaction.ReferenceNumber, transaction.InventorySupplier?.Name ?? "Internal", transaction.InventoryItem?.Name ?? string.Empty, FormatQuantity(transaction.Quantity, transaction.InventoryItem?.Unit ?? string.Empty), transaction.PerformedBy, transaction.TransactionDate.ToLocalTime().ToString("dd-MMM-yyyy"))).ToList()
        });
    }

    public async Task<IActionResult> Outward()
    {
        var transactions = await GetTransactionsAsync(InventoryTransactionTypes.Out);
        await LoadInventoryLookupsAsync();
        ViewBag.TransactionRecords = transactions;
        ViewBag.TransactionType = InventoryTransactionTypes.Out;

        return await InventoryView(new InventoryPageViewModel
        {
            PageKey = "Outward",
            Title = "Stock Out",
            Subtitle = "Issue items to rooms, housekeeping, maintenance, and departments",
            PrimaryAction = "New Stock Out",
            PrimaryActionModalId = "stockOutModal",
            SearchPlaceholder = "Search issue slip, department, or item",
            Metrics =
            [
                Metric("Today Issues", transactions.Count(transaction => transaction.TransactionDate.Date == DateTime.UtcNow.Date).ToString(), "text-bg-primary"),
                Metric("Departments", transactions.Select(transaction => transaction.Department).Distinct().Count().ToString(), "text-bg-success"),
                Metric("Issued Qty", FormatNumber(transactions.Sum(transaction => transaction.Quantity)), "text-bg-warning")
            ],
            TableHeaders = ["Issue No", "Department", "Item", "Quantity", "Issued By", "Date"],
            Rows = transactions.Select(transaction => RowWithActions(transaction.Id, "EditTransaction", "DeleteTransaction", transaction.ReferenceNumber, transaction.Department, transaction.InventoryItem?.Name ?? string.Empty, FormatQuantity(transaction.Quantity, transaction.InventoryItem?.Unit ?? string.Empty), transaction.PerformedBy, transaction.TransactionDate.ToLocalTime().ToString("dd-MMM-yyyy"))).ToList()
        });
    }

    public async Task<IActionResult> Suppliers()
    {
        var suppliers = await context.InventorySuppliers.AsNoTracking().OrderBy(supplier => supplier.Name).ToListAsync();
        ViewBag.SupplierRecords = suppliers;

        return await InventoryView(new InventoryPageViewModel
        {
            PageKey = "Suppliers",
            Title = "Suppliers",
            Subtitle = "Vendor contacts, supply categories, and payment terms",
            PrimaryAction = "Add Supplier",
            PrimaryActionModalId = "supplierModal",
            SearchPlaceholder = "Search supplier name, phone, or category",
            Metrics =
            [
                Metric("Active Suppliers", suppliers.Count(supplier => supplier.IsActive).ToString(), "text-bg-primary"),
                Metric("Preferred", suppliers.Count(supplier => supplier.IsPreferred).ToString(), "text-bg-success"),
                Metric("Inactive", suppliers.Count(supplier => !supplier.IsActive).ToString(), "text-bg-warning")
            ],
            TableHeaders = ["Supplier", "Category", "Contact", "Payment Terms", "Status"],
            Rows = suppliers.Select(supplier => RowWithActions(supplier.Id, "EditSupplier", "DeleteSupplier", supplier.Name, supplier.Category, supplier.ContactNumber, supplier.PaymentTerms, supplier.IsPreferred ? "Preferred" : supplier.IsActive ? "Active" : "Inactive")).ToList()
        });
    }

    public async Task<IActionResult> PurchaseOrders()
    {
        var orders = await GetPurchaseOrdersAsync();
        await LoadInventoryLookupsAsync();
        ViewBag.PurchaseOrderRecords = orders;

        return await InventoryView(new InventoryPageViewModel
        {
            PageKey = "PurchaseOrders",
            Title = "Purchase Orders",
            Subtitle = "Purchase requests, approvals, supplier orders, and pending receipts",
            PrimaryAction = "New PO",
            PrimaryActionModalId = "purchaseOrderModal",
            SearchPlaceholder = "Search PO number, supplier, or status",
            Metrics =
            [
                Metric("Open PO", orders.Count(order => order.Status == "Open").ToString(), "text-bg-primary"),
                Metric("Pending Approval", orders.Count(order => order.Status == "Pending Approval").ToString(), "text-bg-warning"),
                Metric("Overdue", orders.Count(order => order.ExpectedDate.Date < DateTime.UtcNow.Date && order.Status != "Closed").ToString(), "text-bg-danger")
            ],
            TableHeaders = ["PO No", "Supplier", "Items", "Amount", "Status", "Expected"],
            Rows = orders.Select(order => RowWithActions(order.Id, "EditPurchaseOrder", "DeletePurchaseOrder", order.PurchaseOrderNumber, order.InventorySupplier?.Name ?? string.Empty, order.ItemsCount.ToString(), FormatMoney(order.Amount), order.Status, order.ExpectedDate.ToLocalTime().ToString("dd-MMM-yyyy"))).ToList()
        });
    }

    public async Task<IActionResult> LowStock()
    {
        var stock = (await GetStockRowsAsync()).Where(item => item.Available <= item.ReorderLevel).OrderBy(item => item.Available).ToList();
        await LoadInventoryLookupsAsync();
        ViewBag.LowStockRows = stock;

        return await InventoryView(new InventoryPageViewModel
        {
            PageKey = "LowStock",
            Title = "Low Stock Alerts",
            Subtitle = "Items below reorder level and items currently unavailable",
            PrimaryAction = "Create PO",
            PrimaryActionModalId = "createPoModal",
            SearchPlaceholder = "Search low stock item",
            Metrics =
            [
                Metric("Below Reorder", stock.Count.ToString(), "text-bg-warning"),
                Metric("Out of Stock", stock.Count(item => item.Available <= 0).ToString(), "text-bg-danger"),
                Metric("Suggested PO", stock.Sum(item => Math.Max(item.ReorderLevel * 2 - item.Available, 0)).ToString("0.##"), "text-bg-primary")
            ],
            TableHeaders = ["Item", "Available", "Reorder Level", "Suggested Order", "Priority"],
            Rows = stock.Select(item => Row(item.Id, item.Name, FormatQuantity(item.Available, item.Unit), FormatQuantity(item.ReorderLevel, item.Unit), FormatQuantity(Math.Max(item.ReorderLevel * 2 - item.Available, 0), item.Unit), item.Available <= 0 ? "Critical" : "High")).ToList()
        });
    }

    public async Task<IActionResult> Reports()
    {
        var stock = await GetStockRowsAsync();
        var transactions = await context.InventoryTransactions.AsNoTracking().ToListAsync();
        var purchaseOrders = await context.InventoryPurchaseOrders.AsNoTracking().ToListAsync();

        return await InventoryView(new InventoryPageViewModel
        {
            PageKey = "Reports",
            Title = "Inventory Reports",
            Subtitle = "Stock ledger, valuation, consumption, purchase, and supplier reports",
            PrimaryAction = "Export",
            PrimaryActionModalId = "exportModal",
            SearchPlaceholder = "Search report name",
            Metrics =
            [
                Metric("Reports", "4", "text-bg-primary"),
                Metric("Transactions", transactions.Count.ToString(), "text-bg-success"),
                Metric("Open PO", purchaseOrders.Count(order => order.Status != "Closed").ToString(), "text-bg-warning")
            ],
            TableHeaders = ["Report", "Description", "Current Data", "Format"],
            Rows =
            [
                Row(1, "Stock Ledger", "Opening, inward, outward, and closing balance", $"{stock.Count} items", "CSV"),
                Row(2, "Consumption Report", "Department and room-wise item usage", $"{transactions.Count(item => item.TransactionType == InventoryTransactionTypes.Out)} issues", "CSV"),
                Row(3, "Purchase Report", "Supplier purchase and pending PO summary", $"{purchaseOrders.Count} purchase orders", "CSV"),
                Row(4, "Valuation Report", "Current stock valuation by category", FormatMoney(stock.Sum(item => item.Available * item.UnitCost)), "CSV")
            ]
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateItem(InventoryItem model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(model.Sku) || string.IsNullOrWhiteSpace(model.Name))
        {
            TempData["Error"] = "SKU and item name are required.";
            return RedirectToAction(nameof(Items));
        }

        context.InventoryItems.Add(model);
        await context.SaveChangesAsync();
        TempData["Success"] = "Inventory item added successfully.";
        return RedirectToAction(nameof(Items));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditItem(InventoryItem model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        var item = await context.InventoryItems.FindAsync(model.Id);
        if (item is null)
        {
            TempData["Error"] = "Inventory item not found.";
            return RedirectToAction(nameof(Items));
        }

        item.Sku = model.Sku;
        item.Name = model.Name;
        item.CategoryId = model.CategoryId;
        item.Unit = model.Unit;
        item.OpeningStock = model.OpeningStock;
        item.ReorderLevel = model.ReorderLevel;
        item.UnitCost = model.UnitCost;
        item.IsActive = model.IsActive;
        await context.SaveChangesAsync();
        TempData["Success"] = "Inventory item updated successfully.";
        return RedirectToAction(nameof(Items));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteItem(int id)
    {
        if (!await permissionService.CanAsync(User, "Action:DeleteInventory"))
        {
            return Forbid();
        }

        var item = await context.InventoryItems.FindAsync(id);
        if (item is null)
        {
            TempData["Error"] = "Inventory item not found.";
            return RedirectToAction(nameof(Items));
        }

        if (await context.InventoryTransactions.AnyAsync(transaction => transaction.InventoryItemId == id))
        {
            TempData["Error"] = "Item has stock transactions. Mark it inactive instead of deleting it.";
            return RedirectToAction(nameof(Items));
        }

        context.InventoryItems.Remove(item);
        await context.SaveChangesAsync();
        TempData["Success"] = "Inventory item deleted successfully.";
        return RedirectToAction(nameof(Items));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStockIn(InventoryTransaction model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        model.TransactionType = InventoryTransactionTypes.In;
        model.TransactionDate = NormalizeDate(model.TransactionDate);
        context.InventoryTransactions.Add(model);
        await context.SaveChangesAsync();
        TempData["Success"] = "Stock in recorded successfully.";
        return RedirectToAction(nameof(Inward));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateStockOut(InventoryTransaction model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        model.TransactionType = InventoryTransactionTypes.Out;
        model.TransactionDate = NormalizeDate(model.TransactionDate);
        context.InventoryTransactions.Add(model);
        await context.SaveChangesAsync();
        TempData["Success"] = "Stock out recorded successfully.";
        return RedirectToAction(nameof(Outward));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditTransaction(InventoryTransaction model, string returnAction)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        var transaction = await context.InventoryTransactions.FindAsync(model.Id);
        if (transaction is null)
        {
            TempData["Error"] = "Inventory transaction not found.";
            return RedirectToAction(string.IsNullOrWhiteSpace(returnAction) ? nameof(Stock) : returnAction);
        }

        transaction.InventoryItemId = model.InventoryItemId;
        transaction.InventorySupplierId = model.InventorySupplierId;
        transaction.Quantity = model.Quantity;
        transaction.ReferenceNumber = model.ReferenceNumber;
        transaction.Department = model.Department;
        transaction.PerformedBy = model.PerformedBy;
        transaction.TransactionDate = NormalizeDate(model.TransactionDate);
        transaction.Notes = model.Notes;
        await context.SaveChangesAsync();
        TempData["Success"] = "Inventory transaction updated successfully.";
        return RedirectToAction(returnAction == nameof(Outward) ? nameof(Outward) : nameof(Inward));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTransaction(int id, string returnAction)
    {
        if (!await permissionService.CanAsync(User, "Action:DeleteInventory"))
        {
            return Forbid();
        }

        var transaction = await context.InventoryTransactions.FindAsync(id);
        if (transaction is not null)
        {
            context.InventoryTransactions.Remove(transaction);
            await context.SaveChangesAsync();
            TempData["Success"] = "Inventory transaction deleted successfully.";
        }

        return RedirectToAction(returnAction == nameof(Outward) ? nameof(Outward) : nameof(Inward));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSupplier(InventorySupplier model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        context.InventorySuppliers.Add(model);
        await context.SaveChangesAsync();
        TempData["Success"] = "Supplier added successfully.";
        return RedirectToAction(nameof(Suppliers));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSupplier(InventorySupplier model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        var supplier = await context.InventorySuppliers.FindAsync(model.Id);
        if (supplier is null)
        {
            TempData["Error"] = "Supplier not found.";
            return RedirectToAction(nameof(Suppliers));
        }

        supplier.Name = model.Name;
        supplier.Category = model.Category;
        supplier.ContactNumber = model.ContactNumber;
        supplier.PaymentTerms = model.PaymentTerms;
        supplier.IsPreferred = model.IsPreferred;
        supplier.IsActive = model.IsActive;
        await context.SaveChangesAsync();
        TempData["Success"] = "Supplier updated successfully.";
        return RedirectToAction(nameof(Suppliers));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSupplier(int id)
    {
        if (!await permissionService.CanAsync(User, "Action:DeleteInventory"))
        {
            return Forbid();
        }

        var supplier = await context.InventorySuppliers.FindAsync(id);
        if (supplier is null)
        {
            return RedirectToAction(nameof(Suppliers));
        }

        if (await context.InventoryTransactions.AnyAsync(transaction => transaction.InventorySupplierId == id) ||
            await context.InventoryPurchaseOrders.AnyAsync(order => order.InventorySupplierId == id))
        {
            TempData["Error"] = "Supplier has inventory activity. Mark it inactive instead of deleting it.";
            return RedirectToAction(nameof(Suppliers));
        }

        context.InventorySuppliers.Remove(supplier);
        await context.SaveChangesAsync();
        TempData["Success"] = "Supplier deleted successfully.";
        return RedirectToAction(nameof(Suppliers));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePurchaseOrder(InventoryPurchaseOrder model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        model.ExpectedDate = NormalizeDate(model.ExpectedDate);
        model.CreatedAt = DateTime.UtcNow;
        context.InventoryPurchaseOrders.Add(model);
        await context.SaveChangesAsync();
        TempData["Success"] = "Purchase order created successfully.";
        return RedirectToAction(nameof(PurchaseOrders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateLowStockPurchaseOrder(int inventoryItemId, int inventorySupplierId, decimal amount, DateTime expectedDate)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        var item = await context.InventoryItems.FindAsync(inventoryItemId);
        if (item is null)
        {
            TempData["Error"] = "Inventory item not found.";
            return RedirectToAction(nameof(LowStock));
        }

        context.InventoryPurchaseOrders.Add(new InventoryPurchaseOrder
        {
            PurchaseOrderNumber = $"PO-{DateTime.Now:yyyyMMddHHmmss}",
            InventorySupplierId = inventorySupplierId,
            ItemsCount = 1,
            Amount = amount,
            Status = "Open",
            ExpectedDate = NormalizeDate(expectedDate),
            CreatedAt = DateTime.UtcNow
        });
        await context.SaveChangesAsync();
        TempData["Success"] = $"Purchase order created for {item.Name}.";
        return RedirectToAction(nameof(LowStock));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPurchaseOrder(InventoryPurchaseOrder model)
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        var order = await context.InventoryPurchaseOrders.FindAsync(model.Id);
        if (order is null)
        {
            TempData["Error"] = "Purchase order not found.";
            return RedirectToAction(nameof(PurchaseOrders));
        }

        order.PurchaseOrderNumber = model.PurchaseOrderNumber;
        order.InventorySupplierId = model.InventorySupplierId;
        order.ItemsCount = model.ItemsCount;
        order.Amount = model.Amount;
        order.Status = model.Status;
        order.ExpectedDate = NormalizeDate(model.ExpectedDate);
        await context.SaveChangesAsync();
        TempData["Success"] = "Purchase order updated successfully.";
        return RedirectToAction(nameof(PurchaseOrders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePurchaseOrder(int id)
    {
        if (!await permissionService.CanAsync(User, "Action:DeleteInventory"))
        {
            return Forbid();
        }

        var order = await context.InventoryPurchaseOrders.FindAsync(id);
        if (order is not null)
        {
            context.InventoryPurchaseOrders.Remove(order);
            await context.SaveChangesAsync();
            TempData["Success"] = "Purchase order deleted successfully.";
        }

        return RedirectToAction(nameof(PurchaseOrders));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteStockCheck()
    {
        if (!await permissionService.CanAsync(User, "Action:UpdateInventory"))
        {
            return Forbid();
        }

        TempData["Success"] = "Stock check completed.";
        return RedirectToAction(nameof(Stock));
    }

    public async Task<IActionResult> ExportStock()
    {
        var stock = await GetStockRowsAsync();
        var csv = new StringBuilder();
        csv.AppendLine("Item,Category,Opening,Stock In,Stock Out,Available,Reorder Level,Unit Cost,Value");

        foreach (var item in stock)
        {
            csv.AppendLine(string.Join(",", Csv(item.Name), Csv(item.Category), FormatNumber(item.OpeningStock), FormatNumber(item.StockIn), FormatNumber(item.StockOut), FormatNumber(item.Available), FormatNumber(item.ReorderLevel), FormatNumber(item.UnitCost), FormatNumber(item.Available * item.UnitCost)));
        }

        return File(Encoding.UTF8.GetBytes(csv.ToString()), "text/csv", $"inventory-stock-{DateTime.Now:yyyyMMddHHmmss}.csv");
    }

    private async Task<List<InventoryTransaction>> GetTransactionsAsync(string transactionType)
    {
        return await context.InventoryTransactions
            .AsNoTracking()
            .Include(transaction => transaction.InventoryItem)
            .Include(transaction => transaction.InventorySupplier)
            .Where(transaction => transaction.TransactionType == transactionType)
            .OrderByDescending(transaction => transaction.TransactionDate)
            .ToListAsync();
    }

    private async Task<List<InventoryPurchaseOrder>> GetPurchaseOrdersAsync()
    {
        return await context.InventoryPurchaseOrders
            .AsNoTracking()
            .Include(order => order.InventorySupplier)
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync();
    }

    private async Task LoadInventoryLookupsAsync()
    {
        ViewBag.Categories = await context.InventoryCategories.AsNoTracking().OrderBy(category => category.Name).ToListAsync();
        ViewBag.Items = await context.InventoryItems.AsNoTracking().OrderBy(item => item.Name).ToListAsync();
        ViewBag.Suppliers = await context.InventorySuppliers.AsNoTracking().Where(supplier => supplier.IsActive).OrderBy(supplier => supplier.Name).ToListAsync();
    }

    private async Task<List<InventoryStockRowViewModel>> GetStockRowsAsync()
    {
        var items = await context.InventoryItems.AsNoTracking().Include(item => item.Category).OrderBy(item => item.Name).ToListAsync();
        var transactions = await context.InventoryTransactions
            .AsNoTracking()
            .GroupBy(transaction => new { transaction.InventoryItemId, transaction.TransactionType })
            .Select(group => new { group.Key.InventoryItemId, group.Key.TransactionType, Quantity = group.Sum(transaction => transaction.Quantity) })
            .ToListAsync();

        return items.Select(item =>
        {
            var stockIn = transactions.Where(transaction => transaction.InventoryItemId == item.Id && transaction.TransactionType == InventoryTransactionTypes.In).Sum(transaction => transaction.Quantity);
            var stockOut = transactions.Where(transaction => transaction.InventoryItemId == item.Id && transaction.TransactionType == InventoryTransactionTypes.Out).Sum(transaction => transaction.Quantity);

            return new InventoryStockRowViewModel
            {
                Id = item.Id,
                Name = item.Name,
                Category = item.Category?.Name ?? string.Empty,
                Unit = item.Unit,
                OpeningStock = item.OpeningStock,
                StockIn = stockIn,
                StockOut = stockOut,
                Available = item.OpeningStock + stockIn - stockOut,
                ReorderLevel = item.ReorderLevel,
                UnitCost = item.UnitCost
            };
        }).ToList();
    }

    private async Task<IActionResult> InventoryView(InventoryPageViewModel model)
    {
        var query = Request.Query["q"].ToString();
        if (!string.IsNullOrWhiteSpace(query))
        {
            model.Rows = model.Rows.Where(row => row.Cells.Any(cell => cell.Contains(query, StringComparison.OrdinalIgnoreCase))).ToList();
        }

        ViewBag.Query = query;
        ViewBag.CanEditInventory = await permissionService.CanAsync(User, "Action:EditInventory");
        ViewBag.CanUpdateInventory = await permissionService.CanAsync(User, "Action:UpdateInventory");
        ViewBag.CanDeleteInventory = await permissionService.CanAsync(User, "Action:DeleteInventory");
        ViewData["Title"] = model.Title;
        return View("InventoryPage", model);
    }

    private static InventoryTableRowViewModel Row(int id, params string[] cells)
    {
        return new InventoryTableRowViewModel
        {
            Id = id,
            Cells = cells
        };
    }

    private static InventoryTableRowViewModel RowWithActions(int id, string editAction, string deleteAction, params string[] cells)
    {
        return new InventoryTableRowViewModel
        {
            Id = id,
            Cells = cells,
            EditModalId = string.IsNullOrWhiteSpace(editAction) ? string.Empty : $"{editAction}-{id}",
            DeleteAction = deleteAction
        };
    }

    private static string StockStatus(decimal available, decimal reorderLevel)
    {
        if (available <= 0)
        {
            return "Out of Stock";
        }

        return available <= reorderLevel ? "Low Stock" : "Available";
    }

    private static DateTime NormalizeDate(DateTime date)
    {
        return date == default ? DateTime.UtcNow : DateTime.SpecifyKind(date, DateTimeKind.Local).ToUniversalTime();
    }

    private static string FormatQuantity(decimal quantity, string unit)
    {
        return $"{FormatNumber(quantity)} {unit}".Trim();
    }

    private static string FormatNumber(decimal value)
    {
        return value.ToString("0.##");
    }

    private static string FormatMoney(decimal value)
    {
        return value.ToString("C0");
    }

    private static string Csv(string value)
    {
        return $"\"{value.Replace("\"", "\"\"")}\"";
    }

    private static InventoryMetricViewModel Metric(string label, string value, string colorClass)
    {
        return new InventoryMetricViewModel { Label = label, Value = value, ColorClass = colorClass };
    }

}
