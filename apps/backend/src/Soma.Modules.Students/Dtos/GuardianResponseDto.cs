using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Dtos;

// A guardian as seen in the context of one student: guardian fields plus the
// per-student link flag (IsPrimaryContact). Xmin is the guardian's concurrency
// token, echoed back on update.
public sealed record GuardianResponseDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Phone,
    string? Email,
    string? Relationship,
    bool IsPrimaryContact,
    uint Xmin,
    // Linked user account (the guardian's login), or null. Drives the
    // children data scope and the link UI.
    Guid? UserId)
{
    public static GuardianResponseDto From(Guardian g, bool isPrimaryContact) => new(
        g.Id, g.FirstName, g.LastName, g.Phone, g.Email, g.Relationship, isPrimaryContact, g.Xmin, g.UserId);
}
