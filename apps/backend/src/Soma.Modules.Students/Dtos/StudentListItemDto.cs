using Soma.Modules.Students.Entities;

namespace Soma.Modules.Students.Dtos;

public sealed record StudentListItemDto(
    Guid Id,
    string AdmissionNumber,
    string FirstName,
    string LastName,
    Gender Gender,
    StudentStatus Status,
    Guid? CurrentClassId,
    string? CurrentClassName);
