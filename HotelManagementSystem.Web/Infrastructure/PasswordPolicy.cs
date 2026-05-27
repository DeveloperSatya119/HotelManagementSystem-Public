using System.Text.RegularExpressions;

namespace HotelManagementSystem.Web.Infrastructure;

public static partial class PasswordPolicy
{
    public const int ExpirationDays = 90;
    public const string Description = "Password must be at least 8 characters and include uppercase, lowercase, number, and special character.";

    public static bool IsValid(string password)
    {
        return PasswordRegex().IsMatch(password);
    }

    public static bool IsExpired(DateTime changedAtUtc)
    {
        return changedAtUtc <= DateTime.UtcNow.AddDays(-ExpirationDays);
    }

    [GeneratedRegex(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).{8,}$")]
    private static partial Regex PasswordRegex();
}
