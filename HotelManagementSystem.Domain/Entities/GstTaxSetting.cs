namespace HotelManagementSystem.Domain.Entities;

public class GstTaxSetting
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string ValueType { get; set; } = "Percent";
    public decimal Value { get; set; }
}
