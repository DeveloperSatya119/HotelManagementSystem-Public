using HotelManagementSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace HotelManagementSystem.Web.Infrastructure;

public sealed class BusinessDayAutoCloseService(IServiceProvider serviceProvider) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            await CloseDueBusinessDaysAsync(stoppingToken);
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    private async Task CloseDueBusinessDaysAsync(CancellationToken cancellationToken)
    {
        using var scope = serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<HotelDbContext>();
        var now = DateTime.Now;
        var today = DateOnly.FromDateTime(now);
        var closeTimeReached = now.TimeOfDay >= new TimeSpan(23, 59, 0);

        var openDays = await context.BusinessDays
            .Where(day => !day.IsClosed && (day.BusinessDate < today || (day.BusinessDate == today && closeTimeReached)))
            .ToListAsync(cancellationToken);

        foreach (var day in openDays)
        {
            day.IsClosed = true;
            day.ClosedBy = "System";
            day.ClosedAt = day.BusinessDate == today
                ? new DateTime(today.Year, today.Month, today.Day, 23, 59, 0)
                : day.BusinessDate.ToDateTime(new TimeOnly(23, 59));
        }

        if (openDays.Count > 0)
        {
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
