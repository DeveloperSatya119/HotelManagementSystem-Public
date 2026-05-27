using HotelManagementSystem.Application.DTOs;

namespace HotelManagementSystem.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}
