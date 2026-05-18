using Microsoft.Extensions.DependencyInjection;

namespace Soma.Modules.Attendance;

public static class AttendanceModule
{
    public static IServiceCollection AddAttendanceModule(this IServiceCollection services)
    {
        // IAttendanceService implementation lives in Soma.Infrastructure.
        return services;
    }
}
