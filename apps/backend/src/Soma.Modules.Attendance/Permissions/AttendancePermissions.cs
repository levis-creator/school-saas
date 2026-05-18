using Soma.Common.Permissions;

namespace Soma.Modules.Attendance.Permissions;

public static class AttendancePermissions
{
    public const string Write = SomaPermissions.AttendanceWrite;
    public const string Read  = SomaPermissions.StudentsRead;
}
