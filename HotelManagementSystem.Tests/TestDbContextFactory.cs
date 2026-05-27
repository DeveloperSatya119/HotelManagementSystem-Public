using HotelManagementSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Tests;

internal static class TestDbContextFactory
{
    public static HotelDbContext Create()
    {
        var options = new DbContextOptionsBuilder<HotelDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;

        return new HotelDbContext(options);
    }
}
