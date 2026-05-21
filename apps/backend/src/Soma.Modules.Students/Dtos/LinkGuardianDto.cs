namespace Soma.Modules.Students.Dtos;

// Links an existing guardian (e.g. a sibling's parent) to the student.
public sealed record LinkGuardianDto(Guid GuardianId, bool IsPrimaryContact);
