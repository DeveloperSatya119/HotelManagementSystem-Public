using HotelManagementSystem.Application.Interfaces;
using HotelManagementSystem.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace HotelManagementSystem.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IRoomService, RoomService>();
        services.AddScoped<IDashboardService, DashboardService>();

        return services;
    }
}
