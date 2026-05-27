namespace HotelManagementSystem.Web.ViewModels;

public sealed class MasterListViewModel
{
    public string Title { get; set; } = string.Empty;
    public string CreateAction { get; set; } = string.Empty;
    public string EditAction { get; set; } = string.Empty;
    public string DeleteAction { get; set; } = string.Empty;
    public string? Query { get; set; }
    public bool ShowBaseRate { get; set; }
    public bool ShowDescription { get; set; }
    public bool ShowTaxFields { get; set; }
    public IReadOnlyList<MasterListItemViewModel> Items { get; set; } = [];
}

public sealed class MasterListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? BaseRate { get; set; }
    public string? ValueType { get; set; }
    public decimal? Value { get; set; }
}
