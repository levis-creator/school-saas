using Soma.Common.Permissions;

namespace Soma.Modules.Students.Permissions;

// Re-exports for module callers — canonical const lives in SomaPermissions.
public static class StudentsPermissions
{
    public const string Read   = SomaPermissions.StudentsRead;
    public const string Write  = SomaPermissions.StudentsWrite;
    public const string Delete = SomaPermissions.StudentsDelete;
    public const string Import = SomaPermissions.StudentsImport;
    public const string Export = SomaPermissions.StudentsExport;
}
