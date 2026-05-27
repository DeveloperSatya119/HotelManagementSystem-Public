using System.ComponentModel.DataAnnotations;

namespace HotelManagementSystem.Domain.Entities;

public class ApplicationUser
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    [MaxLength(120)]
    public string? Email { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime PasswordChangedAt { get; set; } = DateTime.UtcNow;
    public string? PasswordResetOtpHash { get; set; }
    public DateTime? PasswordResetOtpExpiresAt { get; set; }
    public string? PendingPasswordHash { get; set; }
    public string Role { get; set; } = "Receptionist";
    public bool IsActive { get; set; } = true;
}
