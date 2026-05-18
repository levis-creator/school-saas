using Soma.Common.Abstractions;

namespace Soma.Modules.Students.Entities;

public class StudentGuardian : ITenantScoped
{
    public Guid SchoolId { get; set; }
    public Guid StudentId { get; set; }
    public Guid GuardianId { get; set; }
    public bool IsPrimaryContact { get; set; }
}
