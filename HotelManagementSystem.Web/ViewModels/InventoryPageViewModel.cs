namespace HotelManagementSystem.Web.ViewModels;

public sealed class InventoryPageViewModel
{
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string PageKey { get; set; } = string.Empty;
    public string PrimaryAction { get; set; } = string.Empty;
    public string PrimaryActionModalId { get; set; } = string.Empty;
    public string ExportAction { get; set; } = string.Empty;
    public string SearchPlaceholder { get; set; } = "Search inventory";
    public IReadOnlyList<InventoryMetricViewModel> Metrics { get; set; } = [];
    public IReadOnlyList<string> TableHeaders { get; set; } = [];
    public IReadOnlyList<InventoryTableRowViewModel> Rows { get; set; } = [];
}

public sealed class InventoryMetricViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string ColorClass { get; set; } = "text-bg-primary";
}

public sealed class InventoryTableRowViewModel
{
    public int Id { get; set; }
    public IReadOnlyList<string> Cells { get; set; } = [];
    public string EditModalId { get; set; } = string.Empty;
    public string DeleteAction { get; set; } = string.Empty;
}

public sealed class InventoryStockRowViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Unit { get; set; } = string.Empty;
    public decimal OpeningStock { get; set; }
    public decimal StockIn { get; set; }
    public decimal StockOut { get; set; }
    public decimal Available { get; set; }
    public decimal ReorderLevel { get; set; }
    public decimal UnitCost { get; set; }
}
