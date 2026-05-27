using HotelManagementSystem.Web.Controllers;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Tests;

[TestClass]
public sealed class MastersControllerTests
{
    [TestMethod]
    public async Task RoomTypes_SeedsDefaults_WhenTableIsEmpty()
    {
        await using var context = TestDbContextFactory.Create();
        var controller = new MastersController(context);

        await controller.RoomTypes(null);

        var roomTypeNames = await context.RoomTypes.Select(item => item.Name).ToListAsync();
        CollectionAssert.Contains(roomTypeNames, "AC");
        CollectionAssert.Contains(roomTypeNames, "NonAC");
    }

    [TestMethod]
    public async Task RoomTypes_DoesNotRecreateDeletedDefault_WhenOtherRowsExist()
    {
        await using var context = TestDbContextFactory.Create();
        var controller = new MastersController(context);
        controller.UseUser(1, "Admin");
        await controller.RoomTypes(null);

        var nonAc = await context.RoomTypes.SingleAsync(item => item.Name == "NonAC");
        await controller.DeleteRoomType(nonAc.Id);
        await controller.RoomTypes(null);

        Assert.IsTrue(await context.RoomTypes.AnyAsync(item => item.Name == "AC"));
        Assert.IsFalse(await context.RoomTypes.AnyAsync(item => item.Name == "NonAC"));
    }

    [TestMethod]
    public async Task GstTaxes_DoesNotRecreateDeletedDefault_WhenOtherRowsExist()
    {
        await using var context = TestDbContextFactory.Create();
        var controller = new MastersController(context);
        controller.UseUser(1, "Admin");
        await controller.GstTaxes(null);

        var roomTax = await context.GstTaxSettings.SingleAsync(item => item.Name == "Room");
        await controller.DeleteGstTax(roomTax.Id);
        await controller.GstTaxes(null);

        Assert.IsTrue(await context.GstTaxSettings.AnyAsync(item => item.Name == "SGST"));
        Assert.IsFalse(await context.GstTaxSettings.AnyAsync(item => item.Name == "Room"));
    }
}
