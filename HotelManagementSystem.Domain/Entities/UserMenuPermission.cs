namespace HotelManagementSystem.Domain.Entities;

public class UserMenuPermission
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string MenuKey { get; set; } = string.Empty;
    public bool IsVisible { get; set; } = true;

    public ApplicationUser? User { get; set; }
}
