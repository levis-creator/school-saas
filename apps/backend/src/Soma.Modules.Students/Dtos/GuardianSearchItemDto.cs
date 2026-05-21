namespace Soma.Modules.Students.Dtos;

// Lightweight guardian row for the "link an existing guardian" picker.
public sealed record GuardianSearchItemDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Phone,
    string? Relationship);
