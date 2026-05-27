using HotelManagementSystem.Web.Infrastructure;

namespace HotelManagementSystem.Tests;

[TestClass]
public sealed class PasswordPolicyTests
{
    [TestMethod]
    public void IsValid_AcceptsPassword_WithRequiredComplexity()
    {
        Assert.IsTrue(PasswordPolicy.IsValid("Welcome@123"));
    }

    [TestMethod]
    [DataRow("welcome@123")]
    [DataRow("WELCOME@123")]
    [DataRow("Welcome@@@")]
    [DataRow("Welcome123")]
    [DataRow("Wel@1")]
    public void IsValid_RejectsPassword_WhenComplexityRequirementIsMissing(string password)
    {
        Assert.IsFalse(PasswordPolicy.IsValid(password));
    }

    [TestMethod]
    public void IsExpired_ReturnsTrue_WhenPasswordIsOlderThanPolicyWindow()
    {
        Assert.IsTrue(PasswordPolicy.IsExpired(DateTime.UtcNow.AddDays(-91)));
    }

    [TestMethod]
    public void IsExpired_ReturnsFalse_WhenPasswordIsInsidePolicyWindow()
    {
        Assert.IsFalse(PasswordPolicy.IsExpired(DateTime.UtcNow.AddDays(-10)));
    }
}
