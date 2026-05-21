namespace Soma.Modules.Students.Dtos;

// Updates a guardian's fields and its primary-contact flag for this student.
// Xmin is the guardian's concurrency token read by the client.
public sealed record UpdateGuardianDto(
    string FirstName,
    string LastName,
    string Phone,
    string? Email,
    string? Relationship,
    bool IsPrimaryContact,
    uint Xmin);
