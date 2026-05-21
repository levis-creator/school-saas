using Soma.Common.Abstractions;

namespace Soma.Modules.Students.Entities;

public class Student : ITenantScoped, IAuditable, ISoftDeletable
{
    public Guid Id { get; set; }
    public Guid SchoolId { get; set; }
    public string AdmissionNumber { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string? MiddleName { get; set; }
    public DateOnly DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public StudentStatus Status { get; set; }
    public Guid? CurrentClassId { get; set; }
    public string? PhotoUrl { get; set; }

    // Optional link to the User account that *is* this student (for the
    // `student` role's own-record data scope). Logical FK to identity Users;
    // null until an account is linked. See IStudentDataScope.
    public Guid? UserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    public Guid? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    public uint Xmin { get; set; }
}
