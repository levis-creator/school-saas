namespace Soma.Modules.Students.Dtos;

// Creates a new guardian and links it to the student in one call.
public sealed record CreateGuardianDto(
    string FirstName,
    string LastName,
    string Phone,
    string? Email,
    string? Relationship,
    bool IsPrimaryContact);
