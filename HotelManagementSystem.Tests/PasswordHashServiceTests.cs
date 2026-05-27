using HotelManagementSystem.Application.Security;

namespace HotelManagementSystem.Tests;

[TestClass]
public sealed class PasswordHashServiceTests
{
    [TestMethod]
    public void VerifyPassword_ReturnsTrue_ForMatchingPassword()
    {
        var hash = PasswordHashService.HashPassword("admin123");

        Assert.IsTrue(PasswordHashService.VerifyPassword("admin123", hash));
    }

    [TestMethod]
    public void VerifyPassword_ReturnsFalse_ForDifferentPassword()
    {
        var hash = PasswordHashService.HashPassword("admin123");

        Assert.IsFalse(PasswordHashService.VerifyPassword("wrong-password", hash));
    }

    [TestMethod]
    public void HashPassword_ReturnsDifferentHashes_ForSamePassword()
    {
        var firstHash = PasswordHashService.HashPassword("admin123");
        var secondHash = PasswordHashService.HashPassword("admin123");

        Assert.AreNotEqual(firstHash, secondHash);
        Assert.IsTrue(PasswordHashService.VerifyPassword("admin123", firstHash));
        Assert.IsTrue(PasswordHashService.VerifyPassword("admin123", secondHash));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("not-a-valid-hash")]
    [DataRow("100000.invalid-base64.invalid-base64")]
    public void VerifyPassword_ReturnsFalse_ForMalformedHash(string hash)
    {
        Assert.IsFalse(PasswordHashService.VerifyPassword("admin123", hash));
    }
}
