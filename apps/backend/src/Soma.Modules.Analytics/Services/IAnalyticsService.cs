using Soma.Modules.Analytics.Dtos;

namespace Soma.Modules.Analytics.Services;

public interface IAnalyticsService
{
    Task<AnalyticsDashboardDto> GetDashboardAsync(CancellationToken ct = default);
}
